package cn.shiridays.app;

import android.graphics.Bitmap;
import android.graphics.BitmapFactory;
import android.graphics.Color;
import android.media.ExifInterface;

import java.io.*;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.time.LocalDate;
import java.util.*;
import java.util.zip.*;

/** Run inside app_process, where BitmapFactory and the Android JSON reader are available. */
public final class BackupTest {
    private static int checks;
    private static File dir;

    private static void check(boolean ok) {
        if (!ok) throw new AssertionError("Failed check " + (checks + 1));
        checks++;
    }

    private static List<Day> load(String file) throws IOException {
        try (InputStream in = new FileInputStream(new File(dir, file))) {
            return Backup.read(dir, in);
        }
    }

    private static void reject(byte[] bytes) throws IOException {
        Set<String> before = new HashSet<>(Arrays.asList(dir.list()));
        try {
            Backup.read(dir, new ByteArrayInputStream(bytes));
            throw new AssertionError("Bad backup accepted");
        } catch (IOException expected) {
            check(before.equals(new HashSet<>(Arrays.asList(dir.list()))));
        }
    }

    private static byte[] utf8(String s) {
        return s.getBytes(StandardCharsets.UTF_8);
    }

    private static byte[] archive(String id, byte[] record, boolean unknown) throws IOException {
        ByteArrayOutputStream buf = new ByteArrayOutputStream();
        try (ZipOutputStream zip = new ZipOutputStream(buf)) {
            zip.putNextEntry(new ZipEntry("covers/" + id + ".cover"));
            zip.write(record);
            zip.putNextEntry(new ZipEntry("days.json"));
            zip.write(utf8("{\"Items\":[{\"Title\":\"示例\",\"Date\":\"2025-04-15\",\"Id\":\"" + id + "\"}]}"));
            if (unknown) {
                zip.putNextEntry(new ZipEntry("extra"));
                zip.write(1);
            }
        }
        return buf.toByteArray();
    }

    private static void photos() throws Exception {
        File file = new File(dir, "source.tmp");
        Bitmap original = Bitmap.createBitmap(120, 60, Bitmap.Config.ARGB_8888);
        int[] colors = {Color.RED, Color.GREEN, Color.BLUE, Color.YELLOW};
        for (int x = 0; x < 120; x++) for (int y = 0; y < 60; y++) {
            original.setPixel(x, y, colors[x / 60 + 2 * (y / 30)]);
        }
        int[][] corners = {{0,1,2,3},{1,0,3,2},{3,2,1,0},{2,3,0,1},
                {0,2,1,3},{2,0,3,1},{3,1,2,0},{1,3,0,2}};
        ByteArrayOutputStream raw = new ByteArrayOutputStream();
        check(original.compress(Bitmap.CompressFormat.JPEG, 97, raw));
        byte[] bytes = raw.toByteArray();
        original.recycle();
        for (int orientation = 1; orientation <= 8; ++orientation) {
            // app_process has no application context for ExifInterface.saveAttributes.
            // Inject a big-endian APP1 segment with orientation, make and GPS IFDs.
            try (DataOutputStream exif = new DataOutputStream(new FileOutputStream(file))) {
                exif.writeShort(0xffd8);
                exif.writeShort(0xffe1); exif.writeShort(124); exif.writeBytes("Exif\0\0");
                exif.writeBytes("MM"); exif.writeShort(42); exif.writeInt(8);
                exif.writeShort(3);
                exif.writeInt(0x010f0002); exif.writeInt(12); exif.writeInt(50);
                exif.writeInt(0x01120003); exif.writeInt(1); exif.writeInt(orientation << 16);
                exif.writeInt(0x88250004); exif.writeInt(1); exif.writeInt(62);
                exif.writeInt(0); exif.writeBytes("Test Camera\0");
                exif.writeShort(2);
                exif.writeInt(0x00010002); exif.writeInt(2); exif.writeInt('N' << 24);
                exif.writeInt(0x00020005); exif.writeInt(3); exif.writeInt(92);
                exif.writeInt(0);
                for (int n : new int[]{12,34,56}) { exif.writeInt(n); exif.writeInt(1); }
                exif.write(bytes, 2, bytes.length - 2);
            }
            ExifInterface metadata = new ExifInterface(new ByteArrayInputStream(Files.readAllBytes(file.toPath())));
            check(metadata.getAttribute(ExifInterface.TAG_GPS_LATITUDE) != null);
            check("Test Camera".equals(metadata.getAttribute(ExifInterface.TAG_MAKE)));
            File jpeg = new File(dir, PhotoImport.convert(dir, file));
            check(jpeg.getName().matches("[a-f0-9]{32}\\.jpg"));
            ExifInterface clean = new ExifInterface(new ByteArrayInputStream(Files.readAllBytes(jpeg.toPath())));
            check(clean.getAttribute(ExifInterface.TAG_MAKE) == null);
            check(clean.getAttribute(ExifInterface.TAG_GPS_LATITUDE) == null);
            Bitmap result = BitmapFactory.decodeFile(jpeg.getPath());
            int w = result.getWidth(), h = result.getHeight();
            check(orientation < 5 ? (w == 120 && h == 60) : (w == 60 && h == 120));
            for (int corner = 0; corner < 4; ++corner) {
                int expected = colors[corners[orientation - 1][corner]];
                int actual = result.getPixel(corner % 2 == 0 ? w / 4 : w * 3 / 4, corner < 2 ? h / 4 : h * 3 / 4);
                check(Math.abs(Color.red(expected) - Color.red(actual)) < 15
                        && Math.abs(Color.green(expected) - Color.green(actual)) < 15
                        && Math.abs(Color.blue(expected) - Color.blue(actual)) < 15);
            }
            result.recycle();
        }
        Bitmap transparent = Bitmap.createBitmap(3000, 1200, Bitmap.Config.ARGB_8888);
        try (OutputStream out = new FileOutputStream(file)) {
            check(transparent.compress(Bitmap.CompressFormat.PNG, 100, out));
        }
        transparent.recycle();
        Bitmap scaled = BitmapFactory.decodeFile(new File(dir, PhotoImport.convert(dir, file)).getPath());
        check(scaled.getWidth() == 2560 && scaled.getHeight() == 1024);
        check(scaled.getPixel(10, 10) == Color.WHITE);
        scaled.recycle();
        try {
            PhotoImport.convert(dir, new File(dir, "windows.json"));
            throw new AssertionError("Non-image accepted");
        } catch (IOException expected) { checks++; }
    }

