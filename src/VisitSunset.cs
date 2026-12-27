using System;
using System.Windows;
using System.Windows.Media;

namespace Shiri
{
    // The shore stretches with the card. The setting sun, birds and figures
    // instead use the card's height, so they keep their proportions in exports.
    internal sealed class VisitSunset : FrameworkElement
    {
        readonly bool night;
        internal VisitSunset(bool dark)
        {
            night = dark;
            IsHitTestVisible = false;
            ClipToBounds = true;
        }

        static Color ColorOf(string hex) { return (Color)ColorConverter.ConvertFromString("#" + hex); }
        static Brush Ink(string hex) { return new SolidColorBrush(ColorOf(hex)); }
        static void Path(DrawingContext c, string fill, string d)
        {
            c.DrawGeometry(Ink(fill), null, Geometry.Parse(d));
        }
        static void Line(DrawingContext c, string color, double size, string d)
        {
            var pen = new Pen(Ink(color), size) {
                StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round
            };
            c.DrawGeometry(null, pen, Geometry.Parse(d));
        }

        protected override void OnRender(DrawingContext dc)
        {
            double h = RenderSize.Height;
            if (h < 1 || RenderSize.Width < 1) return;
            double width = 200 * RenderSize.Width / h;
            double fit = Math.Min(1, width / 630);
            double sun = width * .693;
            double radius = 40 * Math.Max(.80, fit);
            dc.PushTransform(new ScaleTransform(h / 200, h / 200));
            var sky = new LinearGradientBrush { StartPoint = new Point(.5, 0), EndPoint = new Point(.5, 1) };
            sky.GradientStops.Add(new GradientStop(ColorOf(night ? "41324F" : "783F5D"), 0));
            sky.GradientStops.Add(new GradientStop(ColorOf(night ? "A34758" : "ED6860"), .32));
            sky.GradientStops.Add(new GradientStop(ColorOf(night ? "F3835C" : "FFA768"), .60));
            sky.GradientStops.Add(new GradientStop(ColorOf("DD5865"), .64));
            sky.GradientStops.Add(new GradientStop(ColorOf("42203B"), 1));
            dc.DrawRectangle(sky, null, new Rect(0, 0, width, 200));
            var light = new RadialGradientBrush(ColorOf("FFFFDB87"), ColorOf("00FFA158"));
            dc.DrawEllipse(light, null, new Point(sun, 98), radius * 4.2, 122);
            dc.DrawEllipse(Ink("14FFE59B"), null, new Point(sun, 95), radius + 20, radius + 20);
            dc.DrawEllipse(Ink("26FFEBAB"), null, new Point(sun, 95), radius + 8, radius + 8);
            var gold = new LinearGradientBrush(ColorOf("FFFBDC"), ColorOf("FFD172"), 90);
            dc.DrawEllipse(gold, null, new Point(sun, 95), radius, radius);
            dc.PushTransform(new ScaleTransform(width / 800, 1));
            DistantShore(dc);
            dc.Pop();
            Water(dc, sun, radius);
            dc.PushTransform(new ScaleTransform(width / 800, 1));
            NearShore(dc);
            dc.Pop();
            dc.PushTransform(new TranslateTransform(width, 0));
            dc.PushTransform(new ScaleTransform(fit, fit));
            Fringe(dc);
            dc.Pop(); dc.Pop();
            dc.PushTransform(new TranslateTransform(width, 185));
            dc.PushTransform(new ScaleTransform(fit, fit));
            Reeds(dc);
            dc.Pop(); dc.Pop();
            dc.PushTransform(new TranslateTransform(width * .836, 184));
            dc.PushTransform(new ScaleTransform(fit, fit));
            Together(dc);
            dc.Pop(); dc.Pop();

            // Reserve a quiet field on the left, including space for five-digit counts.
            var dusk = new LinearGradientBrush();
            dusk.StartPoint = new Point(0, .5); dusk.EndPoint = new Point(1, .5);
            dusk.GradientStops.Add(new GradientStop(ColorOf(night ? "1E182A" : "322039"), 0));
            dusk.GradientStops.Add(new GradientStop(ColorOf(night ? "2F1D33" : "49233B"), .39));
            dusk.GradientStops.Add(new GradientStop(ColorOf(night ? "DC412035" : "DC5E2537"), .505));
            dusk.GradientStops.Add(new GradientStop(ColorOf("13512235"), .638));
            dusk.GradientStops.Add(new GradientStop(ColorOf("004B1D32"), .69));
            dc.DrawRectangle(dusk, null, new Rect(0, 0, width, 200));
            dc.PushTransform(new TranslateTransform(width * .617, 43));
            dc.PushTransform(new ScaleTransform(fit, fit));
            Line(dc, "55243A", 1.5, "M-13,0 Q-7,-2 -2,4 Q1,-5 9,-6 M-35,16 Q-31,15 -27,19 Q-26,14 -21,12");
            Line(dc, "73404A", 1.1, "M13,12 Q18,12 20,16 Q22,11 27,11");
            dc.Pop(); dc.Pop();
            dc.Pop();
        }

