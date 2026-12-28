package cn.shiridays.app;

import android.content.Context;
import android.graphics.*;
import android.media.ExifInterface;
import android.net.Uri;

import java.io.*;
import java.util.UUID;

/** Read the granted document once. Keep only an oriented, metadata-free JPEG. */
final class PhotoImport {
    private static final int MB = 1024 * 1024, MAX_EDGE = 2560;

    private PhotoImport() {}

    static String read(Context c, Uri uri) throws IOException {
        File source = File.createTempFile("photo-", ".tmp", c.getCacheDir());
        try {
            try (InputStream in = c.getContentResolver().openInputStream(uri);
                 OutputStream out = new FileOutputStream(source)) {
                if (in == null) throw new IOException("无法打开照片。");
                byte[] buf = new byte[32768];
                int size = 0, count;
                while ((count = in.read(buf)) != -1) {
                    size += count;
                    if (size > 40 * MB) throw new IOException("请选择 40 MB 以内的照片。");
                    out.write(buf, 0, count);
                }
            }
            return convert(c.getFilesDir(), source);
        } catch (SecurityException | IllegalArgumentException e) {
            throw new IOException("无法读取照片，请重新选择。", e);
        } catch (OutOfMemoryError e) {
            throw new IOException("内存不足，请选择尺寸较小的照片。", e);
        } finally {
            source.delete();
        }
    }

    static String convert(File dir, File source) throws IOException {
        String path = source.getPath();
        BitmapFactory.Options options = new BitmapFactory.Options();
        options.inJustDecodeBounds = true;
        BitmapFactory.decodeFile(path, options);
        boolean jpeg = "image/jpeg".equals(options.outMimeType);
        if (!jpeg && !"image/png".equals(options.outMimeType) && !"image/bmp".equals(options.outMimeType)) {
            throw new IOException("请选择 JPG、PNG 或 BMP 图片。");
        }
        int w = options.outWidth, h = options.outHeight;
        if (w < 1 || h < 1 || w > 36000 || h > 36000 || (long) w * h > 65000000) {
            throw new IOException("图片尺寸过大，请选择 6500 万像素以内的图片。");
        }
        int orientation = 1;
        if (jpeg) {
            try (InputStream metadata = new BufferedInputStream(new FileInputStream(source))) {
                orientation = new ExifInterface(metadata).getAttributeInt(ExifInterface.TAG_ORIENTATION, 1);
            } catch (IOException ignored) {
                // An unreadable EXIF header need not make a decodable image unusable.
            }
        }
        // Bound peak memory while retaining detail for the full-size poster.
        int sample = 1;
        while (Math.max(w, h) >= MAX_EDGE * sample * 2 || (long) w * h > 10000000L * sample * sample) {
            sample *= 2;
        }
        options.inJustDecodeBounds = false;
        options.inSampleSize = sample;
        options.inPreferredColorSpace = ColorSpace.get(ColorSpace.Named.SRGB);
        Bitmap original = BitmapFactory.decodeFile(path, options);
        if (original == null) throw new IOException("照片无法解码。");
        Bitmap clean;
        try {
            clean = render(original, orientation);
        } finally {
            original.recycle();
        }
        try {
            File dest = new File(dir, UUID.randomUUID().toString().replace("-", "") + ".jpg");
            if (!dest.createNewFile()) throw new IOException("无法创建照片副本。");
            boolean saved = false;
            try {
                try (FileOutputStream out = new FileOutputStream(dest)) {
                    if (!clean.compress(Bitmap.CompressFormat.JPEG, 91, out)) {
                        throw new IOException("照片压缩失败。");
                    }
                    out.getFD().sync();
                }
                if (dest.length() > 10 * MB) throw new IOException("压缩后照片超过 10 MB，请选择较小的图片。");
                saved = true;
                return dest.getName();
            } finally {
                if (!saved) dest.delete();
            }
        } finally {
            clean.recycle();
        }
    }

    private static Bitmap render(Bitmap src, int orientation) {
        Matrix matrix = new Matrix();
        switch (orientation) {
            case ExifInterface.ORIENTATION_FLIP_HORIZONTAL: matrix.setScale(-1, 1); break;
            case ExifInterface.ORIENTATION_ROTATE_180: matrix.setRotate(180); break;
            case ExifInterface.ORIENTATION_FLIP_VERTICAL: matrix.setScale(1, -1); break;
            case ExifInterface.ORIENTATION_TRANSPOSE:
                matrix.setRotate(90); matrix.postScale(-1, 1); break;
            case ExifInterface.ORIENTATION_ROTATE_90: matrix.setRotate(90); break;
            case ExifInterface.ORIENTATION_TRANSVERSE:
                matrix.setRotate(90); matrix.postScale(1, -1); break;
            case ExifInterface.ORIENTATION_ROTATE_270: matrix.setRotate(270); break;
        }
        RectF bounds = new RectF(0, 0, src.getWidth(), src.getHeight());
        matrix.mapRect(bounds);
        matrix.postTranslate(-bounds.left, -bounds.top);
        float scale = Math.min(1f, MAX_EDGE / Math.max(bounds.width(), bounds.height()));
        int width = Math.max(1, Math.round(bounds.width() * scale));
        int height = Math.max(1, Math.round(bounds.height() * scale));
        matrix.postScale(width / bounds.width(), height / bounds.height());
        Bitmap result = Bitmap.createBitmap(width, height, Bitmap.Config.ARGB_8888);
        Canvas canvas = new Canvas(result);
        canvas.drawColor(Color.WHITE);
        canvas.drawBitmap(src, matrix, new Paint(Paint.FILTER_BITMAP_FLAG));
        return result;
    }
}
