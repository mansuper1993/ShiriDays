package cn.shiridays.app;

import android.content.SharedPreferences;
import android.content.res.ColorStateList;
import android.graphics.Canvas;
import android.graphics.Paint;
import android.graphics.Path;
import android.graphics.drawable.GradientDrawable;
import android.text.Editable;
import android.text.InputType;
import android.text.TextWatcher;
import android.view.Gravity;
import android.view.MotionEvent;
import android.view.View;
import android.view.inputmethod.InputMethodManager;
import android.widget.CheckBox;
import android.widget.EditText;
import android.widget.LinearLayout;
import android.widget.TextView;

import java.time.DateTimeException;
import java.time.LocalDate;
import java.time.format.DateTimeFormatter;
import java.time.format.ResolverStyle;
import java.time.temporal.ChronoUnit;
import java.util.Locale;

import static android.view.ViewGroup.LayoutParams.MATCH_PARENT;
import static android.view.ViewGroup.LayoutParams.WRAP_CONTENT;

/** Date arithmetic and calendar progress. All differences count local civil days. */
final class TimeTools {
    private final MainActivity a;
    private final int gold, danger;
    private static final DateTimeFormatter FLEXIBLE =
            DateTimeFormatter.ofPattern("uuuu-M-d", Locale.ROOT).withResolverStyle(ResolverStyle.STRICT);
    private static final DateTimeFormatter LONG = DateTimeFormatter.ofPattern("uuuu 年 M 月 d 日", Locale.ROOT);

    TimeTools(MainActivity a) {
        this.a = a;
        gold = a.dark ? 0xffffbc76 : 0xffec9443;
        danger = a.dark ? 0xffff9787 : 0xffb33e37;
    }

    private static LocalDate parse(String value, LocalDate max) {
        String s = value.trim().replace('/', '-').replace('.', '-');
        if (s.matches("[0-9]{4}年[0-9]{1,2}月[0-9]{1,2}日")) {
            s = s.substring(0, s.length() - 1).replace('年', '-').replace('月', '-');
        }
        try {
            LocalDate date = LocalDate.parse(s, s.matches("[0-9]{8}") ? DateTimeFormatter.BASIC_ISO_DATE : FLEXIBLE);
            return date.isBefore(Dates.MIN) || date.isAfter(max) ? null : date;
        } catch (DateTimeException invalid) {
            return null;
        }
    }

    private static String info(LocalDate d) {
        return "星期" + "一二三四五六日".charAt(d.getDayOfWeek().getValue() - 1) + "  ·  农历" + Dates.lunar(d);
    }

    private static int number(EditText field) {
        try {
            return Integer.parseInt(field.getText().toString().trim());
        } catch (NumberFormatException invalid) {
            return -1;
        }
    }

    private EditText numeric(String hint, int value) {
        EditText field = a.field(hint, Integer.toString(value));
        field.setInputType(InputType.TYPE_CLASS_NUMBER);
        field.setSingleLine();
        field.setSelectAllOnFocus(true);
        field.setContentDescription(hint);
        return field;
    }

    private void hideKeys(View view) {
        InputMethodManager keyboard = a.getSystemService(InputMethodManager.class);
        if (keyboard != null) keyboard.hideSoftInputFromWindow(view.getWindowToken(), 0);
        view.clearFocus();
    }

    private static void watch(EditText field, Runnable changed) {
        field.addTextChangedListener(new TextWatcher() {
            public void beforeTextChanged(CharSequence s, int start, int count, int after) {}
            public void onTextChanged(CharSequence s, int start, int before, int count) {}
            public void afterTextChanged(Editable s) { changed.run(); }
        });
    }

    private void part(LinearLayout row, View child, float weight) {
        LinearLayout.LayoutParams p = new LinearLayout.LayoutParams(0, WRAP_CONTENT, weight);
        if (row.getChildCount() > 0) p.leftMargin = a.dp(6);
        row.addView(child, p);
    }

    private TextView small(String title, Runnable action) {
        TextView b = a.button(title, false, action);
        b.setPadding(a.dp(2), a.dp(6), a.dp(2), a.dp(6));
        b.setMinHeight(a.dp(42));
        b.setTextSize(14);
        b.setGravity(Gravity.CENTER);
        return b;
    }

    private GradientDrawable rounded(int color) {
        GradientDrawable shape = new GradientDrawable();
        shape.setColor(color);
        shape.setCornerRadius(a.dp(12));
        return shape;
    }

