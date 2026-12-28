package cn.shiridays.app;

import android.content.Context;
import android.graphics.Bitmap;
import android.graphics.Canvas;
import android.graphics.LinearGradient;
import android.graphics.Paint;
import android.graphics.Path;
import android.graphics.RadialGradient;
import android.graphics.Shader;
import android.os.Bundle;
import android.text.SpannableString;
import android.text.InputFilter;
import android.text.InputType;
import android.text.Spanned;
import android.text.style.ForegroundColorSpan;
import android.text.style.RelativeSizeSpan;
import android.util.TypedValue;
import android.view.Gravity;
import android.view.View;
import android.widget.EditText;
import android.widget.FrameLayout;
import android.widget.LinearLayout;
import android.widget.TextView;
import org.json.JSONArray;
import org.json.JSONException;
import org.json.JSONObject;
import java.time.LocalDate;
import java.time.temporal.ChronoUnit;
import java.util.ArrayList;
import java.util.List;
import java.util.Locale;
import java.util.Random;
import java.util.UUID;
import static android.view.ViewGroup.LayoutParams.MATCH_PARENT;
import static android.view.ViewGroup.LayoutParams.WRAP_CONTENT;

/** The meeting plans are independent of the day book, including its imports. */
final class Visits {
    private static final String STATE = "shiri.visits";
    private final MainActivity a;
    private List<VisitPlan> plans;
    private String selected;
    private Editor editor;

    Visits(MainActivity activity) {
        a = activity;
    }

    private static List<VisitPlan> read(Context context) throws JSONException {
        String saved = context.getSharedPreferences("visits", 0).getString("plans", "[]");
        JSONArray array = new JSONArray(saved);
        List<VisitPlan> plans = new ArrayList<>();
        for (int i = 0; i < array.length(); i++) {
            JSONObject o = array.getJSONObject(i);
            VisitPlan p = new VisitPlan(o.getString("id"), o.getString("name"),
                    LocalDate.parse(o.getString("start")), o.getInt("age"), o.getInt("until"),
                    o.getInt("period"), o.getInt("times"));
            for (VisitPlan other : plans) {
                if (other.id.equals(p.id) || other.name.equalsIgnoreCase(p.name))
                    throw new JSONException("重复的见面计划");
            }
            plans.add(p);
        }
        return plans;
    }

    private void change(VisitPlan previous, VisitPlan replacement) {
        List<VisitPlan> next = new ArrayList<>(plans);
        if (previous == null) next.add(replacement);
        else if (replacement == null) next.remove(previous);
        else next.set(next.indexOf(previous), replacement);
        try {
            JSONArray array = new JSONArray();
            for (VisitPlan p : next) {
                array.put(new JSONObject().put("id", p.id).put("name", p.name)
                        .put("start", p.start.toString()).put("age", p.age).put("until", p.until)
                        .put("period", p.period).put("times", p.times));
            }
            if (!a.getSharedPreferences("visits", 0).edit().putString("plans", array.toString()).commit()) {
                a.toast("无法保存计划，请检查可用空间。");
                return;
            }
        } catch (JSONException e) {
            a.toast("见面计划未保存，请检查输入。");
            return;
        }
        a.visitsChanged();
        open(previous == null || replacement == null ? null : replacement.id);
    }

    static String[] widget(Context context, String id) {
        try {
            for (VisitPlan p : read(context)) {
                if (p.id.equals(id)) {
                    int n = p.remaining(LocalDate.now());
                    return new String[]{p.name, n == 0 ? "已到期" : "还可相聚 " + n + " 面", p.cadence()};
                }
            }
        } catch (JSONException | RuntimeException ignored) {
            // An unreadable plan should not prevent the day widget from updating.
        }
        return null;
    }

    void show() {
        open(null);
    }

    boolean isEditing() {
        return editor != null;
    }

    void saveState(Bundle out) {
        Bundle state = new Bundle();
        state.putString("selected", selected);
        if (editor != null) state.putBundle("editor", editor.inputs());
        out.putBundle(STATE, state);
    }

