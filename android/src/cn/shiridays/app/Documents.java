package cn.shiridays.app;

import android.app.Activity;
import android.app.AlertDialog;
import android.content.ContentResolver;
import android.content.Intent;
import android.graphics.Bitmap;
import android.net.Uri;
import android.os.Bundle;
import android.widget.LinearLayout;
import android.widget.ProgressBar;

import java.io.*;
import java.time.LocalDateTime;
import java.time.format.DateTimeFormatter;
import java.util.*;
import java.util.concurrent.Callable;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;
import java.util.function.Consumer;

/** Storage Access Framework integration. No storage permission or persistent URI grants. */
final class Documents {
    private static final int PNG = 100, SHIRI = 101, JSON = 102, IMPORT = 103;
    private static final String PENDING = "shiri.pendingPoster";
    private static final ExecutorService IO = Executors.newSingleThreadExecutor();
    private final MainActivity a;
    private File poster;
    private AlertDialog busy, confirm;
    private boolean closed;

    Documents(MainActivity activity) {
        a = activity;
    }

    // The system picker can outlive the Activity. Never put a poster bitmap in a Bundle.
    void saveState(Bundle out) {
        if (poster != null) out.putString(PENDING, poster.getName());
    }

    void restoreState(Bundle state) {
        if (state == null) return;
        String name = state.getString(PENDING);
        if (name != null && name.matches("poster-[0-9a-f]{32}\\.png")) {
            poster = new File(a.getCacheDir(), name);
        }
    }

    void close() {
        closed = true;
        if (busy != null) busy.dismiss();
        if (confirm != null) confirm.dismiss();
        if (a.isFinishing()) dropPoster();
    }

    private void dropPoster() {
        File f = poster;
        poster = null;
        if (f != null) IO.execute(f::delete);
    }

    private boolean alive() {
        return !closed && !a.isFinishing() && !a.isDestroyed();
    }

    private void pick(Intent intent, int request) {
        try {
            a.startActivityForResult(intent.addCategory(Intent.CATEGORY_OPENABLE), request);
        } catch (RuntimeException e) {
            if (request == PNG) dropPoster();
            a.toast("无法打开系统文件选择器。");
        }
    }

    void restore() {
        // .shiri and .bak often have no registered MIME type. Backup.read checks the content.
        pick(new Intent(Intent.ACTION_OPEN_DOCUMENT).setType("*/*"), IMPORT);
    }

    void export(boolean covers) {
        String stamp = LocalDateTime.now().format(DateTimeFormatter.ofPattern("yyyyMMdd-HHmmss", Locale.ROOT));
        String name = "拾日备份-" + stamp + (covers ? ".shiri" : ".json");
        pick(new Intent(Intent.ACTION_CREATE_DOCUMENT)
                .setType(covers ? "application/octet-stream" : "application/json")
                .putExtra(Intent.EXTRA_TITLE, name), covers ? SHIRI : JSON);
    }

    void savePng(Bitmap bmp, String name) {
        if (bmp == null || bmp.isRecycled()) {
            a.toast("海报生成失败，请重试。");
            return;
        }
        String base = name.replaceFirst("(?i)\\.png$", "").replaceAll("[\\p{Cntrl}/\\\\:*?\"<>|]", "_");
        if (base.codePointCount(0, base.length()) > 55) base = base.substring(0, base.offsetByCodePoints(0, 55));
        String title = (base.trim().isEmpty() ? "拾日海报" : base.trim()) + ".png";
        work("正在生成海报", () -> {
            File f = new File(a.getCacheDir(), "poster-" + UUID.randomUUID().toString().replace("-", "") + ".png");
            boolean done = false;
            try {
                try (OutputStream out = new BufferedOutputStream(new FileOutputStream(f))) {
                    if (!bmp.compress(Bitmap.CompressFormat.PNG, 100, out)) throw new IOException("无法生成海报。");
                }
                done = true;
                return f;
            } finally {
                bmp.recycle();
                if (!done) f.delete();
            }
        }, file -> {
            dropPoster();
            poster = file;
            pick(new Intent(Intent.ACTION_CREATE_DOCUMENT).setType("image/png")
                    .putExtra(Intent.EXTRA_TITLE, title), PNG);
        }, File::delete);
    }

