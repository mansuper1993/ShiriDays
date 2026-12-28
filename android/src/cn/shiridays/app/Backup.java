package cn.shiridays.app;

import android.graphics.Bitmap;
import android.graphics.BitmapFactory;
import android.util.JsonReader;
import android.util.JsonToken;

import org.json.JSONException;
import org.json.JSONObject;

import java.io.*;
import java.nio.charset.StandardCharsets;
import java.time.DateTimeException;
import java.time.LocalDate;
import java.util.*;
import java.util.regex.Pattern;
import java.util.zip.*;

/** Version 1 days.json and SCR2 covers, compatible with Store and CoverStore on Windows. */
final class Backup {
    private Backup() {}

    private static final int MB = 1024 * 1024, MAX_BOOK = 16 * MB, MAX_PHOTO = 10 * MB;
    private static final int MAX_TOTAL = 256 * MB, MAX_DAYS = 5000;
    private static final String BOOK = "days.json";
    private static final String[] STYLES = {"love", "birthday", "exam", "photo"};
    private static final List<String> COVERS = Arrays.asList("coast", "peaks", "dusk", "spring");
    private static final Pattern ID = Pattern.compile("[0-9a-fA-F]{32}");
    private static final Pattern PHOTO = Pattern.compile("[0-9a-f]{32}\\.jpg");
    private static final int SCR2 = 0x53435232; // "SCR2" in stream order

    private static void require(boolean ok, String message) throws IOException {
        if (!ok) throw new IOException(message);
    }

    private static void validate(Day d, Set<String> ids) throws IOException {
        require(d != null && d.id != null && ID.matcher(d.id).matches()
                && ids.add(d.id.toLowerCase(Locale.ROOT)), "日子标识无效或重复。");
        require(d.title != null && d.title.length() <= 120
                && d.title.chars().anyMatch(c -> !Character.isSpaceChar(c) && !Character.isWhitespace(c))
                && d.title.chars().noneMatch(Character::isISOControl), "请填写 1 至 120 个字符的单行标题。");
        require(d.note != null && d.note.length() <= 4000 && d.note.indexOf('\0') == -1
                && d.lastAlert != null && d.lastAlert.length() <= 128, "备注或提醒记录无效。");
        require(d.date != null && !d.date.isBefore(Dates.MIN) && !d.date.isAfter(Dates.MAX),
                "日期应在 1901-02-19 至 2099-12-31 之间。");
        require(Arrays.asList(Day.CATEGORIES).contains(d.category) && COVERS.contains(d.cover),
                "分类或封面无效。");
        require(d.repeat >= 0 && d.repeat <= 7 && Arrays.binarySearch(Day.ALERTS, d.alert) >= 0,
                "重复或提醒设置无效。");
        require("".equals(d.styleId) || Arrays.asList(STYLES).contains(d.styleId), "封面主题无效。");
        require(d.photo != null && ("photo".equals(d.styleId)
                ? PHOTO.matcher(d.photo).matches() : d.photo.isEmpty()), "照片文件名无效。");
        require(d.photoX >= 0 && d.photoX <= 100 && d.photoY >= 0 && d.photoY <= 100
                && d.photoZoom >= 100 && d.photoZoom <= 250, "照片裁剪数据无效。");
    }

    // Keep the device-only photo filename and crop in the private store. External JSON
    // never carries a filesystem reference; .shiri stores each actual image separately.
    static String encode(List<Day> days) throws IOException {
        return json(days, true);
    }