    public static void main(String[] args) throws Exception {
        dir = new File(args[0]);
        List<Day> plain = load("windows.json");
        List<Day> days = load("windows.shiri");
        check(plain.size() == 8 && days.size() == 8);
        for (int i = 0; i < 8; i++) {
            Day d = days.get(i);
            check(d.id.equals(plain.get(i).id) && d.repeat == i && d.pinned == (i == 0));
            check(d.title.equals("纪念日 " + i) && d.category.equals("纪念日") && d.cover.equals("dusk"));
            check(d.date.equals(LocalDate.of(2024, 2, 29)) && d.note.equals("午后☀️ \r\n\" \\ 🐈"));
            check(d.lastAlert.equals("2026-12-27") && d.alert == 3);
            check(plain.get(i).styleId.isEmpty() && plain.get(i).photo.isEmpty());
            check(d.styleId.equals(i < 4 ? new String[]{"love", "birthday", "exam", "photo"}[i] : ""));
            d.note += " · 手机";
        }
        Day photo = days.get(3);
        check(photo.photoX == 0 && photo.photoY == 87 && photo.photoZoom == 250);
        check(new File(dir, photo.photo).length() > 4);
        String local = Backup.encode(days);
        List<Day> restored = Backup.decode(local);
        check(Backup.encode(restored).equals(local));
        Day copy = photo.copy();
        copy.title = "changed";
        check(copy.id.equals(photo.id) && !copy.title.equals(photo.title));
        for (boolean covers : new boolean[]{true, false}) {
            File file = new File(dir, "android" + (covers ? ".shiri" : ".json"));
            try (OutputStream out = new FileOutputStream(file)) {
                Backup.write(dir, out, restored, covers);
            }
            List<Day> result = load(file.getName());
            check(result.get(0).styleId.equals(covers ? "love" : ""));
            check(!result.get(3).photo.equals(photo.photo));
            check(covers != result.get(3).photo.isEmpty());
        }
        String minimal = "{\"Items\":[{\"Title\":\"日子\",\"Date\":\"2026-02-28\"}]}";
        Day d = Backup.read(dir, new ByteArrayInputStream(utf8("\ufeff" + minimal))).get(0);
        check(d.id.length() == 32 && d.category.equals("生活") && d.alert == -1 && !d.pinned);
        for (String bad : new String[]{"{}", "[]", "null", "{\"Items\":null}", "{\"Items\":[null]}",
                "{\"Items\":[],\"Sort\":3}", "{\"Items\":[],\"Dark\":\"false\"}", "{\"Items\":[],\"Version\":2}",
                "{\"Items\":[],\"unknown\":0}", minimal.replace("02-28", "02-29"), minimal.replace("日子", "　"),
                minimal.replace("2026", "2100"), minimal.replace("日子", "x\\n"), minimal + "{}",
                minimal.replace("\"Date\"", "\"Category\":\"私人\",\"Date\""),
                minimal.replace("\"Date\"", "\"Repeat\":\"1\",\"Date\""),
                minimal.replace("\"Date\"", "\"Alert\":2,\"Date\""),
                minimal.replace("\"Date\"", "\"Repeat\":8,\"Date\""),
                minimal.replace("\"Date\"", "\"Id\":\"../x\",\"Date\""),
                minimal.replace("\"Date\"", "\"Cover\":\"../x\",\"Date\""),
                minimal.replace("\"Date\"", "\"Title\":\"t\",\"Date\""),
                local}) reject(utf8(bad));
        reject(new byte[]{-1, -2, 0});
        reject(new byte[]{80, 75, 3, 4});
        try {
            Backup.decode(local.replace(photo.photo, "../x.jpg"));
            throw new AssertionError("Unsafe local path");
        } catch (IOException expected) { checks++; }
        try {
            Backup.encode(Arrays.asList(copy, photo));
            throw new AssertionError("Duplicate ID");
        } catch (IOException expected) { checks++; }
        byte[] theme = {83, 67, 82, 50, 2};
        check(Backup.read(dir, new ByteArrayInputStream(archive(d.id, theme, false))).get(0).styleId.equals("exam"));
        reject(archive(d.id, new byte[]{83,67,82,50,3,0,50,100,0,0,0,0}, false));
        reject(archive(d.id, new byte[]{83,67,82,50,3,101,50,100}, false));
        reject(archive(d.id, new byte[]{83,67,82,50,4}, false));
        byte[] image = Files.readAllBytes(new File(dir, photo.photo).toPath());
        ByteArrayOutputStream rec = new ByteArrayOutputStream();
        rec.write(new byte[]{83,67,82,50,3,0,50,100});
        rec.write(image);
        reject(archive(d.id, rec.toByteArray(), true)); // Roll back even after the JPEG was valid.
        photos();
        System.out.println("PASS Android backup and photo import " + checks + " checks");
    }
}