    void restoreState(Bundle state) {
        Bundle saved = state == null ? null : state.getBundle(STATE);
        if (saved == null) show();
        else open(saved.getString("selected"), saved.getBundle("editor"));
    }

    void resume() {
        if (!isEditing()) open(selected);
    }

    boolean back() {
        if (isEditing()) open(selected);
        else if (selected != null) show();
        else return false;
        return true;
    }

    void open(String id) {
        open(id, null);
    }

    private void open(String id, Bundle inputs) {
        selected = null;
        editor = null;
        try {
            plans = read(a);
        } catch (JSONException | RuntimeException invalid) {
            LinearLayout page = a.page("相逢有期", "重试", this::show);
            page.addView(a.text("无法读取见面计划，原有数据已保留。", 15, a.ink, true));
            return;
        }
        LocalDate today = LocalDate.now();
        for (VisitPlan p : plans) {
            if (p.id.equals(id)) {
                selected = id;
                if (inputs == null) detail(p, today, false);
                else editor = new Editor(p, inputs);
                return;
            }
        }
        // Never turn an edit for a deleted person into a new plan.
        if (inputs != null && id == null) {
            editor = new Editor(null, inputs);
            return;
        }
        if (plans.isEmpty()) detail(new VisitPlan("demo", "妈妈", today, 60, 85, 0, 2), today, true);
        else overview(today);
    }

    private void pair(LinearLayout parent, View left, View right) {
        LinearLayout row = a.row();
        row.addView(left, a.fill());
        a.gap(row, 10);
        row.addView(right, a.fill());
        parent.addView(row);
    }

    private static String count(int n) {
        return String.format(Locale.ROOT, "%,d", n);
    }

    private void overview(LocalDate today) {
        LinearLayout page = a.page("相逢有期", "添加人物", () -> editor = new Editor(null, Bundle.EMPTY));
        int year = 0;
        for (VisitPlan p : plans) year += p.nextYear(today);
        page.addView(banner(null, today, false, year));
        a.gap(page, 14);
        LinearLayout people = a.panel();
        LinearLayout headings = a.row();
        headings.addView(a.text("见面的人", 13, a.muted, false), a.fill());
        headings.addView(a.text("预计剩余", 13, a.muted, false), WRAP_CONTENT, WRAP_CONTENT);
        people.addView(headings);
        for (VisitPlan p : plans) {
            int left = p.remaining(today);
            LinearLayout item = a.col();
            item.setPadding(0, a.dp(14), 0, a.dp(8));
            a.touch(item, () -> open(p.id));
            LinearLayout names = a.row();
            names.addView(a.text(p.name, 17, a.ink, true), a.fill());
            names.addView(a.text(left == 0 ? "已到期" : count(left) + " 面", 18,
                    left == 0 ? a.muted : a.accent, true), WRAP_CONTENT, WRAP_CONTENT);
            names.addView(a.text("  ›", 20, a.muted, false), WRAP_CONTENT, WRAP_CONTENT);
            item.addView(names);
            a.gap(item, 4);
            LinearLayout meter = a.row();
            meter.addView(a.text(p.cadence() + "   ", 13, a.muted, false), WRAP_CONTENT, WRAP_CONTENT);
            double fraction = p.progress(today);
            View track = new View(a) {
                private final Paint paint = new Paint(Paint.ANTI_ALIAS_FLAG);
                @Override protected void onDraw(Canvas canvas) {
                    int mid = getHeight() / 2;
                    paint.setColor(a.line);
                    canvas.drawRoundRect(0, 0, getWidth(), getHeight(), mid, mid, paint);
                    paint.setColor(a.accent);
                    canvas.drawRoundRect(0, 0, (float)(fraction * getWidth()), getHeight(), mid, mid, paint);
                }
            };
            meter.addView(track, new LinearLayout.LayoutParams(0, a.dp(5), 1));
            meter.addView(a.text("   已过 " + p.percent(today), 12, a.muted, false), WRAP_CONTENT, WRAP_CONTENT);
            item.addView(meter);
            people.addView(item);
        }
        page.addView(people);
        a.gap(page, 12);
        page.addView(a.text("进度从出生算到规划年龄。点开人物可调整计划或约下一面。", 13, a.muted, false));
    }

