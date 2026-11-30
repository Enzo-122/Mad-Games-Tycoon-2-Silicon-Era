using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Mgt2Localization
{
    // Localizes all 4,089 companies directly from Extern/Text/DATA/Publisher.txt
    // and loads the 11-language game franchise dictionary (games.tsv).
    internal static class CompanyAndGameLocalizer
    {
        // publisherID -> (langTag -> localizedName)
        private static readonly Dictionary<int, Dictionary<string, string>> _pubNamesById =
            new Dictionary<int, Dictionary<string, string>>();
        // zh-CN company name -> publisherID (for UI text lookup / Stock Market)
        private static readonly Dictionary<string, int> _pubIdByZhName =
            new Dictionary<string, int>(StringComparer.Ordinal);
        private static bool _pubLoaded;

        internal static void EnsurePublishersLoaded()
        {
            if (_pubLoaded) return;
            _pubLoaded = true;
            try
            {
                string pubPath = Path.Combine(Application.dataPath, @"Extern\Text\DATA\Publisher.txt");
                if (!File.Exists(pubPath)) return;

                string[] lines = File.ReadAllLines(pubPath, Encoding.UTF8);
                int curId = -1;
                Dictionary<string, string> curMap = null;

                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (string.IsNullOrEmpty(line)) continue;

                    if (line.StartsWith("[ID]", StringComparison.Ordinal))
                    {
                        int id;
                        if (int.TryParse(line.Substring(4).Trim(), out id))
                        {
                            curId = id;
                            if (!_pubNamesById.TryGetValue(curId, out curMap))
                            {
                                curMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                                _pubNamesById[curId] = curMap;
                            }
                        }
                        continue;
                    }

                    if (curMap != null && line.StartsWith("[NAME ", StringComparison.Ordinal) && line.Length > 9 && line[8] == ']')
                    {
                        string tag = line.Substring(6, 2); // EN, GE, FR, JA, CH, CT, etc.
                        string name = line.Substring(9).Trim();
                        if (!string.IsNullOrEmpty(name))
                        {
                            curMap[tag] = name;
                            if (string.Equals(tag, "CH", StringComparison.OrdinalIgnoreCase))
                                _pubIdByZhName[name] = curId;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                if (LocalizationPlugin.Log != null)
                    LocalizationPlugin.Log.LogWarning("Publisher.txt load warning: " + ex.Message);
            }
        }

        internal static string GetVanillaTagForLang(string langCode)
        {
            switch (langCode)
            {
                case "zh-CN": return "CH";
                case "zh-TW": return "CT";
                case "ja": return "JA";
                case "de": return "GE";
                case "fr": return "FR";
                case "es": return "ES";
                case "pt": return "PB";
                case "ru": return "RU";
                case "it": return "IT";
                case "ko": return "KO";
                default: return "EN";
            }
        }

        internal static string GetCompanyName(int publisherId, string langCode)
        {
            EnsurePublishersLoaded();
            Dictionary<string, string> map;
            if (!_pubNamesById.TryGetValue(publisherId, out map)) return null;

            string tag = GetVanillaTagForLang(langCode);
            string val;
            if (map.TryGetValue(tag, out val) && !string.IsNullOrEmpty(val)) return val;
            if (map.TryGetValue("EN", out val) && !string.IsNullOrEmpty(val)) return val;
            return null;
        }

        // Inject localized company names (CH -> target) into LocalizationEngine exact dictionary
        internal static void InjectCompanyDictionary(string langCode, Dictionary<string, string> exact)
        {
            if (string.Equals(langCode, "zh-CN", StringComparison.OrdinalIgnoreCase)) return;
            EnsurePublishersLoaded();
            foreach (var kv in _pubIdByZhName)
            {
                string zh = kv.Key;
                if (!LocalizationEngine.HasCjkOrFullwidth(zh)) continue;
                string loc = GetCompanyName(kv.Value, langCode);
                if (!string.IsNullOrEmpty(loc) && !string.Equals(loc, zh, StringComparison.Ordinal))
                {
                    if (!exact.ContainsKey(zh))
                        exact[zh] = loc;
                }
            }
        }

        // RefreshActivePublishers is handled dynamically via Harmony Postfix on publisherScript.GetName()
        internal static void RefreshActivePublishers(string langCode)
        {
            EnsurePublishersLoaded();
        }

        // Load 11-language game franchise dictionary (games.tsv + games_all.tsv: zh-CN \t zh-TW \t en \t fr \t de \t ru \t es \t pt \t it \t ja \t ko)
        internal static void InjectGameFranchises(string langDir, string langCode, Dictionary<string, string> exact, List<KeyValuePair<string, string>> pairs)
        {
            if (string.Equals(langCode, "zh-CN", StringComparison.OrdinalIgnoreCase)) return;
            if (string.IsNullOrEmpty(langDir)) return;

            int col = GetGamesColumnIndex(langCode);
            if (col <= 0) return;

            // Load curated games.tsv first (highest priority), then full games_all.tsv (all 10,854 titles)
            string[] files = { Path.Combine(langDir, "games.tsv"), Path.Combine(langDir, "games_all.tsv") };
            for (int f = 0; f < files.Length; f++)
            {
                string file = files[f];
                if (!File.Exists(file)) continue;
                try
                {
                    string[] lines = File.ReadAllLines(file, Encoding.UTF8);
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string line = lines[i];
                        if (string.IsNullOrEmpty(line) || line[0] == '#') continue;
                        string[] cols = line.Split('\t');
                        if (cols.Length <= col) continue;
                        string src = cols[0].Trim();
                        string dst = cols[col].Trim();
                        if (string.IsNullOrEmpty(src) || string.IsNullOrEmpty(dst)) continue;
                        if (!exact.ContainsKey(src))
                        {
                            exact[src] = dst;
                            // Add franchise prefixes (from curated games.tsv) into longest-match pairs;
                            // exact game titles (from games_all.tsv) are O(1) looked up in _exact!
                            if (f == 0)
                                pairs.Add(new KeyValuePair<string, string>(src, dst));
                        }
                    }
                }
                catch { }
            }
        }

        private static int GetGamesColumnIndex(string langCode)
        {
            switch (langCode)
            {
                case "zh-TW": return 1;
                case "en": return 2;
                case "fr": return 3;
                case "de": return 4;
                case "ru": return 5;
                case "es": return 6;
                case "pt": return 7;
                case "it": return 8;
                case "ja": return 9;
                case "ko": return 10;
                default: return -1;
            }
        }
    }
}