        static void DistantShore(DrawingContext dc)
        {
            // Broken cirrus and wisps of mist. The white sun peeks behind the hills.
            Path(dc, "49FFC492", "M369,17 Q450,18 481,24 L453,24 520,30 Q427,25 369,17 M568,44 L688,27 681,30 755,16 Q722,26 700,28 L703,29 638,39 655,35Z");
            Path(dc, "61FFD3A0", "M601,64 Q643,58 654,58 L649,57 800,34 800,49 764,52 778,49 688,59 714,54Z M531,88 L591,83 587,85 624,83Z");
            Path(dc, "5DFF986B", "M370,69 Q440,65 470,70 L461,71 547,77 367,76Z M403,89 Q483,87 509,92 L501,92 560,96 420,93Z");
            Path(dc, "89FFE3A9", "M550,103 L598,100 618,101 645,100 709,101 596,104Z M479,82 L521,83 488,84Z");
            Path(dc, "D56761", "M313,78 L421,72 437,85 458,91 465,89 491,103 504,104 518,111 533,114 540,119 559,121 578,111 585,113 628,93 636,95 661,85 668,87 707,68 730,79 770,65 800,62 V131 H313Z");
            Path(dc, "B3555B", "M312,85 L425,87 Q462,106 481,106 L498,115 510,116 527,123 543,125 H312Z M569,124 L596,117 610,111 620,111 635,103 644,104 668,94 682,96 718,83 724,84 756,71 800,74 V128Z");
            Path(dc, "9B4654", "M577,125 L620,118 641,111 649,112 681,101 695,102 728,90 742,91 747,88 764,86 775,79 800,75 V130Z");
            dc.DrawRectangle(new LinearGradientBrush(ColorOf("EE8B69"), ColorOf("8A3A55"), 90), null, new Rect(0, 124, 800, 76));
        }

        static void Water(DrawingContext dc, double x, double radius)
        {
            var glow = new RadialGradientBrush(ColorOf("FFFFCB65"), ColorOf("00FF956C"));
            dc.DrawEllipse(glow, null, new Point(x, 124), radius * 3.1, 92);
            // Small alternating dark and light strokes form the sun's reflection.
            var rnd = new Random(782);
            var pale = Ink("DBFFF0A4");
            var soft = Ink("ADFFBB76");
            var shade = Ink("42963750");
            for (int i = 0; i < 94; i++)
            {
                double y = 1 + rnd.NextDouble() * 58;
                double delta = (rnd.NextDouble() - .5) * radius * (i % 3 == 0 ? 5.5 : 1.45);
                double len = 2 + rnd.NextDouble() * radius * .67;
                Brush color = Math.Abs(delta) > radius * .89 ? shade : Math.Abs(delta) < radius * .36 ? pale : soft;
                dc.DrawRoundedRectangle(color, null, new Rect(x + delta - len / 2, 124 + y, len, .55 + y / 54), .75, .75);
            }
        }

