package cn.shiridays.app;

import android.content.*;
import android.util.AtomicFile;
import java.io.*;
import java.nio.ByteBuffer;
import java.nio.charset.StandardCharsets;
import java.time.LocalDate;
import java.util.*;

/** One writer on the app's main thread. Photos are immutable, referenced by ID. */
final class Library {
    private static Library instance;
    private final AtomicFile book, previous;
    private final File dir;
    final SharedPreferences prefs;
    List<Day> days = new ArrayList<>();
    String error;
    boolean recovered;

    static Library get(Context c) {
        if (instance == null) instance = new Library(c.getApplicationContext());
        return instance;
    }

    private Library(Context c) {
        dir = c.getFilesDir();
        book = new AtomicFile(new File(dir, "days.json"));
        previous = new AtomicFile(new File(dir, "previous.json"));
        prefs = c.getSharedPreferences("settings", 0);
        try {
            days = read(book);
        } catch (Exception e) {
            try {
                days = read(previous);
                recovered = true;
            } catch (Exception also) {
                if (e instanceof FileNotFoundException && also instanceof FileNotFoundException
                        && !book.getBaseFile().exists() && !previous.getBaseFile().exists()) {
                    try { save(demo(LocalDate.now())); }
                    catch (IOException ex) { error = "无法创建日子库，请检查存储空间。"; }
                } else {
                    error = "无法读取日子库和本机备份，已保留原文件，暂停写入。";
                }
            }
        }
    }

    private static List<Day> read(AtomicFile f) throws IOException {
        if (f.getBaseFile().length() > 17L*1024*1024) throw new IOException("日子库大小异常。");
        return Backup.decode(StandardCharsets.UTF_8.newDecoder().decode(ByteBuffer.wrap(f.readFully())).toString());
    }

    private static void write(AtomicFile dest, byte[] bytes) throws IOException {
        FileOutputStream output = dest.startWrite();
        try {
            output.write(bytes);
            output.getFD().sync();
            dest.finishWrite(output);
        } catch (IOException ex) {
            dest.failWrite(output);
            throw ex;
        }
    }

    void save(List<Day> next) throws IOException {
        if (error != null) throw new IOException(error);
        byte[] bytes = Backup.encode(next).getBytes(StandardCharsets.UTF_8);
        if (recovered) {
            if (book.getBaseFile().exists()) {
                File damaged = new File(dir, "damaged-" + System.currentTimeMillis() + ".json");
                java.nio.file.Files.copy(book.getBaseFile().toPath(), damaged.toPath());
            }
        } else if (book.getBaseFile().exists()) {
            write(previous, book.readFully());
        }
        write(book, bytes);
        recovered = false;
        days = next;
    }

    // Retain photos referenced by the preceding version as well as the active one.
    void discardUnusedPhotos(String pending) {
        if (error != null || recovered) return;
        Set<String> keep = new HashSet<>();
        keep.add(pending);
        for (Day d : days) keep.add(d.photo);
        try { for (Day d : read(previous)) keep.add(d.photo); }
        catch (FileNotFoundException ignored) { }
        catch (IOException unsafe) { return; }
        File[] files = dir.listFiles();
        if (files != null) for (File f : files)
            if (f.getName().matches("[a-f0-9]{32}\\.jpg") && !keep.contains(f.getName())) f.delete();
    }

    Day find(String id) {
        for (Day d : days) if (d.id.equalsIgnoreCase(id)) return d;
        return null;
    }

    static LocalDate hit(Day d, LocalDate today) {
        return Dates.occurs(d.date, d.repeat, today);
    }

    static int delta(Day d, LocalDate today) {
        return (int)(hit(d,today).toEpochDay() - today.toEpochDay());
    }

    static String count(int diff) {
        return diff == 0 ? "今天" : (diff < 0 ? "已过 " : "还有 ") + Math.abs(diff) + " 天";
    }

    static String stamp(LocalDate d) {
        return d.toString().replace('-', '.') + "  ·  周" + "一二三四五六日".charAt(d.getDayOfWeek().getValue()-1);
    }

    static String reminder(int n) { return n < 0 ? "不提醒" : n == 0 ? "当天" : "提前 " + n + " 天"; }

    private static Day sample(String name, String category, LocalDate date, String cover, int repeat) {
        Day d = new Day();
        d.title = name; d.category = category; d.date = date; d.cover = cover; d.repeat = repeat;
        return d;
    }

    private static List<Day> demo(LocalDate t) {
        int y = Math.min(2099, Math.max(1902,t.getYear()));
        List<Day> data = new ArrayList<>();
        data.add(sample("新年第一天","节日",LocalDate.of(Math.min(2099,y+1),1,1),"coast",1));
        data.get(0).pinned = true;
        data.add(sample("春节","节日",Dates.springFestival(y),"spring",4));
        data.add(sample("国际劳动节","节日",LocalDate.of(y,5,1),"peaks",1));
        data.add(sample(y + " 年的第一天","纪念日",LocalDate.of(y,1,1),"dusk",0));
        LocalDate weekend = t.plusDays(6 - t.getDayOfWeek().getValue()%7);
        if (!weekend.isAfter(Dates.MAX) && !weekend.isBefore(Dates.MIN))
            data.add(sample("周末","生活",weekend,"coast",3));
        return data;
    }
}
