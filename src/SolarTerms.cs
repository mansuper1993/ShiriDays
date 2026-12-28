using System;

namespace Shiri
{
    internal static class SolarTerms
    {
        private static readonly string[] Names = {
            "小寒", "大寒", "立春", "雨水", "惊蛰", "春分", "清明", "谷雨", "立夏", "小满", "芒种", "夏至",
            "小暑", "大暑", "立秋", "处暑", "白露", "秋分", "寒露", "霜降", "立冬", "小雪", "大雪", "冬至"
        };

        // Apparent solar longitude, fixed UTC+08:00. Generated with Donald Cross's
        // Astronomy Engine (npm astronomy-engine@2.1.19, https://github.com/cosinekitty/astronomy).
        // Reproduce for year y = 1901..2099 and term i = 0..23:
        //   const start = new Date(Date.UTC(y, i >> 1, 1))
        //   const t = SearchSunLongitude((285 + 15*i) % 360, start, 27).date
        //   const day = new Date(+t + 8*3600000).getUTCDate()
        // The minimum day for each term leaves a 0..3 offset. Pack four offsets
        // per byte, earliest term in the low bits, then Base64-encode in year order.
        // All dates agree with 6tail/lunar-javascript@1.8.2. Unlike historical HKO
        // tables, our midnight crossings give 1917-12-08 大雪 and 1979-01-20 大寒.
        private static readonly byte[] Earliest = {
            4, 19, 3, 18, 4, 19, 4, 19, 4, 20, 4, 20,
            6, 22, 6, 22, 6, 22, 7, 22, 6, 21, 6, 21
        };
        private static readonly byte[] Offsets = Convert.FromBase64String(
            "Wpqqpqpqaqq6qqqqqq+7uquqq1qmZaZaWpqqpqpqaqqqqqqqqq+7uquqq1qmZaZaWpqqpqpqaqqqqqqq" +  // 1901-1910
            "qq+7uquqq1qmZaZWVpqqpqZqWpqqqqqqqq66qquqqlqmZZZWVpqmpqZqWpqqqqpqqq66qquqqlqmZZZW" +  // 1911-1920
            "VlqmpqZaWpqqqqpqaqq6qquqqlqmZZZWVlqmpqZaWpqqpqpqaqq6qquqqlqmZVZVVlqmZaZaWpqqpqpq" +  // 1921-1930
            "aqq6qqqqqlpmZVZVVlqmZaZaWpqqpqpqaqqqqqqqqlpmZVZVVlqmZaZaWpqqpqpqaqqqqqqqqlpmZVZV" +  // 1931-1940
            "VlqmZaZaWpqqpqpqaqqqqqqqqlplZVZVVlqmZZZWVpqqpqZqWpqqqqqqqlllVVZVVVqmZZZWVlqmpqZq" +  // 1941-1950
            "WpqqqqqqqlllVVZVVVqmZZZWVlqmpqZaWpqqpqpqqlVlVVZVVVqmZZZWVlqmZaZaWpqqpqpqalVlVVVV" +  // 1951-1960
            "VVpmZVZVVlqmZaZaWpqqpqpqalVlVVVVVVpmZVZVVlqmZaZaWpqqpqpqalVVVVVVVVpmZVZVVlqmZaZa" +  // 1961-1970
            "WpqqpqpqalVVVVVVVVplZVZVVlqmZaZaWpqqpqZqakVVVVVVVVplVVZVVlqmZZZaVpqmpqZqakVVVVVV" +  // 1971-1980
            "VVplVVZVVlqmZZZWVlqmpqZqWkVVUVVVVVllVVZVVVqmZZZWVlqmpaZaWkVVUVUVVVVlVVVVVVpmZZZW" +  // 1981-1990
            "VlqmZaZaWkVVUVUVFVVlVVVVVVpmZVZVVlqmZaZaWkVVUVUVFVVVVVVVVVpmZVZVVlqmZaZaWkVVUVUV" +  // 1991-2000
            "FVVVVVVVVVpmZVZVVlqmZaZaWkVVUVUVFVVVVVVVVVplVVZVVlqmZaZaWkVVUVEVFUVVVVVVVVplVVZV" +  // 2001-2010
            "VlqmZZZaWkVRUVEVFUVVUVVVVVplVVZVVlqmZZZWVgVRUVEVBUVVUVVVVVllVVZVVVpmZZZWVgVREFEV" +  // 2011-2020
            "BUVVUVUVVVVlVVVVVVpmZZZWVgVREFEFBUVVUVUVFVVVVVVVVVpmZVZVVgVREFEFBUVVUVUVFVVVVVVV" +  // 2021-2030
            "VVpmZVZVVgVREFEFBUVVUVUVFVVVVVVVVVplVVZVVgVREFEFBUVVUVUVFVVVVVVVVVplVVZVVgVREFEF" +  // 2031-2040
            "BUVRUVEVFUVVVVVVVVplVVZVVgVREEEFBQVRUVEVFUVVUVVVVVplVVZVVgUREEEBAQVREFEVBUVVUVVV" +  // 2041-2050
            "VVVlVVVVVQUREEEBAQVREFEVBUVVUVVVVVVVVVVVVQUREEEBAQVREFEFBUVVUVUVVVVVVVVVVQUREAEA" +  // 2051-2060
            "AQVREFEFBUVVUVUVFVVVVVVVVQUREAEAAQVREFEFBUVVUVUVFVVVVVVVVQUQAAEAAQVREFEFBUVRUVEV" +  // 2061-2070
            "FVVVVVVVVQUQAAEAAQVREEEFBUVRUVEVFUVVUVVVVQUQAAEAAQVREEEFBQVRUFEVFUVVUVVVVQUQAAEA" +  // 2071-2080
            "AQUREEEBBQVREFEVBUVVUVVVVQAQAAAAAAUREEEBAQVREFEVBUVVUVVVVQAAAAAAAAUREEEBAQVREFEF" +  // 2081-2090
            "BUVVUVUVVQAAAAAAAAUREAEAAQVREFEFBUVVUVUVFQAAAAAAAAURAAEAAQVREFEFBUVVUVUV");  // 2091-2099

        internal static string Label(DateTime date)
        {
            if (date.Year < 1901 || date.Year > 2099) return "";
            int term = (date.Month - 1) * 2 + (date.Day > 15 ? 1 : 0);
            int packed = Offsets[(date.Year - 1901) * 6 + term / 4];
            int day = Earliest[term] + ((packed >> (term % 4 * 2)) & 3);
            return date.Day == day ? Names[term] : "";
        }
    }
}