    private final class DateField {
        final TextView title, preview, open;
        final EditText input;
        final LocalDate max;

        DateField(LinearLayout box, String name, LocalDate initial, LocalDate max, boolean arrows) {
            this.max = max;
            title = a.text(name, 14, a.ink, true);
            box.addView(title);
            a.gap(box, 6);
            LinearLayout line = a.row();
            input = a.field("年-月-日", initial == null ? "" : initial.toString());
            input.setContentDescription(name);
            input.setSingleLine();
            input.setTextSize(15);
            input.setPadding(a.dp(8), a.dp(10), a.dp(4), a.dp(10));
            input.setInputType(InputType.TYPE_CLASS_DATETIME | InputType.TYPE_DATETIME_VARIATION_DATE);
            input.setSelectAllOnFocus(true);
            part(line, input, 1);
            open = small("选日", () -> {
                hideKeys(input);
                LocalDate selected = value();
                a.pickDate(selected == null ? LocalDate.now() : selected, max, d -> input.setText(d.toString()));
            });
            open.setContentDescription("选择" + name);
            line.addView(open, a.dp(50), WRAP_CONTENT);
            if (arrows) {
                for (int step : new int[]{-1, 1}) {
                    TextView arrow = small(step < 0 ? "‹" : "›", () -> {
                        LocalDate d = value();
                        if (d == null) return;
                        LocalDate next = d.plusDays(step);
                        if (!next.isBefore(Dates.MIN) && !next.isAfter(max)) input.setText(next.toString());
                    });
                    arrow.setTextSize(21);
                    arrow.setContentDescription(step < 0 ? "前一天" : "后一天");
                    line.addView(arrow, a.dp(40), WRAP_CONTENT);
                }
            }
            box.addView(line);
            a.gap(box, 4);
            preview = a.text("", 12, a.muted, false);
            box.addView(preview);
            watch(input, this::refresh);
            refresh();
        }

        LocalDate value() { return parse(input.getText().toString(), max); }

        void refresh() {
            LocalDate date = value();
            boolean empty = input.length() == 0;
            preview.setTextColor(date == null && !empty ? danger : a.muted);
            preview.setText(date != null ? info(date) : empty ? "可输入 8 位年月日" : "日期无效或超出范围");
        }
    }

    void calculator() { new Calculator().show(); }

    private final class Calculator {
        final TextView shift = small("日期推算", () -> mode(false));
        final TextView interval = small("日期间隔", () -> mode(true));
        final TextView add = small("＋ 加", () -> { subtract = false; refresh(); });
        final TextView minus = small("− 减", () -> { subtract = true; refresh(); });
        final TextView caption = a.text("", 14, a.accent, true);
        final TextView result = a.text("", 24, a.ink, true);
        final TextView summary = a.text("", 13, a.muted, false);
        final int[] presets = {7, 30, 100, 365};
        final TextView[] shortcuts = new TextView[presets.length];
        final EditText count = numeric("推算天数", 30);
        final CheckBox inclusive = check("把基准日算作第 1 天");
        final CheckBox both = check("包含首尾两天");
        LinearLayout offsetBox, endBox;
        DateField start, end;
        TextView create;
        boolean measuring, subtract;
        LocalDate selected;

        CheckBox check(String title) {
            CheckBox box = new CheckBox(a);
            box.setText(title);
            box.setTextSize(14);
            box.setTextColor(a.ink);
            box.setMinHeight(a.dp(46));
            box.setButtonTintList(ColorStateList.valueOf(a.accent));
            box.setOnCheckedChangeListener((button, checked) -> refresh());
            return box;
        }