        static void NearShore(DrawingContext dc)
        {
            Path(dc, "7F3950", "M330,88 L396,71 418,89 449,100 455,105 473,109 485,117 506,122 529,129 484,130 519,133 384,132Z M605,134 L700,111 718,112 742,103 757,103 779,95 800,91 V135Z");
            Path(dc, "6D314C", "M319,99 Q428,99 444,109 T475,120 L480,124 501,130 507,135 518,136 391,138 490,142 367,144Z");
            Path(dc, "512942", "M800,105 Q766,111 756,122 Q738,124 730,127 L716,127 691,134 642,140 713,142 673,145 800,154Z");
            Path(dc, "4B233D", "M0,123 Q399,93 485,148 L511,153 471,154 522,157 372,165 H0Z");
            Path(dc, "391B31", "M0,155 H422 L461,162 485,166 503,172 Q564,186 594,176 Q633,171 660,175 Q755,177 800,142 V201 H0Z");
            Path(dc, "25182D", "M0,176 H475 L510,186 556,185 568,181 593,181 623,178 Q653,182 684,180 L724,178 Q763,169 800,162 V201 H0Z");
            Path(dc, "8D4050", "M530,186 L589,179 647,177 637,179 673,180 623,181 608,184 599,182Z");
            Path(dc, "C2884652", "M547,190 L581,186 579,188 604,186 574,191Z M593,195 L628,188 609,194Z");
        }

        static void Fringe(DrawingContext dc)
        {
            // A branch arches over the two figures. Each small leaf tapers
            // towards the tip, catching the last light on its underside.
            Path(dc, "58243A", "M4,-2 V16 Q-16,20 -41,16 Q-55,25 -77,23 Q-58,22 -46,15 Q-68,10 -86,8 Q-99,16 -121,17 Q-104,15 -90,7 L-115,0 Q-109,-3 -86,5 Q-71,4 -42,12 Q-34,9 -25,-3 L-31,10 Q-15,10 4,-2Z");
            Path(dc, "63243D", "M-24,13 Q-32,36 -59,44 Q-37,36 -31,14Z M-29,26 Q-34,40 -32,51 Q-36,42 -31,27Z");
            Path(dc, "6F2B40", "M-67,9 Q-86,11 -89,27 Q-79,25 -67,9 M-88,9 Q-96,14 -102,4 Q-95,3 -88,9 M-112,16 Q-121,15 -130,26 Q-116,25 -112,16 M-44,34 Q-55,30 -69,37 Q-53,42 -44,34 M-46,39 Q-61,41 -64,56 Q-47,53 -46,39 M-33,37 Q-41,40 -39,57 Q-33,54 -33,37");
            Path(dc, "512139", "M4,-3 L3,30 Q-13,37 -12,52 Q-21,41 -17,25 Q-26,39 -33,37 Q-31,23 -23,14 Q-46,17 -53,7 Q-39,6 -29,1 Q-49,6 -58,-2Z M-14,24 Q-7,44 0,45 Q4,27 -14,24 M-63,9 Q-62,0 -79,-3 Q-80,2 -63,9 M-57,9 Q-64,11 -70,21 Q-58,21 -57,9");
            Path(dc, "F8AE66", "M-73,64 Q-82,63 -85,69 Q-76,69 -73,64 M-90,80 Q-93,82 -96,80 Q-93,78 -90,80");
        }

        static void Reeds(DrawingContext dc)
        {
            Path(dc, "28162C", "M-59,2 Q-54,-13 -69,-27 Q-54,-18 -53,-9 Q-53,-23 -60,-39 Q-50,-23 -50,-12 Q-45,-28 -36,-33 Q-44,-24 -45,-13 Q-41,-21 -33,-22 Q-40,-15 -42,-8 Q-29,-14 -34,-42 Q-29,-36 -28,-22 Q-24,-31 -18,-34 Q-27,-19 -23,-17 Q-18,-22 -14,-22 Q-12,-43 3,-53 V6Z");
            Line(dc, "401F34", 1.3, "M-51,-14 Q-57,-34 -69,-45 M-49,-10 Q-48,-32 -37,-48 M-17,-15 Q-21,-44 -9,-58");
            Path(dc, "58233A", "M-62,-36 Q-64,-47 -76,-50 Q-71,-39 -62,-36 M-41,-41 Q-42,-54 -32,-56 Q-32,-47 -41,-41 M-13,-51 Q-14,-65 -4,-68 Q-4,-59 -13,-51");
            Path(dc, "E58F57", "M-76,-50 Q-68,-48 -67,-43 Q-73,-46 -76,-50 M-15,-55 Q-14,-65 -4,-68 Q-10,-64 -15,-55");
        }