    private void detail(VisitPlan plan, LocalDate today, boolean sample) {
        LinearLayout page = sample ? a.page("相逢有期", "添加人物", () -> editor = new Editor(null, Bundle.EMPTY)) :
                a.subpage("见面计划", "调整计划", () -> editor = new Editor(plan, Bundle.EMPTY));
        page.addView(banner(plan, today, sample, 0));
        a.gap(page, 14);
        page.addView(chart(plan, today));
        a.gap(page, 14);
        if (sample) {
            page.addView(a.text("这是示例计划。添加一位想见的人，写下你们的相聚计划。", 14, a.muted, false));
            return;
        }
        page.addView(a.button("约下一面", true, () -> a.appointment(plan.name)));
        a.gap(page, 10);
        pair(page, a.button("设为小组件", false, () -> a.setVisitWidget(plan.id)),
                a.button("存图", false, () -> poster(plan, LocalDate.now())));
        a.gap(page, 12);
        TextView remove = a.button("移除人物", false, () -> a.confirm("移除「" + plan.name + "」？",
                "这份见面计划将被移除。其他人的计划和已经约好的日子都会保留。", () -> change(plan, null)));
        remove.setTextColor(a.danger);
        page.addView(remove);
    }

    private FrameLayout banner(VisitPlan p, LocalDate today, boolean sample, int year) {
        FrameLayout stack = new Sunset(a);
        LinearLayout row = a.row();
        LinearLayout caption = a.col();
        caption.setPadding(a.dp(17), a.dp(18), 0, a.dp(18));
        caption.setGravity(Gravity.CENTER_VERTICAL);
        caption.setMinimumHeight(a.dp(p == null ? 119 : 154));
        if (p == null) {
            caption.addView(a.text(plans.size() + " 份见面计划", 21, 0xfffff3ed, true));
            a.gap(caption, 7);
            caption.addView(a.text("未来一年，约有 " + count(year) + " 次相聚", 13, 0xffffdabc, false));
        } else {
            int left = p.remaining(today);
            caption.addView(a.text((sample ? "示例  ·  " : "") + "与" + p.name + "相聚", 16, 0xfffff3ed, true));
            if (left > 0) {
                SpannableString label = new SpannableString("约 " + count(left) + " 面");
                int end = label.length() - 2;
                label.setSpan(new RelativeSizeSpan(2.6f), 2, end, Spanned.SPAN_EXCLUSIVE_EXCLUSIVE);
                label.setSpan(new ForegroundColorSpan(0xffffcc9e), 2, end, Spanned.SPAN_EXCLUSIVE_EXCLUSIVE);
                TextView number = a.text("", 16, 0xffffe7d8, true);
                number.setMaxLines(1);
                number.setText(label);
                number.setAutoSizeTextTypeUniformWithConfiguration(8, 16, 1, TypedValue.COMPLEX_UNIT_SP);
                caption.addView(number);
            } else caption.addView(a.text("已到期", 30, 0xffffcc9e, true));
            caption.addView(a.text(p.cadence() + "  ·  " + p.currentAge(today) + " 至 " + p.until + " 岁",
                    13, 0xffffe2cd, false));
        }
        row.addView(caption, new LinearLayout.LayoutParams(0, WRAP_CONTENT, 63));
        row.addView(new View(a), new LinearLayout.LayoutParams(0, 1, 37));
        stack.addView(row, MATCH_PARENT, WRAP_CONTENT);
        return stack;
    }