    private static String json(List<Day> days, boolean local) throws IOException {
        require(days != null && days.size() <= MAX_DAYS, "日子不能超过 5000 条。");
        Set<String> ids = new HashSet<>();
        StringBuilder text = new StringBuilder("{\"Version\":1,\"Items\":[");
        int bytes = text.length() + 2;
        for (Day d : days) {
            validate(d, ids);
            JSONObject item = new JSONObject();
            try {
                item.put("Id", d.id).put("Title", d.title).put("Category", d.category)
                        .put("Note", d.note).put("Cover", d.cover).put("Date", d.date.toString())
                        .put("Repeat", d.repeat).put("Pinned", d.pinned)
                        .put("Alert", d.alert).put("LastAlert", d.lastAlert);
                if (local) {
                    item.put("StyleId", d.styleId).put("Photo", d.photo).put("PhotoX", d.photoX)
                            .put("PhotoY", d.photoY).put("PhotoZoom", d.photoZoom);
                }
            } catch (JSONException e) {
                throw new IOException("无法保存日子。", e);
            }
            if (ids.size() > 1) {
                text.append(',');
                bytes++;
            }
            String entry = item.toString();
            bytes += entry.getBytes(StandardCharsets.UTF_8).length;
            require(bytes <= (local ? MAX_BOOK + MB : MAX_BOOK), "日期列表超过大小限制。");
            text.append(entry);
        }
        return text.append("]}").toString();
    }

    static List<Day> decode(String text) throws IOException {
        require(text != null && text.length() <= MAX_BOOK + MB, "本机日期列表过大。");
        return parse(new StringReader(text), true);
    }

    // Read exactly the known schema instead of constructing an unbounded JSON object tree.
    private static List<Day> parse(Reader source, boolean local) throws IOException {
        JsonReader in = new JsonReader(source);
        List<Day> days = new ArrayList<>();
        Set<String> ids = new HashSet<>(), keys = new HashSet<>();
        try {
            in.beginObject();
            while (in.hasNext()) {
                String key = in.nextName();
                require(keys.add(key), "备份字段重复。");
                switch (key) {
                    case "Version": require(number(in) == 1, "不支持此备份版本。"); break;
                    case "Items":
                        in.beginArray();
                        while (in.hasNext()) {
                            require(days.size() < MAX_DAYS, "日子不能超过 5000 条。");
                            Day d = readDay(in, local);
                            validate(d, ids);
                            days.add(d);
                        }
                        in.endArray();
                        break;
                    case "Sort":
                        int sort = number(in);
                        require(sort >= 0 && sort <= 2, "排序方式无效。");
                        break;
                    case "FocusId": string(in); break;
                    case "WidgetX": case "WidgetY": number(in); break;
                    case "TopMost": case "Dark": case "Tray": case "Widget": case "WidgetTop":
                        in.nextBoolean();
                        break;
                    default: throw new IOException("无法识别此备份。");
                }
            }
            in.endObject();
            require(keys.contains("Items") && in.peek() == JsonToken.END_DOCUMENT, "日期列表缺失或损坏。");
            return days;
        } catch (DateTimeException | IllegalArgumentException | IllegalStateException e) {
            throw new IOException("请检查备份格式和日期。", e);
        }
    }

    private static int number(JsonReader in) throws IOException {
        require(in.peek() == JsonToken.NUMBER, "备份需要整数字段。");
        return Integer.parseInt(in.nextString());
    }

    private static String string(JsonReader in) throws IOException {
        require(in.peek() == JsonToken.STRING, "备份需要文字字段。");
        return in.nextString();
    }

    private static Day readDay(JsonReader in, boolean local) throws IOException {
        in.beginObject();
        Day d = new Day();
        Set<String> keys = new HashSet<>();
        while (in.hasNext()) {
            String key = in.nextName();
            require(keys.add(key), "日子字段重复。");
            switch (key) {
                case "Id": d.id = string(in); break;
                case "Title": d.title = string(in); break;
                case "Category": d.category = string(in); break;
                case "Note": d.note = string(in); break;
                case "Cover": d.cover = string(in); break;
                case "Date": d.date = LocalDate.parse(string(in)); break;
                case "Repeat": d.repeat = number(in); break;
                case "Pinned": d.pinned = in.nextBoolean(); break;
                case "Alert": d.alert = number(in); break;
                case "LastAlert": d.lastAlert = string(in); break;
                default:
                    require(local, "备份中存在未知的日子字段。");
                    switch (key) {
                        case "StyleId": d.styleId = string(in); break;
                        case "Photo": d.photo = string(in); break;
                        case "PhotoX": d.photoX = number(in); break;
                        case "PhotoY": d.photoY = number(in); break;
                        case "PhotoZoom": d.photoZoom = number(in); break;
                        default: throw new IOException("本机日子格式不兼容。");
                    }
            }
        }
        in.endObject();
        require(keys.contains("Date"), "缺少日子日期。");
        return d;
    }