        static void Together(DrawingContext dc)
        {
            // Relaxed, foreshortened legs viewed from behind the bench.
            Path(dc, "241525", "M-38,-34 L0,-36 36,-30 35,-19 30,-17 33,-5 Q40,-3 38,0 L24,0 19,-20 17,-20 14,-5 Q20,0 15,0 H5 L3,-18 -6,-22 -7,-7 Q-3,-4 -5,-2 L-16,-2 -18,-21 -27,-21 -33,-6 Q-29,-4 -31,-2 L-45,-2 Q-45,-6 -41,-7Z");
            // The taller figure turns towards the elder.
            Path(dc, "30182A", "M-49,-44 Q-47,-52 -42,-57 L-28,-64 -27,-70 Q-31,-74 -31,-80 L-33,-79 Q-31,-90 -27,-91 L-29,-92 Q-23,-92 -20,-96 L-19,-94 Q-13,-95 -8,-91 L-6,-92 -6,-89 Q-2,-87 -3,-82 L-5,-82 -5,-79 -3,-74 -6,-73 -7,-69 Q-7,-67 -12,-68 L-11,-64 5,-55 9,-28 H-46Z");
            Path(dc, "56273A", "M-45,-51 Q-46,-57 -26,-63 L-18,-62 -11,-64 -7,-61 -8,-56 Q-25,-59 -31,-54 L-37,-49Z");
            Line(dc, "F7A464", 1.3, "M-48,-49 Q-45,-57 -28,-63 L-27,-69 M-31,-80 Q-31,-89 -25,-91 L-21,-93");
            // A soft grey bun and shawl on the companion.
            Path(dc, "432038", "M-1,-29 L1,-55 9,-58 10,-64 Q6,-67 5,-74 Q5,-83 15,-84 Q22,-86 26,-80 Q29,-79 29,-74 Q33,-72 30,-68 Q31,-62 24,-62 L23,-58 38,-52 Q42,-46 41,-30Z");
            Path(dc, "975660", "M6,-72 Q3,-76 8,-81 Q10,-85 17,-85 Q25,-85 27,-80 L29,-76 Q34,-74 30,-68 Q31,-72 24,-71 Q18,-76 10,-74 L9,-69Z");
            Line(dc, "FFD18E", 1.2, "M6,-75 Q5,-82 14,-84 Q18,-86 23,-83");
            Path(dc, "6C3549", "M5,-57 Q8,-61 13,-60 Q25,-64 28,-57 L40,-51 36,-44 17,-52Z");
            // A hand on the far shoulder, linked back to the left sleeve.
            Path(dc, "2C172B", "M-15,-61 Q0,-60 7,-56 Q20,-58 31,-56 L30,-49 Q11,-47 6,-46 L4,-38 -20,-41Z");
            Path(dc, "A85650", "M30,-56 Q36,-57 39,-53 L42,-48 Q42,-46 40,-47 L36,-51 38,-48 Q39,-45 36,-46 Q33,-50 29,-50Z");
            Line(dc, "F39C68", 1.3, "M-7,-60 Q3,-59 7,-56 Q23,-58 31,-56");
            Path(dc, "241326", "M-57,-8 H-51 V2 H-57Z M51,-8 H57 V2 H51Z M-60,-49 H-55 L-51,-7 H-57Z M55,-49 H60 L57,-7 H51Z");
            var wood = Ink("261426");
            var edge = Ink("A74F4F");
            for (int i = 0; i < 3; ++i) {
                double y = -46 + 9 * i;
                dc.DrawRoundedRectangle(wood, null, new Rect(-65,y,130,7),1,1);
                dc.DrawRectangle(edge, null, new Rect(-64,y,128,.8));
            }
            Path(dc, "271427", "M-67,-18 H67 V-12 H-67Z M-59,-12 L-53,-10 -52,0 H-59Z M59,-12 L53,-10 52,0 H59Z");
            Line(dc, "D67354", 1.1, "M-66,-18 H65 M-60,-46 L-57,-18 M-59,-11 V0");
        }
    }
}
