using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.IO.Compression;

namespace Shiri {
    // Each record owns its style. The compact binary payload contains no source pathname.
    internal static class CoverStore {
        const int MaxPhoto=10*1024*1024, MaxFile=MaxPhoto+96, MaxBook=16*1024*1024;
        const long MaxTotal=256L*1024*1024;
        const int Header=0x32524353;
        static readonly string[] Keys={"love","birthday","exam","photo"};
        static string FileFor(string database,string id){
            Guid key;if(!Guid.TryParseExact(id,"N",out key))throw new InvalidDataException("日子标识无效。");
            return Path.Combine(database+".covers",key.ToString("N")+".cover");
        }
        static byte[] Record(DayItem item){
            int theme=Array.IndexOf(Keys,item.StyleId);
            if(theme<0)return null;
            if(theme==3&&(item.Photo==null||item.Photo.Length>MaxPhoto))throw new InvalidDataException("缺少照片或图片过大。");
            using(var s=new MemoryStream())
            using(var b=new BinaryWriter(s)){
                b.Write(Header);b.Write((byte)theme);
                if(theme==3){
                    b.Write((byte)item.PhotoX);b.Write((byte)item.PhotoY);b.Write((byte)item.PhotoZoom);
                    b.Write(item.Photo);
                }
                return s.ToArray();
            }
        }
        static void Decode(DayItem d,byte[] data,bool verify){
            if(data.Length<5||data.Length>MaxFile||BitConverter.ToInt32(data,0)!=Header||data[4]>=Keys.Length)throw new InvalidDataException("封面数据已损坏。");
            int i=data[4];
            if(i==3){
                if(data.Length<12||data[5]>100||data[6]>100||data[7]<100||data[7]>250)throw new InvalidDataException("照片裁剪数据无效。");
                var bytes=new byte[data.Length-8];Buffer.BlockCopy(data,8,bytes,0,bytes.Length);
                if(verify)Looks.Decoded(bytes,true);
                d.Photo=bytes;d.PhotoX=data[5];d.PhotoY=data[6];d.PhotoZoom=data[7];
            }else if(data.Length!=5)throw new InvalidDataException("主题数据无效。");
            d.StyleId=Keys[i];
        }
        public static int Load(string database, Book book){
            int bad=0;
            foreach(var item in book.Items){
                var path=FileFor(database,item.Id);
                if(!File.Exists(path))continue;
                try{
                    if(new FileInfo(path).Length>MaxFile)throw new InvalidDataException();
                    Decode(item,File.ReadAllBytes(path),true);
                }catch(Exception){bad++;}
            }
            return bad;
        }
        static bool Same(DayItem a,DayItem b){
            return a!=null&&b!=null&&a.StyleId==b.StyleId&&a.Photo==b.Photo&&a.PhotoX==b.PhotoX&&a.PhotoY==b.PhotoY&&a.PhotoZoom==b.PhotoZoom;
        }
        internal static void SafeWrite(string path,Action<Stream> write){
            string full=Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            string scratch=full+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                using(var s=new FileStream(scratch,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                    write(s);s.Flush(true);
                }
                if(File.Exists(full))File.Replace(scratch,full,null);else File.Move(scratch,full);
            }finally{if(File.Exists(scratch))File.Delete(scratch);}
        }
        static void WriteFile(string path,byte[] data){
            if(data==null){if(File.Exists(path))File.Delete(path);return;}
            SafeWrite(path,s=>s.Write(data,0,data.Length));
        }
        // Stage only the edited covers, and restore them if the primary book cannot be committed.
        public static void Commit(string database,List<DayItem> before,Book after){
            var old=before.ToDictionary(x=>x.Id,StringComparer.OrdinalIgnoreCase);
            var fresh=after.Items.ToDictionary(x=>x.Id,StringComparer.OrdinalIgnoreCase);
            var written=new List<KeyValuePair<string,byte[]>>();
            try{
                foreach(string id in old.Keys.Union(fresh.Keys,StringComparer.OrdinalIgnoreCase)){
                    DayItem a,b;old.TryGetValue(id,out a);fresh.TryGetValue(id,out b);
                    if(Same(a,b))continue;
                    string path=FileFor(database,id);
                    byte[] rec=b==null?null:Record(b);
                    bool exists=File.Exists(path);
                    if(rec==null&&!exists)continue;
                    if(exists&&new FileInfo(path).Length>MaxFile)throw new InvalidDataException("原有封面大小异常，请检查本机文件。");
                    var saved=exists?File.ReadAllBytes(path):null;
                    WriteFile(path,rec);
                    written.Add(new KeyValuePair<string,byte[]>(path,saved));
                }
                Store.Save(database,after);
            }catch{
                foreach(var pair in written.AsEnumerable().Reverse())WriteFile(pair.Key,pair.Value);
                throw;
            }
        }
        static void Add(ZipArchive z,string name,byte[] bytes){
            using(var file=z.CreateEntry(name,CompressionLevel.Fastest).Open())file.Write(bytes,0,bytes.Length);
        }
        static string CoverName(DayItem item){return "covers/"+item.Id.ToLowerInvariant()+".cover";}
        public static void Export(string file,Book book){
            SafeWrite(file,s=>{
                using(var zip=new ZipArchive(s,ZipArchiveMode.Create,true)){
                    var json=Store.Encode(book);long size=json.Length;Add(zip,"days.json",json);
                    foreach(var d in book.Items){
                        var cover=Record(d);if(cover==null)continue;
                        size+=cover.Length;
                        if(size>MaxTotal)throw new InvalidDataException("含照片的备份超过 256 MB，请先减少照片数量或导出仅日期备份。");
                        Add(zip,CoverName(d),cover);
                    }
                }
            });
        }
        static byte[] Take(ZipArchiveEntry entry,int max){
            if(entry==null||entry.Length<1||entry.Length>max)throw new InvalidDataException("备份内部文件缺失或大小异常。");
            var data=new byte[(int)entry.Length];int at=0;
            using(var s=entry.Open()){
                while(at<data.Length){int n=s.Read(data,at,data.Length-at);if(n==0)throw new EndOfStreamException();at+=n;}
                if(s.ReadByte()!=-1)throw new InvalidDataException("备份长度不符。");
            }
            return data;
        }
        public static Book Import(string file){
            using(var s=File.OpenRead(file)){
                if(s.Length>MaxTotal+4*1024*1024)throw new InvalidDataException("备份文件过大。");
                using(var zip=new ZipArchive(s,ZipArchiveMode.Read)){
                    if(zip.Entries.Count>5001||zip.Entries.Sum(x=>x.Length)>MaxTotal)throw new InvalidDataException("备份包含过多数据。");
                    var result=Store.Decode(Take(zip.GetEntry("days.json"),MaxBook));int read=1;
                    foreach(var d in result.Items){
                        var entry=zip.GetEntry(CoverName(d));if(entry==null)continue;
                        Decode(d,Take(entry,MaxFile),true);read++;
                    }
                    if(read!=zip.Entries.Count)throw new InvalidDataException("备份里包含未识别的记录。");
                    return result;
                }
            }
        }
    }
}