    private static String coverName(Day day) {
        return "covers/" + day.id.toLowerCase(Locale.ROOT) + ".cover";
    }

    static void write(File dir, OutputStream out, List<Day> days, boolean withCovers) throws IOException {
        byte[] book = json(days, false).getBytes(StandardCharsets.UTF_8);
        if (!withCovers) {
            out.write(book);
            return;
        }
        long total = book.length;
        for (Day d : days) {
            if ("photo".equals(d.styleId)) {
                long size = new File(dir, d.photo).length();
                require(size >= 4 && size <= MAX_PHOTO, "缺少照片或照片过大。");
                total += 8 + size;
            } else if (!d.styleId.isEmpty()) total += 5;
        }
        require(total <= MAX_TOTAL, "含照片的备份超过 256 MB，请导出仅日期备份。");

        // Close the compressor even on error. The caller owns the document stream.
        OutputStream target = new BufferedOutputStream(out) {
            @Override public void close() throws IOException { flush(); }
        };
        try (ZipOutputStream zip = new ZipOutputStream(target)) {
            zip.setLevel(Deflater.BEST_SPEED);
            zip.putNextEntry(new ZipEntry(BOOK));
            zip.write(book);
            zip.closeEntry();
            DataOutputStream data = new DataOutputStream(zip);
            for (Day d : days) {
                if (d.styleId.isEmpty()) continue;
                zip.putNextEntry(new ZipEntry(coverName(d)));
                data.writeInt(SCR2);
                data.writeByte(Arrays.asList(STYLES).indexOf(d.styleId));
                if ("photo".equals(d.styleId)) {
                    data.writeByte(d.photoX);
                    data.writeByte(d.photoY);
                    data.writeByte(d.photoZoom);
                    try (InputStream file = new FileInputStream(new File(dir, d.photo))) {
                        copy(file, zip, MAX_PHOTO);
                    }
                }
                zip.closeEntry();
            }
        }
    }

    static List<Day> read(File dir, InputStream source) throws IOException {
        BufferedInputStream in = new BufferedInputStream(source);
        in.mark(2);
        boolean archive = in.read() == 'P' && in.read() == 'K';
        in.reset();
        if (!archive) return readJson(new BoundedInput(in, MAX_BOOK));

        // SAF streams may not seek. Stage just the compressed file, so ZipFile can
        // validate its directory and find days.json regardless of the entry order.
        File staged = File.createTempFile("shiri-", ".tmp", dir);
        List<File> created = new ArrayList<>();
        boolean success = false;
        try {
            try (OutputStream out = new FileOutputStream(staged)) {
                copy(in, out, MAX_TOTAL + 4 * MB);
            }
            List<Day> days;
            try (ZipFile zip = new ZipFile(staged)) {
                Map<String, ZipEntry> entries = new HashMap<>();
                long total = 0;
                for (Enumeration<? extends ZipEntry> e = zip.entries(); e.hasMoreElements();) {
                    ZipEntry entry = e.nextElement();
                    long length = entry.getSize();
                    require(length > 0 && length <= MAX_BOOK && (total += length) <= MAX_TOTAL
                            && entries.size() <= MAX_DAYS, "备份包含过多数据或空文件。");
                    require(entries.put(entry.getName(), entry) == null, "备份包含重复文件。");
                }
                ZipEntry book = entries.remove(BOOK);
                require(book != null, "备份缺少日期列表。");
                try (BoundedInput input = open(zip, book)) {
                    days = readJson(input);
                    input.verify(book);
                }
                for (Day d : days) {
                    ZipEntry cover = entries.remove(coverName(d));
                    if (cover == null) continue;
                    try (BoundedInput input = open(zip, cover)) {
                        readCover(dir, d, input, created);
                        input.verify(cover);
                    }
                }
                require(entries.isEmpty(), "备份包含未知文件。");
            }
            success = true;
            return days;
        } catch (IllegalArgumentException e) {
            throw new IOException("备份文件损坏。", e);
        } finally {
            staged.delete();
            if (!success) for (File file : created) file.delete();
        }
    }