    private LinearLayout chart(VisitPlan p, LocalDate today) {
        int left = p.remaining(today);
        LinearLayout box = a.panel();
        LinearLayout title = a.row();
        title.addView(a.text("相伴的时光", 16, a.ink, true), a.fill());
        title.addView(a.text("已过 " + p.percent(today), 14, a.danger, true), WRAP_CONTENT, WRAP_CONTENT);
        box.addView(title);
        a.gap(box, 12);
        Grid grid = new Grid(a, p.lifetime(), left);
        box.addView(grid, MATCH_PARENT, a.dp(grid.height));
        a.gap(box, 10);
        box.addView(a.text((grid.weight == 1 ? "1 格代表 1 面" : "满格代表 " + grid.weight + " 面") +
                "，灰格按已过时间折算，金色标出当前格。", 12, a.muted, false));
        a.gap(box, 14);
        a.rule(box);
        a.gap(box, 14);
        String text = left == 0 ? "计划已到期，仍可继续约下一面。" :
                "未来一年，约有 " + count(p.nextYear(today)) + " 次相聚。";
        box.addView(a.text(text, 15, a.danger, true));
        if (left > 0 && p.period == 0 && p.times < 365) {
            VisitPlan more = new VisitPlan(p.id, p.name, p.start, p.age, p.until, 0, p.times + 1);
            int difference = more.remaining(today) - left;
            if (difference > 0) {
                a.gap(box, 4);
                box.addView(a.text("每年多见 1 次，就能多见约 " + difference + " 面。", 13, a.ink, false));
            }
        }
        long days = Math.max(0, ChronoUnit.DAYS.between(today, p.end));
        a.gap(box, 5);
        box.addView(a.text("规划至 " + p.end.toString().replace('-', '.') + "   ·   还剩 " + days + " 天",
                12, a.muted, false));
        return box;
    }

    private void poster(VisitPlan p, LocalDate today) {
        // Measure independently of the phone viewport. Never capture the buttons or other plans.
        LinearLayout poster = a.col();
        poster.setBackgroundColor(a.bg);
        int pad = a.dp(18);
        poster.setPadding(pad, pad, pad, pad);
        LinearLayout title = a.row();
        title.addView(a.text("相逢有期", 18, a.ink, true), a.fill());
        title.addView(a.text("拾日  /  " + today, 13, a.muted, false), WRAP_CONTENT, WRAP_CONTENT);
        poster.addView(title);
        a.gap(poster, 14);
        poster.addView(banner(p, today, false, 0));
        a.gap(poster, 14);
        poster.addView(chart(p, today));
        a.gap(poster, 12);
        poster.addView(a.text("按设定的见面频率和规划年龄估算，仅供参考。", 12, a.muted, false));
        int width = a.dp(416);
        poster.measure(View.MeasureSpec.makeMeasureSpec(width, View.MeasureSpec.EXACTLY),
                View.MeasureSpec.makeMeasureSpec(0, View.MeasureSpec.UNSPECIFIED));
        int height = poster.getMeasuredHeight();
        poster.layout(0, 0, width, height);
        float scale = 1440f / width;
        Bitmap bmp = Bitmap.createBitmap(1440, Math.round(height * scale), Bitmap.Config.ARGB_8888);
        Canvas canvas = new Canvas(bmp);
        canvas.scale(scale, scale);
        poster.draw(canvas);
        a.savePng(bmp, "相逢有期-" + p.name.replaceAll("[^\\p{L}\\p{N}_-]", "_") + "-" + today + ".png");
    }
    /** Draft stays detached until Save. A changed frequency previews a new estimate immediately. */
    private final class Editor {
        final VisitPlan original;
        final String id;
        final LocalDate today = LocalDate.now();
        final EditText name, age, until, times;
        final TextView hint, estimate, save;
        final LinearLayout tabs;
        VisitPlan draft;
        int period;
        String lastCount;

        // Preserve the actual text, even when a partially entered form has no valid draft yet.
        Bundle inputs() {
            Bundle fields = new Bundle();
            fields.putString("name", name.getText().toString());
            fields.putString("age", age.getText().toString());
            fields.putString("until", until.getText().toString());
            fields.putString("times", times.getText().toString());
            fields.putString("lastCount", lastCount);
            fields.putInt("period", period);
            return fields;
        }