    void result(int request, int code, Intent data) {
        if (request < PNG || request > IMPORT || !alive()) return;
        Uri uri = data == null ? null : data.getData();
        if (code != Activity.RESULT_OK || uri == null || !ContentResolver.SCHEME_CONTENT.equals(uri.getScheme())) {
            if (request == PNG) dropPoster();
            if (code != Activity.RESULT_CANCELED) a.toast("未取得有效的文件，请重新选择。");
            return;
        }
        if (request == IMPORT) {
            importBook(uri);
            return;
        }
        File image = poster;
        if (request == PNG) poster = null;
        List<Day> snapshot = new ArrayList<>();
        if (request != PNG) {
            android.content.SharedPreferences notified = a.getSharedPreferences("notified", 0);
            for (Day d : a.lib.days) {
                Day copy = d.copy();
                copy.lastAlert = notified.getString(d.id, d.lastAlert);
                snapshot.add(copy);
            }
        }
        work(request == PNG ? "正在保存海报" : "正在导出备份", () -> {
            try {
                if (request == PNG && (image == null || image.length() == 0)) {
                    throw new IOException("临时海报已失效，请重新存图。");
                }
                try (OutputStream raw = a.getContentResolver().openOutputStream(uri, "wt")) {
                    if (raw == null) throw new IOException("无法写入所选位置。");
                    if (request == PNG) {
                        try (InputStream in = new FileInputStream(image)) {
                            byte[] buf = new byte[32768];
                            int n;
                            while ((n = in.read(buf)) != -1) raw.write(buf, 0, n);
                        }
                    } else {
                        Backup.write(a.getFilesDir(), raw, snapshot, request == SHIRI);
                    }
                    raw.flush();
                }
                return request == PNG ? "海报已保存" : "已导出 " + snapshot.size() + " 个日子";
            } finally {
                if (request == PNG && image != null) image.delete();
            }
        }, a::toast, ignored -> {});
    }

    private void importBook(Uri uri) {
        Set<String> existing = new HashSet<>();
        for (Day d : a.lib.days) existing.add(d.id.toLowerCase(Locale.ROOT));
        work("正在读取备份", () -> {
            File dir = a.getFilesDir();
            List<Day> incoming = null;
            boolean success = false;
            try {
                try (InputStream in = a.getContentResolver().openInputStream(uri)) {
                    if (in == null) throw new IOException("无法打开所选文件。");
                    incoming = Backup.read(dir, in);
                }
                Iterator<Day> iterator = incoming.iterator();
                while (iterator.hasNext()) {
                    Day day = iterator.next();
                    if (existing.contains(day.id.toLowerCase(Locale.ROOT))) {
                        if (!day.photo.isEmpty()) new File(dir, day.photo).delete();
                        iterator.remove();
                    }
                }
                success = true;
                return incoming;
            } finally {
                if (!success && incoming != null) discard(incoming);
            }
        }, this::confirmImport, this::discard);
    }

    private void discard(List<Day> incoming) {
        File dir = a.getFilesDir();
        for (Day d : incoming) if (!d.photo.isEmpty()) new File(dir, d.photo).delete();
    }

    private void confirmImport(List<Day> incoming) {
        int count = incoming.size();
        if (count == 0) {
            a.toast("备份中没有可新增的日子。");
            return;
        }
        if (a.lib.days.size() + count > 5000) {
            IO.execute(() -> discard(incoming));
            a.toast("合并后超过 5000 条，未导入。");
            return;
        }
        confirm = a.dialog().setTitle("导入 " + count + " 个日子？")
                .setMessage("只添加新日子，保留已有日子、见面计划和偏好设置。")
                .setNegativeButton("取消", null)
                .setPositiveButton("导入", (dialog, which) -> {
                    List<Day> next = new ArrayList<>(a.lib.days);
                    next.addAll(incoming);
                    if (a.commit(next)) {
                        incoming.clear(); // The library now owns the newly created photos.
                        a.toast("已导入 " + count + " 个日子");
                        a.afterImport();
                    }
                }).create();
        // Back, outside tap, Cancel, a failed commit or activity teardown all roll back.
        confirm.setOnDismissListener(dialog -> {
            confirm = null;
            if (!incoming.isEmpty()) IO.execute(() -> discard(incoming));
        });
        confirm.show();
    }

    private <T> void work(String label, Callable<T> action, Consumer<T> ready, Consumer<T> abandoned) {
        LinearLayout content = a.row();
        a.pad(content, 24, 22);
        content.addView(new ProgressBar(a), a.dp(30), a.dp(30));
        a.gap(content, 16);
        content.addView(a.text(label + "…", 16, a.ink, false), a.fill());
        busy = a.dialog().setView(content).setCancelable(false).show();
        IO.execute(() -> {
            try {
                T value = action.call();
                a.runOnUiThread(() -> {
                    if (!alive()) {
                        IO.execute(() -> abandoned.accept(value));
                        return;
                    }
                    busy.dismiss();
                    busy = null;
                    ready.accept(value);
                });
            } catch (Exception | OutOfMemoryError error) {
                String message = errorText(error);
                a.runOnUiThread(() -> {
                    if (!alive()) return;
                    busy.dismiss();
                    busy = null;
                    a.dialog().setTitle("操作未完成").setMessage(message).setPositiveButton("知道了", null).show();
                });
            }
        });
    }

    private static String errorText(Throwable error) {
        if (error instanceof EOFException) return "文件为空或不完整，请选择完整的拾日备份。";
        if (error instanceof SecurityException) return "没有文件访问权限，请重新选择文件或保存位置。";
        if (error instanceof OutOfMemoryError) return "可用内存不足，请关闭其他应用后重试。";
        String message = error.getMessage();
        if (message != null && message.contains("ENOSPC")) return "存储空间不足，请清理空间后重试。";
        if (error instanceof IOException && message != null && message.length() < 80 && message.endsWith("。")) {
            return message;
        }
        return "请检查备份文件、访问权限和剩余存储空间，再试一次。";
    }
}