        void show() {
            LinearLayout body = a.subpage("日期计算器", "重置", this::reset);
            LinearLayout modes = a.row();
            part(modes, shift, 1);
            part(modes, interval, 1);
            body.addView(modes);
            a.gap(body, 12);
            LinearLayout first = a.panel();
            LocalDate today = LocalDate.now();
            start = new DateField(first, "基准日", today, Dates.MAX, true);
            body.addView(first);
            a.gap(body, 12);
            offsetBox = a.panel();
            offsetBox.addView(a.text("推算天数", 14, a.ink, true));
            a.gap(offsetBox, 8);
            LinearLayout amount = a.row();
            part(amount, add, 1);
            part(amount, minus, 1);
            part(amount, count, 1.5f);
            amount.addView(a.text("  天", 14, a.muted, false), WRAP_CONTENT, WRAP_CONTENT);
            offsetBox.addView(amount);
            a.gap(offsetBox, 8);
            LinearLayout quick = a.row();
            for (int i = 0; i < presets.length; i++) {
                String n = Integer.toString(presets[i]);
                shortcuts[i] = small(n + " 天", () -> { count.setText(n); hideKeys(count); });
                part(quick, shortcuts[i], 1);
            }
            offsetBox.addView(quick);
            a.gap(offsetBox, 4);
            offsetBox.addView(inclusive);
            body.addView(offsetBox);
            endBox = a.panel();
            end = new DateField(endBox, "结束日", today.plusDays(30), Dates.MAX, true);
            endBox.addView(both);
            body.addView(endBox);
            a.gap(body, 12);
            LinearLayout card = a.panel();
            card.addView(caption);
            a.gap(card, 5);
            card.addView(result);
            a.gap(card, 5);
            card.addView(summary);
            a.gap(card, 14);
            create = a.button("用此日期新建", true, () -> {
                hideKeys(count);
                if (selected != null) a.createDate(selected);
            });
            card.addView(create);
            body.addView(card);
            watch(start.input, this::refresh);
            watch(end.input, this::refresh);
            watch(count, this::refresh);
            mode(false);
        }

        void mode(boolean measure) {
            measuring = measure;
            hideKeys(count);
            start.title.setText(measure ? "起始日" : "基准日");
            start.input.setContentDescription(start.title.getText());
            start.open.setContentDescription("选择" + start.title.getText());
            offsetBox.setVisibility(measure ? View.GONE : View.VISIBLE);
            endBox.setVisibility(measure ? View.VISIBLE : View.GONE);
            create.setText(measure ? "用结束日新建" : "用此日期新建");
            mark(shift, !measure);
            mark(interval, measure);
            refresh();
        }

        void mark(TextView b, boolean active) {
            b.setSelected(active);
            b.setBackground(rounded(active ? a.accent : a.soft));
            b.setTextColor(active ? (a.dark ? 0xff10312d : 0xffffffff) : a.ink);
        }

        void reset() {
            LocalDate today = LocalDate.now();
            start.input.setText(today.toString());
            end.input.setText(today.plusDays(30).toString());
            subtract = false;
            inclusive.setChecked(false);
            both.setChecked(false);
            count.setText("30");
            mode(measuring);
        }

        void invalid(String message) {
            selected = null;
            create.setEnabled(false);
            create.setAlpha(.45f);
            caption.setTextColor(danger);
            caption.setText("请检查输入");
            result.setTextSize(17);
            result.setText(message);
            summary.setText("支持 " + Dates.MIN + " 至 " + Dates.MAX);
        }

        void refresh() {
            int n = number(count);
            mark(add, !subtract);
            mark(minus, subtract);
            for (int i = 0; i < presets.length; i++) mark(shortcuts[i], n == presets[i]);
            LocalDate from = start.value(), to = end.value();
            if (from == null || (measuring && to == null)) {
                invalid("日期格式有误或超出范围");
                return;
            }
            if (measuring) {
                selected = to;
                long days = Math.abs(ChronoUnit.DAYS.between(from, to)) + (both.isChecked() ? 1 : 0);
                caption.setText(both.isChecked() ? "包含首尾两天" : "相隔天数");
                result.setText(days + " 天");
                String order = to.equals(from) ? "起止为同一天" : to.isBefore(from) ? "结束日早于起始日" : "结束日晚于起始日";
                String weeks = days / 7 + " 周" + (days % 7 == 0 ? "" : " " + days % 7 + " 天");
                summary.setText(days >= 7 ? weeks + "  ·  " + order : order);
            } else {
                if (n < 0 || (inclusive.isChecked() && n == 0)) {
                    invalid(inclusive.isChecked() ? "计入基准日时，天数至少为 1" : "请输入 0 或正整数天数");
                    return;
                }
                int step = n - (inclusive.isChecked() ? 1 : 0);
                LocalDate date = from.plusDays(subtract ? -step : step);
                if (date.isBefore(Dates.MIN) || date.isAfter(Dates.MAX)) {
                    invalid("推算结果超出日期范围");
                    return;
                }
                selected = date;
                caption.setText(step == 0 ? "与基准日相同" : "基准日 " + step + (subtract ? " 天前" : " 天后"));
                result.setText(LONG.format(date));
                summary.setText(info(date));
            }
            create.setEnabled(true);
            create.setAlpha(1);
            caption.setTextColor(a.accent);
            result.setTextSize(24);
        }
    }