        Editor(VisitPlan current, Bundle fields) {
            original = current;
            id = current == null ? UUID.randomUUID().toString() : current.id;
            LinearLayout page = a.subpage(current == null ? "添加人物" : "调整计划", null, null);
            LinearLayout form = a.panel();
            form.addView(a.text("见面的人", 15, a.ink, true));
            a.gap(form, 8);
            name = a.field("姓名或称呼", fields.getString("name", current == null ? "" : current.name));
            name.setSingleLine();
            name.setFilters(new InputFilter[]{new InputFilter.LengthFilter(20)});
            form.addView(name);
            a.gap(form, 8);
            LinearLayout presets = a.row();
            for (String label : VisitPlan.NAMES) {
                TextView chip = a.text(label, 13, a.accent, true);
                chip.setGravity(Gravity.CENTER);
                chip.setMinHeight(a.dp(42));
                if (presets.getChildCount() > 0) a.gap(presets, 4);
                chip.setBackground(a.shape(a.soft, 9, false));
                a.touch(chip, () -> useName(label));
                if (taken(label)) {
                    chip.setEnabled(false);
                    chip.setTextColor(a.muted);
                    chip.setAlpha(.55f);
                }
                presets.addView(chip, a.fill());
            }
            form.addView(presets);
            a.gap(form, 12);
            pair(form, a.text("现在的年龄", 14, a.ink, true), a.text("规划到几岁", 14, a.ink, true));
            a.gap(form, 8);
            age = numeric("当前年龄", fields.getString("age", current == null ? "" : String.valueOf(current.currentAge(today))));
            until = numeric("规划年龄", fields.getString("until", current == null ? "85" : String.valueOf(current.until)));
            pair(form, age, until);
            a.gap(form, 18);
            form.addView(a.text("见面频率", 15, a.ink, true));
            a.gap(form, 9);
            tabs = a.row();
            form.addView(tabs);
            a.gap(form, 10);
            LinearLayout counts = a.row();
            times = numeric("见面次数", fields.getString("times", current == null ? "4" : String.valueOf(current.times)));
            counts.addView(a.text("见面次数   ", 14, a.ink, false), WRAP_CONTENT, WRAP_CONTENT);
            counts.addView(times, a.fill());
            counts.addView(a.text("  次", 14, a.ink, false), WRAP_CONTENT, WRAP_CONTENT);
            form.addView(counts);
            page.addView(form);
            a.gap(page, 12);
            LinearLayout preview = a.panel();
            preview.addView(a.text("往后的相聚，约有", 14, a.ink, true));
            estimate = a.text("", 26, a.danger, true);
            hint = a.text("", 13, a.muted, false);
            preview.addView(estimate);
            preview.addView(hint);
            page.addView(preview);
            a.gap(page, 14);
            save = a.button("保存计划", true, () -> {
                if (draft != null) change(original, draft);
            });
            page.addView(save);
            for (EditText field : new EditText[]{name, age, until, times}) a.observe(field, value -> update());
            lastCount = fields.getString("lastCount", "4");
            period = fields.getInt("period", current == null ? 0 : current.period);
            select(period);
        }

        private EditText numeric(String label, String value) {
            EditText field = a.field(label, value);
            field.setSingleLine();
            field.setInputType(InputType.TYPE_CLASS_NUMBER);
            field.setSelectAllOnFocus(true);
            field.setFilters(new InputFilter[]{new InputFilter.LengthFilter(3)});
            field.setContentDescription(label);
            return field;
        }

        private boolean taken(String who) {
            for (VisitPlan p : plans) {
                if (p != original && p.name.equalsIgnoreCase(who)) return true;
            }
            return false;
        }

        private void useName(String label) {
            name.setText(label);
            age.requestFocus();
        }

        private void select(int unit) {
            int previous = period;
            period = unit;
            tabs.removeAllViews();
            for (int i = 0; i < VisitPlan.UNITS.length; i++) {
                int index = i;
                if (i > 0) a.gap(tabs, 5);
                TextView tab = a.button(VisitPlan.UNITS[i], unit == i, () -> select(index));
                tab.setPadding(0, a.dp(8), 0, a.dp(8));
                tab.setSelected(unit == i);
                tabs.addView(tab, a.fill());
            }
            if (previous != 3 && period == 3) {
                lastCount = times.getText().toString();
                times.setText("1");
            }
            if (previous == 3 && period != 3) times.setText(lastCount);
            times.setEnabled(period != 3);
            times.setAlpha(period == 3 ? .6f : 1f);
            update();
        }

