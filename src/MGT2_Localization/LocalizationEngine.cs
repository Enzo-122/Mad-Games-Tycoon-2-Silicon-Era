using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Mgt2Localization
{
    internal sealed class LangInfo
    {
        public readonly string Code;
        public readonly string NativeName;
        public readonly string EnglishName;
        public readonly int VanillaLangId;
        public readonly bool KeepCjkPunctuation;

        public LangInfo(string code, string nativeName, string englishName, int vanillaLangId, bool keepCjkPunct)
        {
            Code = code;
            NativeName = nativeName;
            EnglishName = englishName;
            VanillaLangId = vanillaLangId;
            KeepCjkPunctuation = keepCjkPunct;
        }
    }

    internal static class LocalizationEngine
    {
        internal static readonly LangInfo[] SupportedLanguages =
        {
            new LangInfo("zh-CN", "简体中文", "Simplified Chinese", 3, true),
            new LangInfo("zh-TW", "繁體中文", "Traditional Chinese", 10, true),
            new LangInfo("en",    "English", "English", 0, false),
            new LangInfo("fr",    "Français", "French", 4, false),
            new LangInfo("de",    "Deutsch", "German", 1, false),
            new LangInfo("ru",    "Русский", "Russian", 9, false),
            new LangInfo("es",    "Español", "Spanish", 5, false),
            new LangInfo("pt",    "Português", "Portuguese", 7, false),
            new LangInfo("it",    "Italiano", "Italian", 14, false),
            new LangInfo("ja",    "日本語", "Japanese", 16, true),
            new LangInfo("ko",    "한국어", "Korean", 6, false)
        };

        private static readonly Dictionary<string, string> _exact = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<char, List<KeyValuePair<string, string>>> _byFirstChar = new Dictionary<char, List<KeyValuePair<string, string>>>();
        private static readonly Dictionary<string, string> _cache = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<int, string> _originalUiTexts = new Dictionary<int, string>();

        internal static string ConfiguredLang = "auto";
        internal static string ActiveLang = "zh-CN";
        internal static bool SyncBaseGameLanguage = true;
        internal static bool SuppressUiHook;

        private static string _langDir;
        private static LangInfo _activeInfo = SupportedLanguages[0];
        private static int _lastVanillaLang = -1;
        private static settingsScript _cachedSettings;
        private static float _nextSettingsScan;

        internal static event Action OnLanguageChanged;

        internal static void Initialize(string dllPath, string configuredLang, bool syncBase)
        {
            _langDir = Path.Combine(Path.GetDirectoryName(dllPath), @"MGT2_Localization\lang");
            ConfiguredLang = NormalizeCode(configuredLang);
            SyncBaseGameLanguage = syncBase;
            RefreshEffectiveLanguage(true);
        }

        internal static string NormalizeCode(string code)
        {
            if (string.IsNullOrEmpty(code)) return "auto";
            string c = code.Trim();
            if (string.Equals(c, "auto", StringComparison.OrdinalIgnoreCase)) return "auto";
            for (int i = 0; i < SupportedLanguages.Length; i++)
            {
                if (string.Equals(SupportedLanguages[i].Code, c, StringComparison.OrdinalIgnoreCase))
                    return SupportedLanguages[i].Code;
            }
            return "auto";
        }

        internal static string MapVanillaLanguage(int vanillaId)
        {
            switch (vanillaId)
            {
                case 3: return "zh-CN";
                case 10: return "zh-TW";
                case 0: return "en";
                case 4: return "fr";
                case 1: return "de";
                case 9: return "ru";
                case 5:
                case 18: return "es";
                case 7: return "pt";
                case 14: return "it";
                case 16: return "ja";
                case 6: return "ko";
                default: return "en";
            }
        }

        internal static LangInfo GetInfo(string code)
        {
            for (int i = 0; i < SupportedLanguages.Length; i++)
            {
                if (string.Equals(SupportedLanguages[i].Code, code, StringComparison.OrdinalIgnoreCase))
                    return SupportedLanguages[i];
            }
            return SupportedLanguages[0];
        }

        internal static void PollVanillaLanguage()
        {
            if (!string.Equals(ConfiguredLang, "auto", StringComparison.OrdinalIgnoreCase)) return;
            int v = ReadVanillaLanguageId();
            if (v >= 0 && v != _lastVanillaLang)
            {
                _lastVanillaLang = v;
                RefreshEffectiveLanguage(false);
            }
        }

        internal static void SetLanguage(string code, bool applyToBaseGame)
        {
            ConfiguredLang = NormalizeCode(code);
            if (LocalizationPlugin.CfgLanguage != null)
                LocalizationPlugin.CfgLanguage.Value = ConfiguredLang;

            if (applyToBaseGame && !string.Equals(ConfiguredLang, "auto", StringComparison.OrdinalIgnoreCase))
            {
                var info = GetInfo(ConfiguredLang);
                ApplyVanillaLanguageId(info.VanillaLangId);
                _lastVanillaLang = info.VanillaLangId;
            }

            RefreshEffectiveLanguage(true);
        }

        internal static void RefreshEffectiveLanguage(bool forceReload)
        {
            string target;
            if (string.Equals(ConfiguredLang, "auto", StringComparison.OrdinalIgnoreCase))
            {
                int v = ReadVanillaLanguageId();
                _lastVanillaLang = v;
                target = v >= 0 ? MapVanillaLanguage(v) : "zh-CN";
            }
            else
            {
                target = ConfiguredLang;
            }

            if (!forceReload && string.Equals(target, ActiveLang, StringComparison.OrdinalIgnoreCase))
                return;

            ActiveLang = target;
            _activeInfo = GetInfo(ActiveLang);
            LoadDictionary(ActiveLang);
            _cache.Clear();
            CompanyAndGameLocalizer.RefreshActivePublishers(ActiveLang);
            ReapplyActiveUiTexts();

            var handler = OnLanguageChanged;
            if (handler != null)
            {
                try { handler(); } catch { }
            }
        }

        private static settingsScript GetSettingsCached()
        {
            if (_cachedSettings != null) return _cachedSettings;
            if (Time.unscaledTime < _nextSettingsScan) return null;
            _nextSettingsScan = Time.unscaledTime + 1.5f;
            try { _cachedSettings = UnityEngine.Object.FindObjectOfType<settingsScript>(); } catch { }
            return _cachedSettings;
        }

        private static int ReadVanillaLanguageId()
        {
            var s = GetSettingsCached();
            return s != null ? s.language : -1;
        }

        private static void ApplyVanillaLanguageId(int langId)
        {
            try
            {
                var s = GetSettingsCached();
                if (s != null)
                {
                    if (s.language != langId)
                    {
                        s.language = langId;
                        s.SaveSettings();
                    }

                    // Immediately refresh all active vanilla setText components (Menu_Start, Menu_Options, HUD, etc.)
                    bool prevSuppress = SuppressUiHook;
                    SuppressUiHook = true;
                    try
                    {
                        var miSetText = typeof(setText).GetMethod("SetText", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        var allSetTexts = UnityEngine.Object.FindObjectsOfType<setText>();
                        for (int i = 0; i < allSetTexts.Length; i++)
                        {
                            if (allSetTexts[i] != null && allSetTexts[i].isActiveAndEnabled && miSetText != null)
                            {
                                try { miSetText.Invoke(allSetTexts[i], null); } catch { }
                            }
                        }

                        // Keep Menu_Start's built-in language dropdown in sync and refresh Menu_Start exactly like vanilla
                        var ms = UnityEngine.Object.FindObjectOfType<Menu_Start>();
                        if (ms != null && ms.gameObject.activeInHierarchy)
                        {
                            if (ms.uiObjects != null && ms.uiObjects.Length > 3 && ms.uiObjects[3] != null)
                            {
                                var dd = ms.uiObjects[3].GetComponent<Dropdown>();
                                if (dd != null && dd.value != langId && langId >= 0 && langId < dd.options.Count)
                                    dd.SetValueWithoutNotify(langId);
                            }
                            ms.gameObject.SetActive(false);
                            ms.gameObject.SetActive(true);
                        }
                    }
                    finally
                    {
                        SuppressUiHook = prevSuppress;
                    }
                }
            }
            catch { }
        }

        private static void LoadDictionary(string langCode)
        {
            _exact.Clear();
            _byFirstChar.Clear();

            if (string.Equals(langCode, "zh-CN", StringComparison.OrdinalIgnoreCase))
                return;

            if (string.IsNullOrEmpty(_langDir)) return;
            string file = Path.Combine(_langDir, langCode + ".tsv");
            if (!File.Exists(file)) return;

            try
            {
                string[] lines = File.ReadAllLines(file, Encoding.UTF8);
                var pairs = new List<KeyValuePair<string, string>>(lines.Length);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (string.IsNullOrEmpty(line) || line[0] == '#') continue;
                    int tab = line.IndexOf('\t');
                    if (tab <= 0) continue;
                    string src = line.Substring(0, tab).Replace("\\n", "\n");
                    string dst = line.Substring(tab + 1).Replace("\\n", "\n");
                    if (string.IsNullOrEmpty(src)) continue;
                    _exact[src] = dst;
                    pairs.Add(new KeyValuePair<string, string>(src, dst));
                }

                // Merge 4,089 companies from Publisher.txt & 160+ game franchises from games.tsv
                CompanyAndGameLocalizer.InjectCompanyDictionary(langCode, _exact);
                CompanyAndGameLocalizer.InjectGameFranchises(_langDir, langCode, _exact, pairs);

                // Sort descending by source length so longest phrases match first
                pairs.Sort(delegate(KeyValuePair<string, string> a, KeyValuePair<string, string> b)
                {
                    return b.Key.Length.CompareTo(a.Key.Length);
                });

                for (int i = 0; i < pairs.Count; i++)
                {
                    char fc = pairs[i].Key[0];
                    List<KeyValuePair<string, string>> bucket;
                    if (!_byFirstChar.TryGetValue(fc, out bucket))
                    {
                        bucket = new List<KeyValuePair<string, string>>();
                        _byFirstChar[fc] = bucket;
                    }
                    bucket.Add(pairs[i]);
                }
            }
            catch (Exception ex)
            {
                if (LocalizationPlugin.Log != null)
                    LocalizationPlugin.Log.LogWarning("Failed to load lang pack " + langCode + ": " + ex.Message);
            }
        }

        internal static bool HasCjkOrFullwidth(string s)
        {
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if ((c >= '\u4E00' && c <= '\u9FFF') ||
                    (c >= '\u3000' && c <= '\u303F') ||
                    (c >= '\uFF00' && c <= '\uFFEF'))
                    return true;
            }
            return false;
        }

        internal static void RecordOriginalUiText(Text comp, string original)
        {
            if (comp == null || string.IsNullOrEmpty(original)) return;
            if (!HasCjkOrFullwidth(original)) return;
            int id = comp.GetInstanceID();
            if (_originalUiTexts.Count > 12000) _originalUiTexts.Clear();
            _originalUiTexts[id] = original;
        }

        internal static bool HasExactModMatch(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            return _exact.ContainsKey(s) || _exact.ContainsKey(s.Trim());
        }

        private static void ReapplyActiveUiTexts()
        {
            try
            {
                SuppressUiHook = true;
                var all = Resources.FindObjectsOfTypeAll<Text>();
                for (int i = 0; i < all.Length; i++)
                {
                    var t = all[i];
                    if (t == null) continue;
                    int id = t.GetInstanceID();
                    string orig;
                    if (_originalUiTexts.TryGetValue(id, out orig))
                    {
                        t.text = string.Equals(ActiveLang, "zh-CN", StringComparison.OrdinalIgnoreCase)
                            ? orig
                            : Translate(orig);
                    }
                    else if (!string.Equals(ActiveLang, "zh-CN", StringComparison.OrdinalIgnoreCase))
                    {
                        // Also catch cloned mod menu items (e.g. top-bar dropdowns) that were initialized before language switch
                        string cur = t.text;
                        if (!string.IsNullOrEmpty(cur) && HasExactModMatch(cur))
                        {
                            _originalUiTexts[id] = cur;
                            t.text = Translate(cur);
                        }
                    }
                }
            }
            catch { }
            finally
            {
                SuppressUiHook = false;
            }
        }

        internal static string Translate(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;
            if (input.IndexOf("By Enzo", StringComparison.OrdinalIgnoreCase) >= 0)
                input = input.Replace("By Enzo", "· zjjans / Enzo-122 / hhx79").Replace("by Enzo", "· zjjans / Enzo-122 / hhx79");
            if (string.Equals(ActiveLang, "zh-CN", StringComparison.OrdinalIgnoreCase)) return input;
            if (!HasCjkOrFullwidth(input)) return input;

            string cached;
            if (_cache.TryGetValue(input, out cached)) return cached;

            string result;
            if (_exact.TryGetValue(input, out result))
            {
                CachePut(input, result);
                return result;
            }

            string trimmed = input.Trim();
            if (trimmed.Length != input.Length && _exact.TryGetValue(trimmed, out result))
            {
                int lead = input.IndexOf(trimmed, StringComparison.Ordinal);
                string prefix = lead > 0 ? input.Substring(0, lead) : "";
                string suffix = (lead + trimmed.Length < input.Length) ? input.Substring(lead + trimmed.Length) : "";
                string full = prefix + result + suffix;
                CachePut(input, full);
                return full;
            }

            result = TranslateComposed(input);
            CachePut(input, result);
            return result;
        }

        private static void CachePut(string key, string val)
        {
            if (_cache.Count >= 8192) _cache.Clear();
            _cache[key] = val;
        }

        private static string TranslateComposed(string input)
        {
            var sb = new StringBuilder(input.Length + 32);
            int i = 0;
            int len = input.Length;
            bool keepPunct = _activeInfo != null && _activeInfo.KeepCjkPunctuation;

            while (i < len)
            {
                char c = input[i];

                // Preserve Unity rich-text tags verbatim: <color=...>, <b>, </b>, etc.
                if (c == '<')
                {
                    int close = input.IndexOf('>', i + 1);
                    if (close > i && close - i <= 24)
                    {
                        sb.Append(input, i, close - i + 1);
                        i = close + 1;
                        continue;
                    }
                }

                // Longest-match dictionary lookup indexed by first char
                List<KeyValuePair<string, string>> bucket;
                if (_byFirstChar.TryGetValue(c, out bucket))
                {
                    bool matched = false;
                    for (int b = 0; b < bucket.Count; b++)
                    {
                        string k = bucket[b].Key;
                        if (i + k.Length <= len && string.CompareOrdinal(input, i, k, 0, k.Length) == 0)
                        {
                            // Boundary guard for short (<=2 char) terms so we NEVER mangle unknown words (e.g. "新游戏" -> "新Game")
                            if (k.Length <= 2)
                            {
                                bool leftCjk = (i > 0) && IsCjkIdeograph(input[i - 1]);
                                bool rightCjk = (i + k.Length < len) && IsCjkIdeograph(input[i + k.Length]);
                                if (leftCjk || rightCjk)
                                    continue;
                            }

                            string v = bucket[b].Value;
                            // Add natural spacing between adjacent Latin/digit words when needed
                            if (!keepPunct && sb.Length > 0 && v.Length > 0)
                            {
                                char prev = sb[sb.Length - 1];
                                char next = v[0];
                                if (IsLatinOrDigit(prev) && IsLatinOrDigit(next))
                                    sb.Append(' ');
                            }
                            sb.Append(v);
                            i += k.Length;
                            matched = true;
                            break;
                        }
                    }
                    if (matched) continue;
                }

                // Normalize CJK punctuation for non-CJK target languages
                if (!keepPunct)
                {
                    switch (c)
                    {
                        case '（': sb.Append(" ("); i++; continue;
                        case '）': sb.Append(')'); i++; continue;
                        case '《':
                        case '「': sb.Append('"'); i++; continue;
                        case '》':
                        case '」': sb.Append('"'); i++; continue;
                        case '：': sb.Append(": "); i++; continue;
                        case '，':
                        case '、': sb.Append(", "); i++; continue;
                        case '。': sb.Append('.'); i++; continue;
                        case '！': sb.Append('!'); i++; continue;
                        case '？': sb.Append('?'); i++; continue;
                        case '；': sb.Append("; "); i++; continue;
                    }
                }

                sb.Append(c);
                i++;
            }

            return sb.ToString();
        }

        private static bool IsLatinOrDigit(char c)
        {
            return (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9');
        }

        private static bool IsCjkIdeograph(char c)
        {
            return c >= '\u4E00' && c <= '\u9FFF';
        }
    }
}