    private void meter(LinearLayout card, double percent, int color) {
        LinearLayout track = a.row();
        track.setGravity(Gravity.START | Gravity.CENTER_VERTICAL);
        track.setBackground(rounded(a.line));
        track.setWeightSum(100);
        View fill = new View(a);
        fill.setBackground(rounded(color));
        track.addView(fill, new LinearLayout.LayoutParams(0, MATCH_PARENT, (float) percent));
        a.gap(card, 9);
        card.addView(track, MATCH_PARENT, a.dp(7));
        a.gap(card, 9);
    }

    private LinearLayout summaryPanel, lifePanel;
    private EditText birthInput, yearsInput;

    void progress() {
        LinearLayout body = a.subpage("时光进度", null, null);
        summaryPanel = a.col();
        lifePanel = a.panel();
        body.addView(summaryPanel);
        body.addView(lifePanel);
        refreshProgress();
    }

    void refreshProgress() {
        LocalDate today = LocalDate.now();
        LinearLayout body = summaryPanel;
        body.removeAllViews();
        int passed = today.getDayOfYear() - 1, total = today.lengthOfYear();
        double year = TimeProgress.actual(passed, total);
        LinearLayout hero = a.panel();
        GradientDrawable sky = new GradientDrawable(GradientDrawable.Orientation.LEFT_RIGHT,
                a.dark ? new int[]{0xff193b38, 0xff243750} : new int[]{0xffddf3eb, 0xffe4f1f8});
        sky.setCornerRadius(a.dp(20));
        hero.setBackground(sky);
        hero.setPadding(a.dp(16), a.dp(16), a.dp(16), a.dp(16));
        LinearLayout line = a.row();
        LinearLayout value = new LinearLayout(a);
        value.setOrientation(LinearLayout.VERTICAL);
        value.addView(a.text(today.getYear() + " 年  ·  共 " + total + " 天", 14, a.ink, true));
        value.addView(a.text(TimeProgress.format(year), 37, a.accent, true));
        part(line, value, 1.5f);
        line.addView(new Hills(), new LinearLayout.LayoutParams(0, a.dp(80), 1));
        hero.addView(line);
        meter(hero, year, a.accent);
        hero.addView(a.text("已过 " + passed + " 天  ·  剩余 " + (total - passed) + " 天（含今天）", 13, a.ink, false));
        body.addView(hero);
        a.gap(body, 14);
        LinearLayout map = a.panel();
        map.addView(a.text("这一年的每一天", 17, a.ink, true));
        a.gap(map, 8);
        LinearLayout legend = a.row();
        for (int i = 0; i < 3; i++) {
            View dot = new View(a);
            dot.setBackground(rounded(new int[]{a.accent, gold, a.line}[i]));
            legend.addView(dot, a.dp(10), a.dp(10));
            legend.addView(a.text(new String[]{"  已过     ", "  今天     ", "  未来"}[i], 12, a.muted, false),
                    WRAP_CONTENT, WRAP_CONTENT);
        }
        map.addView(legend);
        TextView detail = a.text(today + "  ·  " + info(today), 12, a.muted, false);
        map.addView(new YearMap(today, detail), MATCH_PARENT, WRAP_CONTENT);
        map.addView(detail);
        a.gap(map, 16);
        int elapsed = today.getDayOfMonth() - 1, length = today.lengthOfMonth();
        double month = TimeProgress.actual(elapsed, length);
        map.addView(a.text("本月进度   " + TimeProgress.format(month) + "    ·    已过 " + elapsed + " / " + length + " 天",
                13, a.accent, true));
        meter(map, month, a.accent);
        body.addView(map);
        a.gap(body, 14);
        String birth = birthInput == null ? null : birthInput.getText().toString();
        String years = yearsInput == null ? null : yearsInput.getText().toString();
        lifeCard(lifePanel, today, birth != null);
        if (birth != null && birthInput != null) {
            birthInput.setText(birth);
            yearsInput.setText(years);
        }
    }

    private final class Hills extends View {
        final Paint paint = new Paint(Paint.ANTI_ALIAS_FLAG);
        final Path path = new Path();

        Hills() { super(a); }