        private int number(EditText field) {
            try {
                return Integer.parseInt(field.getText().toString());
            } catch (NumberFormatException empty) {
                return -1;
            }
        }

        private void update() {
            String who = name.getText().toString().trim();
            int current = number(age), target = number(until), count = number(times);
            try {
                if (taken(who)) throw new IllegalArgumentException("已有这个称呼，请换一个。");
                draft = original == null ? new VisitPlan(id, who, today, current, target, period, count) :
                        original.edit(today, who, current, target, period, count);
                estimate.setText(count(draft.remaining(today)) + " 面");
                hint.setText("按" + draft.cadence() + "，估算到 " + draft.end.toString().replace('-', '.') + "。");
                hint.setTextColor(a.muted);
            } catch (IllegalArgumentException error) {
                draft = null;
                estimate.setText("—");
                hint.setText(error.getMessage());
                hint.setTextColor(age.length() == 0 ? a.muted : a.danger);
            }
            save.setEnabled(draft != null);
            save.setAlpha(draft == null ? .45f : 1f);
        }
    }

    private static final class Grid extends View {
        final int height, weight, cells, total, left;
        final boolean dark;
        private final Paint paint = new Paint(Paint.ANTI_ALIAS_FLAG);

        Grid(MainActivity a, int total, int left) {
            super(a);
            this.total = total;
            this.left = left;
            dark = a.dark;
            int size = 1;
            for (int scale : new int[]{1, 2, 5, 10, 20, 50, 100, 200}) {
                size = scale;
                if (total <= 420 * scale) break;
            }
            weight = size;
            cells = (total + weight - 1) / weight;
            height = cells > 300 ? 145 : cells > 125 ? 119 : cells > 65 ? 91 : 65;
            setContentDescription("按当前频率折算的见面机会，约剩 " + left + " 面。每满格 " + weight + " 面。");
        }

        @Override protected void onDraw(Canvas canvas) {
            float w = getWidth(), h = getHeight();
            if (w == 0 || h == 0) return;
            int rows = Math.max(1, Math.round((float) Math.sqrt(cells * h / w)));
            int cols = (cells + rows - 1) / rows;
            float dp = getResources().getDisplayMetrics().density;
            float dx = Math.min(36 * dp, w / cols), dy = h / rows;
            float width = dx * .75f, height = Math.min(width, Math.min(15 * dp, dy * .75f));
            float r = height * .25f;
            for (int i = 0; i < cells; i++) {
                int start = i * weight, end = Math.min(total, start + weight);
                int live = Math.max(0, end - Math.max(start, total - left));
                float x = (i % cols) * dx + (dx - width) / 2;
                float y = (i / cols) * dy + (dy - height) / 2;
                float finish = x + Math.max(dp, width * (end - start) / weight);
                if (live < end - start) {
                    paint.setColor(dark ? 0xff464b53 : 0xffe0e4e5);
                    canvas.drawRoundRect(x, y, finish, y + height, r, r, paint);
                }
                if (live == 0) continue;
                boolean current = start <= total - left;
                float begin = Math.max(x, finish - Math.max(dp, width * live / weight));
                paint.setColor(current ? 0xffffb54f : dark ? 0xffff856c : 0xffed6147);
                canvas.drawRoundRect(begin, y, finish, y + height, r, r, paint);
                if (current) {
                    paint.setStyle(Paint.Style.STROKE);
                    paint.setStrokeWidth(dp);
                    paint.setColor(dark ? 0xffffd489 : 0xffc55c19);
                    canvas.drawRoundRect(begin - dp, y - dp, finish + dp, y + height + dp, r, r, paint);
                    paint.setStyle(Paint.Style.FILL);
                }
            }
        }
    }
    /** Adapt the desktop's sunset to narrow cards. Only the shoreline stretches. */
    private static final class Sunset extends FrameLayout {
        private final Paint paint = new Paint(Paint.ANTI_ALIAS_FLAG);
        private final Path path = new Path();
        private final boolean dark;

