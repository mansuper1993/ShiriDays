using System;
using System.Linq;
using System.Reflection;
using System.IO;
using System.Collections;
using System.Globalization;
// Use actual shipped binaries, with a scratch file instead of the user's date book.
class Compat {
    static object Prop(object o,string name){return o.GetType().GetProperty(name).GetValue(o,null);}
    static void Set(object o,string name,object value){o.GetType().GetProperty(name).SetValue(o,value,null);}
    static string Dump(object book){
        return String.Join("\n",book.GetType().GetProperties().Where(p=>p.Name!="Items").OrderBy(p=>p.Name).Select(p=>p.Name+"="+p.GetValue(book,null)))+"\n"+
            String.Join("\n",((IEnumerable)Prop(book,"Items")).Cast<object>().Select(o=>String.Join(",",o.GetType().GetProperties().Where(p=>!new[]{"Photo","PhotoX","PhotoY","PhotoZoom","StyleId"}.Contains(p.Name)).OrderBy(p=>p.Name).Select(p=>p.Name+"="+p.GetValue(o,null)))));
    }
    public static int Main(string[] args){
        try{return Run(args);}catch(Exception ex){for(var err=ex;err!=null;err=err.InnerException)Console.WriteLine(err.GetType().FullName+" "+err.Message);return 1;}
    }
    static int Run(string[] args){
        var v1=Assembly.LoadFrom(Path.GetFullPath(args[0])).GetType("Shiri.Store");
        var v2=Assembly.LoadFrom(Path.GetFullPath(args[1])).GetType("Shiri.Store");
        Console.WriteLine(v1.Assembly.FullName+" and "+v2.Assembly.FullName);
        if(v1.Assembly.GetName().Version==v2.Assembly.GetName().Version) throw new Exception("same binary");
        var file=Path.Combine(Path.GetFullPath(args[2]),"v1-fixture-"+Guid.NewGuid().ToString("N")+".json");
        var original=v1.GetMethod("Demo").Invoke(null,new object[]{new DateTime(2026,12,26)});
        var item=((IList)Prop(original,"Items"))[1];
        Set(item,"Title","小小纪念日");Set(item,"Note","第一行\n第二行");Set(item,"Alert",3);Set(item,"Pinned",true);
        Set(original,"WidgetX",140);Set(original,"WidgetY",713);Set(original,"Widget",true);Set(original,"Dark",true);
        Console.WriteLine("save v1");v1.GetMethod("Save").Invoke(null,new[]{file,original});
        var imported=v2.GetMethod("Load").Invoke(null,new[]{file});
        if(Dump(original)!=Dump(imported)){Console.WriteLine(Dump(original));Console.WriteLine(Dump(imported));throw new Exception("v1 data changed");}
        v2.GetMethod("Save").Invoke(null,new[]{file,imported});
        var restored=v1.GetMethod("Load").Invoke(null,new[]{file});
        if(Dump(restored)!=Dump(original))throw new Exception("round trip");
        Console.WriteLine("PASS previous build to 1.2.2 to previous build round-trip of all original fields");
        return 0;
    }
}