        @Override protected void onDraw(Canvas c) {
            float w = getWidth(), h = getHeight(), r = Math.min(w, h) * .18f;
            paint.setColor(a.dark ? 0x225beddd : 0xaafff2c9);
            c.drawCircle(.66f*w, .32f*h, r*1.35f, paint);
            paint.setColor(a.dark ? 0xffe3f3e5 : 0xfff6be72);
            c.drawCircle(.66f*w, .32f*h, r, paint);
            if (a.dark) {
                paint.setColor(0xff2c525f);
                c.drawCircle(.66f*w-r*.4f, .32f*h-r*.25f, r*.85f, paint);
            }
            path.reset();
            path.moveTo(0, h);
            path.lineTo(.36f*w, .36f*h);
            path.lineTo(.64f*w, .72f*h);
            path.lineTo(.89f*w, .38f*h);
            path.lineTo(w, .52f*h);
            path.lineTo(w, h);
            paint.setColor(a.dark ? 0xff315363 : 0xffa2d7ce);
            c.drawPath(path, paint);
            path.reset();
            path.moveTo(0, h);
            path.quadTo(.24f*w, .48f*h, w, .88f*h);
            path.lineTo(w, h);
            paint.setColor(a.dark ? 0xff367273 : 0xff65b4ad);
            c.drawPath(path, paint);
            path.reset();
            path.moveTo(.28f*w, h);
            path.quadTo(.62f*w, .69f*h, w, .62f*h);
            path.lineTo(w, h);
            paint.setColor(a.dark ? 0xff285057 : 0xff247770);
            c.drawPath(path, paint);
        }
    }

    // One canvas for the year. Month grids start on Monday, with no empty days counted.
    private final class YearMap extends View {
        final Paint paint = new Paint(Paint.ANTI_ALIAS_FLAG);
        final LocalDate today;
        final TextView detail;
        final LocalDate[] months = new LocalDate[12];
        int columns;
        float width, height, cell, labelHeight, left;
        LocalDate touched;

        YearMap(LocalDate today, TextView detail) {
            super(a);
            this.today = today;
            this.detail = detail;
            for (int i = 0; i < 12; i++) months[i] = LocalDate.of(today.getYear(), i + 1, 1);
            setContentDescription("全年日历，今天是第 " + today.getDayOfYear() + " 天");
            setClickable(true);
        }

        @Override protected void onMeasure(int w, int h) {
            int available = MeasureSpec.getSize(w);
            columns = available >= a.dp(525) ? 6 : 4;
            width = available / (float) columns;
            cell = Math.min(a.dp(12), width / 8f);
            labelHeight = a.dp(25);
            left = (width - cell * 7) / 2;
            height = labelHeight + cell * 6;
            setMeasuredDimension(available, (int) Math.ceil(12 / columns * height) + a.dp(8));
        }

        @Override protected void onDraw(Canvas c) {
            paint.setTextSize(a.dp(11));
            paint.setTextAlign(Paint.Align.CENTER);
            for (int i = 0; i < months.length; i++) {
                LocalDate first = months[i];
                float x = (i % columns) * width, y = (i / columns) * height;
                paint.setColor(today.getMonth() == first.getMonth() ? a.accent : a.muted);
                paint.setFakeBoldText(today.getMonth() == first.getMonth());
                c.drawText((i + 1) + "月", x + width / 2, y + labelHeight * .72f, paint);
                int offset = first.getDayOfWeek().getValue() - 1;
                for (int d = 0; d < first.lengthOfMonth(); d++) {
                    int delta = first.getDayOfYear() + d - today.getDayOfYear();
                    float x0 = x + left + (d + offset) % 7 * cell;
                    float y0 = y + labelHeight + (d + offset) / 7 * cell;
                    paint.setColor(delta == 0 ? gold : delta < 0 ? a.accent : a.line);
                    c.drawRoundRect(x0, y0, x0 + cell * .8f, y0 + cell * .8f, cell * .2f, cell * .2f, paint);
                }
            }
        }

        @Override public boolean onTouchEvent(MotionEvent event) {
            if (event.getActionMasked() == MotionEvent.ACTION_UP && width > 0) {
                touched = null;
                float x = event.getX(), y = event.getY();
                int index = (int) (x / width) + (int) (y / height) * columns;
                float col = (x % width - left) / cell, row = (y % height - labelHeight) / cell;
                if (index >= 0 && index < months.length && row >= 0 && row < 6 && col >= 0 && col < 7) {
                    LocalDate month = months[index];
                    int day = (int) row * 7 + (int) col + 2 - month.getDayOfWeek().getValue();
                    if (day > 0 && day <= month.lengthOfMonth()) touched = month.withDayOfMonth(day);
                }
            }
            return super.onTouchEvent(event);
        }