        Sunset(MainActivity a) {
            super(a);
            setWillNotDraw(false);
            dark = a.dark;
        }

        private void shape(Canvas c, int color, float... points) {
            path.rewind();
            path.moveTo(points[0], points[1]);
            for (int i = 2; i < points.length; i += 2) path.lineTo(points[i], points[i + 1]);
            path.close();
            paint.setColor(color);
            c.drawPath(path, paint);
        }

        @Override protected void onDraw(Canvas c) {
            float w = getWidth(), h = getHeight();
            if (h <= 0 || w <= 0) return;
            float radius = getResources().getDisplayMetrics().density * 16;
            path.rewind();
            path.addRoundRect(0, 0, w, h, radius, radius, Path.Direction.CW);
            c.save();
            c.clipPath(path);
            c.scale(h / 200, h / 200);
            float width = 200 * w / h, fit = Math.min(1, width / 630);
            float sun = .715f * width, r = Math.min(39, width * .074f);
            paint.setShader(new LinearGradient(0, 0, 0, 200, new int[]{dark ? 0xff41324f : 0xff783f5d,
                    dark ? 0xffa34758 : 0xffed6860, 0xffffaf68, 0xffdd5865, 0xff42203b},
                    new float[]{0, .32f, .60f, .64f, 1}, Shader.TileMode.CLAMP));
            c.drawRect(0, 0, width, 200, paint);
            paint.setShader(new RadialGradient(sun, 95, r * 3.5f, 0xffffdb87, 0x00ffa158, Shader.TileMode.CLAMP));
            c.drawRect(0, 0, width, 180, paint);
            paint.setShader(null);
            paint.setColor(0x26ffebab);
            c.drawCircle(sun, 95, r + 8, paint);
            paint.setShader(new LinearGradient(0, 95 - r, 0, 95 + r, 0xfffffbdc, 0xffffd172, Shader.TileMode.CLAMP));
            c.drawCircle(sun, 95, r, paint);
            paint.setShader(null);
            c.save();
            c.scale(width / 800, 1);
            shape(c, 0x49ffc492, 369,17,481,24,453,24,520,30,427,25);
            shape(c, 0x61ffd3a0, 601,64,654,58,649,57,800,34,800,49,764,52,778,49,688,59,714,54);
            shape(c, 0x89ffe3a9, 550,103,598,100,618,101,645,100,709,101,596,104);
            shape(c, 0xffd56761, 313,78,421,72,437,85,458,91,465,89,491,103,504,104,518,111,
                    559,121,578,111,585,113,628,93,636,95,661,85,668,87,707,68,730,79,770,65,800,62,800,131,313,131);
            shape(c, 0xffb3555b, 569,124,596,117,610,111,620,111,635,103,644,104,668,94,682,96,718,83,
                    724,84,756,71,800,74,800,128);
            shape(c, 0xff9b4654, 577,125,620,118,641,111,649,112,681,101,695,102,728,90,742,91,747,88,
                    764,86,775,79,800,75,800,130);
            paint.setShader(new LinearGradient(0, 124, 0, 200, 0xffee8b69, 0xff8a3a55, Shader.TileMode.CLAMP));
            c.drawRect(0, 124, 800, 200, paint);
            paint.setShader(null);
            c.restore();
            Random random = new Random(782);
            for (int i = 0; i < 78; i++) {
                float y = 125 + random.nextFloat() * 56;
                float delta = (random.nextFloat() - .5f) * r * (i % 3 == 0 ? 5 : 1.4f);
                float length = 2 + random.nextFloat() * r * .65f;
                paint.setColor(Math.abs(delta) > .89f * r ? 0x42963750 : Math.abs(delta) < .36f * r ? 0xdbfff0a4 : 0xadffbb76);
                c.drawRoundRect(sun + delta - length / 2, y, sun + delta + length / 2,
                        y + .5f + (y - 125) / 54, 1, 1, paint);
            }
            c.save();
            c.scale(width / 800, 1);
            shape(c, 0xff7f3950, 330,88,396,71,418,89,449,100,455,105,473,109,485,117,506,122,529,129,384,132);
            shape(c, 0xff512942, 800,105,766,111,756,122,730,127,716,127,691,134,642,140,713,142,673,145,800,154);
            shape(c, 0xff4b233d, 0,123,399,93,485,148,511,153,471,154,522,157,372,165,0,165);
            shape(c, 0xff391b31, 0,155,422,155,461,162,485,166,503,172,564,186,594,176,633,171,660,175,
                    755,177,800,142,800,201,0,201);
            shape(c, 0xff25182d, 0,176,475,176,510,186,556,185,568,181,593,181,623,178,653,182,684,180,
                    724,178,763,169,800,162,800,201,0,201);
            shape(c, 0xff8d4050, 530,186,589,179,647,177,637,179,673,180,623,181,608,184,599,182);
            c.restore();
            c.save();
            c.translate(width * .85f, 184);
            c.scale(fit, fit);
            bench(c);
            c.restore();
            paint.setShader(new LinearGradient(0, 0, width, 0, new int[]{dark ? 0xff1e182a : 0xff322039,
                    dark ? 0xff2f1d33 : 0xff49233b, 0xe3552537, 0x00512235},
                    new float[]{0, .39f, .55f, .69f}, Shader.TileMode.CLAMP));
            c.drawRect(0, 0, width, 200, paint);
            paint.setShader(null);
            c.translate(width * .637f, 44);
            c.scale(fit, fit);
            shape(c, 0xff55243a, -13,0,-7,-2,-2,2,1,-5,9,-6,2,-3,-2,5,-7,0);
            shape(c, 0xff703945, 13,12,18,12,20,15,22,11,27,11,23,13,20,18,17,14);
            c.restore();
        }

