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
        private static readonly Dictionary<string, string> _gameNames =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private static string _gamesDirectory;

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
                            if (string.Equals(tag, "CH", StringComparison.OrdinalIgnoreCase) ||
                                string.Equals(tag, "CT", StringComparison.OrdinalIgnoreCase))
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

        // The franchise files use English display titles for all non-Simplified
        // Chinese packs. Load once so a language change does not repeat disk IO.
        internal static void InjectGameFranchises(string langDir, string langCode, Dictionary<string, string> exact)
        {
            if (langCode == "zh-CN" || string.IsNullOrEmpty(langDir)) return;
            if (!string.Equals(langDir, _gamesDirectory, StringComparison.Ordinal))
            {
                _gamesDirectory = langDir;
                _gameNames.Clear();
                LoadGameFranchises(Path.Combine(langDir, "games.tsv"));
                LoadGameFranchises(Path.Combine(langDir, "games_all.tsv"));
            }

            foreach (var game in _gameNames)
            {
                if (!exact.ContainsKey(game.Key)) exact.Add(game.Key, game.Value);
            }
        }

        private static void LoadGameFranchises(string file)
        {
            if (!File.Exists(file)) return;
            try
            {
                foreach (string line in File.ReadLines(file, Encoding.UTF8))
                {
                    if (line.Length == 0 || line[0] == '#') continue;
                    string[] columns = line.Split('\t');
                    if (columns.Length < 3) continue;
                    string chinese = columns[0].Trim();
                    string traditional = columns[1].Trim();
                    string english = columns[2].Trim();
                    if (english.Length == 0 || LocalizationEngine.HasCjkOrFullwidth(english)) continue;
                    AddGameAlias(chinese, english);
                    AddGameAlias(traditional, english);
                }
            }
            catch (Exception ex)
            {
                if (LocalizationPlugin.Log != null)
                    LocalizationPlugin.Log.LogWarning("Failed to read franchise names: " + ex.Message);
            }
        }

        private static void AddGameAlias(string alias, string english)
        {
            if (alias.Length > 0 && LocalizationEngine.HasCjkOrFullwidth(alias) && !_gameNames.ContainsKey(alias))
                _gameNames.Add(alias, english);
        }
    }
}