        @Override public boolean performClick() {
            super.performClick();
            LocalDate d = touched == null ? today : touched;
            long days = ChronoUnit.DAYS.between(today, d);
            String relative = days == 0 ? "今天" : Math.abs(days) + (days < 0 ? " 天前" : " 天后");
            detail.setText(d + "  ·  " + relative + "  ·  农历" + Dates.lunar(d));
            return true;
        }
    }

    private void lifeMeter(LinearLayout box, String label, double percent, int color) {
        LinearLayout row = a.row();
        row.addView(a.text(label, 14, a.ink, true), a.fill());
        row.addView(a.text(TimeProgress.format(percent), 22, color, true), WRAP_CONTENT, WRAP_CONTENT);
        box.addView(row);
        meter(box, percent, color);
    }

    private void lifeCard(LinearLayout box, LocalDate today, boolean edit) {
        birthInput = yearsInput = null;
        box.removeAllViews();
        SharedPreferences life = a.getSharedPreferences("life", 0);
        Object raw = life.getAll().get("birth");
        Object ageValue = life.getAll().get("years");
        LocalDate birth = raw instanceof String ? parse((String) raw, today) : null;
        int years = ageValue instanceof Integer ? (Integer) ageValue : 80;
        boolean saved = birth != null && years >= 1 && years <= 150;
        box.addView(a.text("人生进度", 17, a.ink, true));
        a.gap(box, 8);
        Runnable clear = () -> a.confirm("清空人生进度", "清除本机保存的出生日期和目标年龄？", () -> {
            if (!life.edit().clear().commit()) {
                a.toast("未能清空人生进度");
                return;
            }
            lifeCard(box, today, false);
        });
        if ((!saved && raw != null) || (ageValue != null && !(ageValue instanceof Integer))) {
            box.addView(a.text("无法读取人生进度，原有数据已保留。", 13, danger, false));
            box.addView(a.button("清空", false, clear));
            return;
        }
        if (saved && !edit) {
            LocalDate target = birth.plusYears(years);
            long passed = ChronoUnit.DAYS.between(birth, today);
            long total = ChronoUnit.DAYS.between(birth, target);
            double actual = TimeProgress.actual(passed, total);
            String left = passed >= total ? "已到达目标日期" : "还有 " + (total - passed) + " 天";
            box.addView(a.text("目标 " + years + " 岁   ·   " + left, 14, a.ink, false));
            a.gap(box, 4);
            box.addView(a.text(birth + "   至   " + target, 13, a.muted, false));
            a.gap(box, 12);
            lifeMeter(box, "实际进度", actual, a.accent);
            lifeMeter(box, "体感进度", TimeProgress.perceived(actual), a.dark ? gold : 0xffa65c16);
            box.addView(a.text("体感进度按实际进度的平方根估算，年龄越大，每年所占的比重越小。", 12, a.muted, false));
            a.gap(box, 14);
            LinearLayout actions = a.row();
            part(actions, a.button("清空", false, clear), 1);
            part(actions, a.button("修改", false, () -> lifeCard(box, today, true)), 1);
            box.addView(actions);
        } else {
            DateField birthday = new DateField(box, "出生日期", birth, today, false);
            a.gap(box, 12);
            box.addView(a.text("目标年龄（1 至 150 岁）", 14, a.ink, true));
            a.gap(box, 6);
            EditText age = numeric("目标年龄", years);
            birthInput = birthday.input;
            yearsInput = age;
            box.addView(age);
            a.gap(box, 12);
            LinearLayout actions = a.row();
            if (saved) part(actions, a.button("取消", false, () -> {
                hideKeys(age);
                lifeCard(box, today, false);
            }), 1);
            part(actions, a.button(saved ? "保存" : "保存并查看", true, () -> {
                LocalDate date = birthday.value();
                int span = number(age);
                if (date == null) {
                    birthday.input.setError("请填写有效出生日期，不能晚于今天");
                    birthday.input.requestFocus();
                    return;
                }
                if (span < 1 || span > 150) {
                    age.setError("目标年龄应为 1 至 150 之间的整数");
                    age.requestFocus();
                    return;
                }
                hideKeys(age);
                if (!life.edit().putString("birth", date.toString()).putInt("years", span).commit()) {
                    a.toast("无法保存人生进度，请检查可用空间");
                    return;
                }
                lifeCard(box, today, false);
            }), 1);
            box.addView(actions);
        }
        a.gap(box, 10);
        box.addView(a.text("仅保存在本机，按你设定的时间跨度计算。", 12, a.muted, false));
    }
}