        private void bench(Canvas c) {
            shape(c, 0xff241525, -38,-34,0,-36,36,-30,35,-19,30,-17,33,-5,38,0,24,0,19,-20,17,-20,
                    14,-5,15,0,5,0,3,-18,-6,-22,-7,-7,-5,-2,-16,-2,-18,-21,-27,-21,-33,-6,-31,-2,-45,-2,-41,-7);
            paint.setColor(0xff30182a);
            c.drawCircle(-18, -81, 14, paint);
            shape(c, 0xff30182a, -49,-44,-42,-57,-28,-64,-27,-70,-12,-76,-11,-64,5,-55,9,-28,-46,-28);
            shape(c, 0xff56273a, -45,-51,-26,-63,-18,-62,-11,-64,-7,-61,-8,-56,-31,-54,-37,-49);
            paint.setColor(0xff432038);
            c.drawCircle(17, -72, 13, paint);
            shape(c, 0xff432038, -1,-29,1,-55,9,-58,10,-64,24,-67,23,-58,38,-52,41,-30);
            shape(c, 0xff975660, 6,-72,8,-81,17,-85,27,-80,29,-76,30,-68,24,-71,10,-74,9,-69);
            shape(c, 0xff6c3549, 5,-57,13,-60,28,-57,40,-51,36,-44,17,-52);
            shape(c, 0xff2c172b, -15,-61,7,-56,31,-56,30,-49,6,-46,4,-38,-20,-41);
            shape(c, 0xffa85650, 30,-56,39,-53,42,-48,40,-47,36,-51,36,-46,29,-50);
            paint.setColor(0xff241326);
            c.drawRect(-57, -49, -51, 2, paint);
            c.drawRect(51, -49, 57, 2, paint);
            c.drawRect(-67, -18, 67, -12, paint);
            for (int i = 0; i < 3; i++) {
                int y = -46 + 9 * i;
                paint.setColor(0xff261426);
                c.drawRoundRect(-65, y, 65, y + 7, 1, 1, paint);
                paint.setColor(0xffa74f4f);
                c.drawRect(-64, y, 64, y + 1, paint);
            }
        }
    }
}
