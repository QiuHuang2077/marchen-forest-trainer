using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;

namespace MarchenTrainer
{
    /// <summary>
    /// 内置语言资源：支持简中、繁中、英文、日文、韩文；简中作为兜底。
    /// </summary>
    internal static class L
    {
        static readonly Dictionary<string, Dictionary<string, string>> tables = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        static readonly string[] order = new string[] { "zh-CN", "zh-TW", "en-US", "ja-JP", "ko-KR" };
        static string current = "zh-CN";

        static L()
        {
            foreach (string code in order)
                tables[code] = new Dictionary<string, string>(StringComparer.Ordinal);
            LoadResource("lang_zh-CN.txt", "zh-CN");
            LoadResource("lang_zh-TW.txt", "zh-TW");
            LoadResource("lang_en-US.txt", "en-US");
            LoadResource("lang_ja-JP.txt", "ja-JP");
            LoadResource("lang_ko-KR.txt", "ko-KR");
        }

        public static string Current { get { return current; } }
        public static bool IsEnglish { get { return current == "en-US"; } }
        public static string[] Languages { get { return (string[])order.Clone(); } }

        static void LoadResource(string name, string code)
        {
            try
            {
                Dictionary<string, string> target = tables[code];
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream s = asm.GetManifestResourceStream(name))
                {
                    if (s == null) return;
                    using (StreamReader r = new StreamReader(s, Encoding.UTF8))
                    {
                        string line;
                        while ((line = r.ReadLine()) != null)
                        {
                            if (line.Length == 0 || line.TrimStart().StartsWith("#")) continue;
                            int eq = line.IndexOf('=');
                            if (eq <= 0) continue;
                            string key = line.Substring(0, eq).Trim();
                            string value = line.Substring(eq + 1).Replace("\\n", "\n").Replace("\\t", "\t");
                            target[key] = value;
                        }
                    }
                }
            }
            catch { }
        }

        public static bool SetLanguage(string code)
        {
            string c = (code ?? "").Trim();
            if (c.Equals("en", StringComparison.OrdinalIgnoreCase)) c = "en-US";
            else if (c.Equals("zh-Hans", StringComparison.OrdinalIgnoreCase) || c.Equals("zh-CN", StringComparison.OrdinalIgnoreCase)) c = "zh-CN";
            else if (c.Equals("zh-Hant", StringComparison.OrdinalIgnoreCase) || c.Equals("zh-TW", StringComparison.OrdinalIgnoreCase) || c.Equals("zh-HK", StringComparison.OrdinalIgnoreCase)) c = "zh-TW";
            else if (c.StartsWith("ja", StringComparison.OrdinalIgnoreCase)) c = "ja-JP";
            else if (c.StartsWith("ko", StringComparison.OrdinalIgnoreCase)) c = "ko-KR";
            else if (c.StartsWith("en", StringComparison.OrdinalIgnoreCase)) c = "en-US";
            foreach (string lang in order)
            {
                if (string.Equals(lang, c, StringComparison.OrdinalIgnoreCase))
                {
                    current = lang;
                    return true;
                }
            }
            current = "zh-CN";
            return false;
        }

        public static string Toggle()
        {
            for (int i = 0; i < order.Length; i++)
            {
                if (order[i] == current)
                {
                    current = order[(i + 1) % order.Length];
                    return current;
                }
            }
            current = "zh-CN";
            return current;
        }

        public static string Get(string key)
        {
            if (key == null) return "";
            string value;
            if (tables.ContainsKey(current) && tables[current].TryGetValue(key, out value)) return value;
            if (tables["zh-CN"].TryGetValue(key, out value)) return value;
            if (tables["en-US"].TryGetValue(key, out value)) return value;
            return key;
        }

        public static string[] GetAll(string key)
        {
            List<string> list = new List<string>();
            foreach (string code in order)
            {
                string v;
                if (tables[code].TryGetValue(key, out v) && !string.IsNullOrEmpty(v) && !list.Contains(v)) list.Add(v);
            }
            return list.ToArray();
        }

        public static string F(string key, params object[] args)
        {
            string f = Get(key);
            try { return string.Format(CultureInfo.CurrentCulture, f, args); }
            catch { return f; }
        }
    }
}