    private static List<Day> readJson(InputStream in) throws IOException {
        return parse(new InputStreamReader(in, StandardCharsets.UTF_8.newDecoder()), false);
    }

    private static void readCover(File dir, Day d, InputStream in, List<File> created) throws IOException {
        DataInputStream data = new DataInputStream(in);
        require(data.readInt() == SCR2, "封面格式无效。");
        int theme = data.readUnsignedByte();
        require(theme < STYLES.length, "封面主题无效。");
        d.styleId = STYLES[theme];
        if (theme != 3) {
            require(data.read() == -1, "主题数据损坏。");
            return;
        }
        d.photoX = data.readUnsignedByte();
        d.photoY = data.readUnsignedByte();
        d.photoZoom = data.readUnsignedByte();
        require(d.photoX <= 100 && d.photoY <= 100 && d.photoZoom >= 100 && d.photoZoom <= 250,
                "照片裁剪数据无效。");
        d.photo = UUID.randomUUID().toString().replace("-", "") + ".jpg";
        File file = new File(dir, d.photo);
        require(file.createNewFile(), "无法创建照片副本。");
        created.add(file);
        try (OutputStream out = new FileOutputStream(file)) {
            copy(data, out, MAX_PHOTO);
        }
        BitmapFactory.Options options = new BitmapFactory.Options();
        options.inJustDecodeBounds = true;
        BitmapFactory.decodeFile(file.getPath(), options);
        require("image/jpeg".equals(options.outMimeType) && options.outWidth > 0 && options.outWidth <= 2560
                && options.outHeight > 0 && options.outHeight <= 2560, "照片格式或尺寸无效。");
        options.inJustDecodeBounds = false;
        options.inSampleSize = 8;
        Bitmap thumbnail = BitmapFactory.decodeFile(file.getPath(), options);
        require(thumbnail != null, "照片无法读取。");
        thumbnail.recycle();
    }

    private static void copy(InputStream in, OutputStream out, int limit) throws IOException {
        byte[] buffer = new byte[32768];
        int count;
        while ((count = in.read(buffer)) != -1) {
            limit -= count;
            require(limit >= 0, "备份或照片过大。");
            out.write(buffer, 0, count);
        }
    }

    private static BoundedInput open(ZipFile zip, ZipEntry entry) throws IOException {
        return new BoundedInput(zip.getInputStream(entry), (int) entry.getSize());
    }

    /** Check actual bytes as well as the sizes in the ZIP directory. */
    private static final class BoundedInput extends CheckedInputStream {
        private int remaining;
        BoundedInput(InputStream in, int limit) {
            super(in, new CRC32());
            remaining = limit;
        }
        @Override public int read() throws IOException {
            int value = super.read();
            if (value != -1) require(--remaining >= 0, "备份内容过大。");
            return value;
        }
        @Override public int read(byte[] buf, int offset, int length) throws IOException {
            int count = super.read(buf, offset, Math.min(remaining + 1, length));
            if (count != -1) require((remaining -= count) >= 0, "备份内容过大。");
            return count;
        }
        void verify(ZipEntry entry) throws IOException {
            require(remaining == 0 && getChecksum().getValue() == entry.getCrc(), "备份校验失败。");
        }
    }
}
