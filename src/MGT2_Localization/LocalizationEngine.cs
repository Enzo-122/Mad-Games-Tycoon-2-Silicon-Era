using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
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

        private const string PhraseDirective = "@phrase ";
        private static readonly Dictionary<string, string> _formats = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly List<TranslationTemplate> _templates = new List<TranslationTemplate>();
        private static readonly HashSet<string> _embeddedPhrases = new HashSet<string>(StringComparer.Ordinal);
        private static readonly Regex _parameter = new Regex(@"\{([0-9]{1,2})(?::([dnmr]))?\}", RegexOptions.CultureInvariant);

        private sealed class TranslationTemplate
        {
            internal Regex Match;
            internal string Prefix;
            internal string Anchor;
            internal string Target;
            internal int LiteralLength;
            internal HashSet<string> RawArguments;
        }

        private sealed class UiSource
        {
            internal string Original;
            internal string Displayed;
        }

        private static readonly Dictionary<string, string> _exact = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<char, List<KeyValuePair<string, string>>> _byFirstChar = new Dictionary<char, List<KeyValuePair<string, string>>>();
        private static Dictionary<string, string> _cache = new Dictionary<string, string>(StringComparer.Ordinal);
        private static Dictionary<string, string> _olderCache = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly ConditionalWeakTable<Component, UiSource> _originalUiTexts =
            new ConditionalWeakTable<Component, UiSource>();

        internal static string ConfiguredLang = "auto";
        internal static string ActiveLang = "en";
        internal static bool SyncBaseGameLanguage = true;
        internal static bool SuppressUiHook;

        private static string _langDir;
        private static LangInfo _activeInfo = SupportedLanguages[2];
        private static int _lastVanillaLang = -1;
        private static settingsScript _cachedSettings;
        private static float _nextSettingsScan;
        private static bool _waitingForInitialSettings = true;
        private static readonly MethodInfo VanillaSetText = typeof(setText).GetMethod("SetText",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        internal static event Action OnLanguageChanged;

        internal static void Initialize(string dllPath, string configuredLang, bool syncBase)
        {
            string root = Path.GetDirectoryName(dllPath);
            string adjacent = Path.Combine(root, "lang");
            _langDir = Directory.Exists(adjacent) ? adjacent : Path.Combine(root, "MGT2_Localization", "lang");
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

        internal static void ResetForScene()
        {
            _cachedSettings = null;
            _nextSettingsScan = 0f;
            _lastVanillaLang = -1;
            if (!PollVanillaLanguage()) ReapplyActiveUiTexts();
        }

        internal static void OnVanillaSettingsUpdated(settingsScript settings)
        {
            _cachedSettings = settings;
            PollVanillaLanguage();
        }

        internal static bool PollVanillaLanguage()
        {
            if (ConfiguredLang != "auto") return false;
            int id = ReadVanillaLanguageId();
            if (id < 0 || id == _lastVanillaLang) return false;
            _waitingForInitialSettings = false;
            _lastVanillaLang = id;
            string target = MapVanillaLanguage(id);
            if (target == ActiveLang) return false;
            ApplyEffectiveLanguage(target, false);
            NotifyLanguageChanged();
            return true;
        }

        internal static void SetLanguage(string code, bool applyToBaseGame)
        {
            ConfiguredLang = NormalizeCode(code);
            if (LocalizationPlugin.CfgLanguage != null &&
                LocalizationPlugin.CfgLanguage.Value != ConfiguredLang)
                LocalizationPlugin.CfgLanguage.Value = ConfiguredLang;

            RefreshEffectiveLanguage(false);
            if (applyToBaseGame && ConfiguredLang != "auto")
            {
                var info = GetInfo(ConfiguredLang);
                ApplyVanillaLanguageId(info.VanillaLangId);
                _lastVanillaLang = info.VanillaLangId;
            }
            NotifyLanguageChanged();
        }

        private static void RefreshEffectiveLanguage(bool forceReload)
        {
            if (ConfiguredLang != "auto")
            {
                ApplyEffectiveLanguage(ConfiguredLang, forceReload);
                return;
            }

            int id = ReadVanillaLanguageId();
            if (id >= 0)
            {
                _waitingForInitialSettings = false;
                _lastVanillaLang = id;
                ApplyEffectiveLanguage(MapVanillaLanguage(id), forceReload);
            }
            else if (forceReload || _waitingForInitialSettings)
            {
                // The game's settings object is created after the plugin. Until it is ready,
                // use the English pack so startup UI and generated display strings are usable.
                ApplyEffectiveLanguage("en", forceReload);
            }
        }

        private static void ApplyEffectiveLanguage(string target, bool forceReload)
        {
            if (!forceReload && target == ActiveLang) return;
            ActiveLang = target;
            _activeInfo = GetInfo(target);
            LoadDictionary(target);
            _cache.Clear();
            _olderCache.Clear();
            ReapplyActiveUiTexts();
        }

        private static void NotifyLanguageChanged()
        {
            var handler = OnLanguageChanged;
            if (handler != null) handler();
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

                        var allSetTexts = UnityEngine.Object.FindObjectsOfType<setText>();
                        for (int i = 0; i < allSetTexts.Length; i++)
                        {
                            if (allSetTexts[i] != null && allSetTexts[i].isActiveAndEnabled && VanillaSetText != null)
                            {
                                try { VanillaSetText.Invoke(allSetTexts[i], null); } catch { }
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
            _formats.Clear();
            _templates.Clear();
            _embeddedPhrases.Clear();
            _byFirstChar.Clear();

            if (langCode == "zh-CN" || string.IsNullOrEmpty(_langDir)) return;
            string file = Path.Combine(_langDir, langCode + ".tsv");
            var rules = new Dictionary<string, string>(StringComparer.Ordinal);
            try
            {
                // Overlay the selected pack on English so translations added in
                // future updates have a readable fallback in every locale.
                if (langCode != "en") ReadPack(Path.Combine(_langDir, "en.tsv"), rules);
                ReadPack(file, rules);

                foreach (var rule in rules) AddTemplate(rule.Key, rule.Value);
                _templates.Sort(delegate(TranslationTemplate a, TranslationTemplate b)
                {
                    int comparison = b.LiteralLength.CompareTo(a.LiteralLength);
                    return comparison != 0 ? comparison :
                        string.CompareOrdinal(a.Match.ToString(), b.Match.ToString());
                });

                CompanyAndGameLocalizer.InjectCompanyDictionary(langCode, _exact);
                CompanyAndGameLocalizer.InjectGameFranchises(_langDir, langCode, _exact);
                foreach (var pair in _exact)
                {
                    if (!HasCjkOrFullwidth(pair.Key)) continue;
                    List<KeyValuePair<string, string>> bucket;
                    char first = pair.Key[0];
                    if (!_byFirstChar.TryGetValue(first, out bucket))
                    {
                        bucket = new List<KeyValuePair<string, string>>();
                        _byFirstChar.Add(first, bucket);
                    }
                    bucket.Add(pair);
                }
                foreach (var bucket in _byFirstChar.Values)
                {
                    bucket.Sort(delegate(KeyValuePair<string, string> a, KeyValuePair<string, string> b)
                    {
                        return b.Key.Length.CompareTo(a.Key.Length);
                    });
                }
            }
            catch (Exception ex)
            {
                if (LocalizationPlugin.Log != null)
                    LocalizationPlugin.Log.LogWarning("Failed to load lang pack " + langCode + ": " + ex.Message);
            }
        }

        private static void ReadPack(string file, Dictionary<string, string> rules)
        {
            if (!File.Exists(file))
            {
                if (LocalizationPlugin.Log != null)
                    LocalizationPlugin.Log.LogWarning("Language pack missing: " + file);
                return;
            }

            foreach (string line in File.ReadLines(file, Encoding.UTF8))
            {
                if (line.Length == 0 || line[0] == '#') continue;
                int tab = line.IndexOf('\t');
                if (tab <= 0 || tab + 1 == line.Length) continue;
                string src = line.Substring(0, tab).Replace("\\n", "\n");
                string dst = line.Substring(tab + 1).Replace("\\n", "\n");
                if (src.StartsWith(PhraseDirective, StringComparison.Ordinal))
                {
                    src = src.Substring(PhraseDirective.Length);
                    if (src.Length == 0) continue;
                    _embeddedPhrases.Add(src);
                }
                if (_parameter.IsMatch(src))
                    rules[src] = dst;
                else
                    _exact[src] = dst;
            }
        }

        private static void AddTemplate(string source, string target)
        {
            // {0} captures one line, {0:d} a signed integer, {0:n} a decimal,
            // {0:m} multiple lines, and {0:r} raw text such as a player name.
            // The target can rearrange the placeholders.
            var expression = new StringBuilder(@"\A");
            var arguments = new HashSet<string>(StringComparer.Ordinal);
            var raw = new HashSet<string>(StringComparer.Ordinal);
            int start = 0;
            int literalLength = 0;
            string anchor = "";
            string prefix = "";
            foreach (Match token in _parameter.Matches(source))
            {
                string literal = source.Substring(start, token.Index - start);
                if (start == 0) prefix = literal;
                literalLength += literal.Length;
                if (literal.Length > anchor.Length) anchor = literal;
                expression.Append(Regex.Escape(literal));
                string argument = token.Groups[1].Value;
                string group = "arg" + argument;
                if (token.Groups[2].Value == "r") raw.Add(argument);
                if (!arguments.Add(argument))
                    expression.Append(@"\k<").Append(group).Append('>');
                else
                {
                    expression.Append("(?<").Append(group).Append('>');
                    switch (token.Groups[2].Value)
                    {
                        case "d": expression.Append(@"[-+−]?\d+"); break;
                        case "n": expression.Append(@"[-+−]?\d+(?:[.,]\d+)?"); break;
                        case "m": expression.Append(@"[\s\S]*?"); break;
                        default: expression.Append(@"[^\r\n]*?"); break;
                    }
                    expression.Append(')');
                }
                start = token.Index + token.Length;
            }
            string suffix = source.Substring(start);
            literalLength += suffix.Length;
            if (suffix.Length > anchor.Length) anchor = suffix;
            if (literalLength < 2 || !HasCjkOrFullwidth(source)) return;
            foreach (Match token in _parameter.Matches(target))
            {
                if (!arguments.Contains(token.Groups[1].Value)) return;
            }
            expression.Append(Regex.Escape(suffix)).Append(@"\z");
            _templates.Add(new TranslationTemplate
            {
                Match = new Regex(expression.ToString(), RegexOptions.CultureInvariant,
                    TimeSpan.FromMilliseconds(10)),
                Prefix = prefix,
                Anchor = anchor,
                Target = target,
                LiteralLength = literalLength,
                RawArguments = raw
            });
            _formats[_parameter.Replace(source, "{$1}")] = target;
        }

        internal static bool HasCjkOrFullwidth(string s)
        {
            for (int i = 0; i < s.Length; i++)
                if (IsCjkOrFullwidth(s[i])) return true;
            return false;
        }

        internal static bool IsCjkOrFullwidth(char c)
        {
            return IsCjkIdeograph(c) || (c >= '\u3000' && c <= '\u303F') ||
                (c >= '\uFF00' && c <= '\uFFEF');
        }

        internal static string TranslateUiAssignment(Component component, string original)
        {
            if (object.ReferenceEquals(component, null)) return original;
            UiSource record;
            _originalUiTexts.TryGetValue(component, out record);
            if (string.IsNullOrEmpty(original) || !HasCjkOrFullwidth(original))
            {
                // An ASCII or empty assignment can replace a translated label. Never
                // resurrect its earlier value when the player switches languages.
                if (record != null && !string.Equals(original, record.Displayed, StringComparison.Ordinal))
                    _originalUiTexts.Remove(component);
                return RewriteCredit(original);
            }

            if (LocalizationHooks.ShouldSkipUiText(component, original))
            {
                if (record != null) _originalUiTexts.Remove(component);
                return original;
            }

            if (record != null && string.Equals(original, record.Displayed, StringComparison.Ordinal))
                original = record.Original;
            string normalized = RewriteCredit(original);
            string displayed = ActiveLang == "zh-CN" ? normalized : TranslateCore(normalized, 0);
            SaveUiSource(component, record, original, displayed);
            return displayed;
        }

        private static void SaveUiSource(Component component, UiSource record, string original, string displayed)
        {
            if (record == null)
            {
                record = new UiSource();
                _originalUiTexts.Add(component, record);
            }
            record.Original = original;
            record.Displayed = displayed;
        }

        internal static bool HasExactModMatch(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            return _exact.ContainsKey(s) || _exact.ContainsKey(s.Trim());
        }

        internal static void ReapplyUiText(Component component)
        {
            var text = component as Text;
            var tmp = component as TMP_Text;
            if (text == null && tmp == null) return;
            if (!component.gameObject.scene.IsValid()) return;

            string current = text != null ? text.text : tmp.text;
            UiSource record;
            _originalUiTexts.TryGetValue(component, out record);
            string source = current;
            if (record != null && string.Equals(current, record.Displayed, StringComparison.Ordinal))
                source = record.Original;
            else if (record != null)
            {
                _originalUiTexts.Remove(component);
                record = null;
            }
            if (string.IsNullOrEmpty(source) || !HasCjkOrFullwidth(source) ||
                LocalizationHooks.ShouldSkipUiText(component, source)) return;
            string translated = Translate(source);
            SaveUiSource(component, record, source, translated);
            if (string.Equals(current, translated, StringComparison.Ordinal)) return;
            bool previous = SuppressUiHook;
            SuppressUiHook = true;
            try
            {
                if (text != null) text.text = translated;
                else tmp.text = translated;
            }
            finally
            {
                SuppressUiHook = previous;
            }
        }

        private static void ReapplyActiveUiTexts()
        {
            // Include inactive scene objects for pooled and cached UI. A scene check
            // in ReapplyUiText keeps assets and prefabs out of this pass.
            var texts = Resources.FindObjectsOfTypeAll<Text>();
            for (int i = 0; i < texts.Length; i++) ReapplyUiText(texts[i]);
            var tmpTexts = Resources.FindObjectsOfTypeAll<TMP_Text>();
            for (int i = 0; i < tmpTexts.Length; i++) ReapplyUiText(tmpTexts[i]);
        }

        internal static string Translate(string input)
        {
            input = RewriteCredit(input);
            return ActiveLang == "zh-CN" || string.IsNullOrEmpty(input) || !HasCjkOrFullwidth(input)
                ? input : TranslateCore(input, 0);
        }

        private static string RewriteCredit(string text)
        {
            if (!string.IsNullOrEmpty(text) && text.IndexOf("By Enzo", StringComparison.OrdinalIgnoreCase) >= 0)
                return text.Replace("By Enzo", "· zjjans / Enzo-122 / hhx79").Replace("by Enzo", "· zjjans / Enzo-122 / hhx79");
            return text;
        }

        private static string TranslateCore(string input, int depth)
        {
            string result;
            if (_cache.TryGetValue(input, out result) || _olderCache.TryGetValue(input, out result))
                return result;
            if (!_exact.TryGetValue(input, out result) && !_formats.TryGetValue(input, out result))
            {
                int start = 0;
                int end = input.Length;
                while (start < end && char.IsWhiteSpace(input[start])) start++;
                while (end > start && char.IsWhiteSpace(input[end - 1])) end--;
                if (end == start) result = input;
                else if (start != 0 || end != input.Length)
                    result = input.Substring(0, start) + TranslateCore(input.Substring(start, end - start), depth)
                        + input.Substring(end);
                else if (!TryTemplate(input, depth, out result))
                    result = TranslateSegments(input, depth);
            }
            CachePut(input, result);
            return result;
        }

        private static bool TryTemplate(string input, int depth, out string translated)
        {
            translated = null;
            if (depth >= 4 || input.Length > 4096) return false;
            for (int i = 0; i < _templates.Count; i++)
            {
                TranslationTemplate template = _templates[i];
                if (!input.StartsWith(template.Prefix, StringComparison.Ordinal) ||
                    input.IndexOf(template.Anchor, StringComparison.Ordinal) < 0) continue;
                Match match;
                try { match = template.Match.Match(input); }
                catch (RegexMatchTimeoutException) { continue; }
                if (!match.Success) continue;

                translated = _parameter.Replace(template.Target, delegate(Match token)
                {
                    string argument = token.Groups[1].Value;
                    string captured = match.Groups["arg" + argument].Value;
                    return !template.RawArguments.Contains(argument) && HasCjkOrFullwidth(captured)
                        ? TranslateCore(captured, depth + 1) : captured;
                });
                return true;
            }
            return false;
        }

        private static string TranslateSegments(string input, int depth)
        {
            if (depth < 4)
            {
                int newline = input.IndexOf('\n');
                if (newline >= 0)
                {
                    var builder = new StringBuilder(input.Length);
                    int start = 0;
                    while (newline >= 0)
                    {
                        builder.Append(TranslateSegment(input.Substring(start, newline - start), depth));
                        builder.Append('\n');
                        start = newline + 1;
                        newline = input.IndexOf('\n', start);
                    }
                    builder.Append(TranslateSegment(input.Substring(start), depth));
                    return builder.ToString();
                }

                if (input.IndexOf('<') < 0)
                {
                    // Stored reviews concatenate several authored sentences into one
                    // line. Match each sentence before longest-phrase replacement.
                    int splitAt = -1;
                    for (int i = 0; i + 1 < input.Length; i++)
                    {
                        char c = input[i];
                        if (c != '。' && c != '！' && c != '？') continue;
                        if (char.IsWhiteSpace(input[i + 1])) continue;
                        splitAt = i;
                        break;
                    }
                    if (splitAt >= 0)
                    {
                        string first = TranslateSegment(input.Substring(0, splitAt + 1), depth);
                        string rest = TranslateSegment(input.Substring(splitAt + 1), depth);
                        bool separator = first.Length > 0 && rest.Length > 0 &&
                            (first[first.Length - 1] == '.' || first[first.Length - 1] == '!' || first[first.Length - 1] == '?') &&
                            !char.IsWhiteSpace(rest[0]);
                        return separator ? first + " " + rest : first + rest;
                    }
                }
                // Recognize a whole line inside one rich-text wrapper before
                // falling back to phrase replacement.
                if (input[0] == '<' && input[input.Length - 1] == '>')
                {
                    int open = input.IndexOf('>');
                    int close = input.LastIndexOf("</", StringComparison.Ordinal);
                    if (open > 0 && close > open)
                        return input.Substring(0, open + 1)
                            + TranslateSegment(input.Substring(open + 1, close - open - 1), depth)
                            + input.Substring(close);
                }
            }
            return TranslateComposed(input);
        }

        private static string TranslateSegment(string value, int depth)
        {
            return HasCjkOrFullwidth(value) ? TranslateCore(value, depth + 1) : value;
        }

        private static void CachePut(string key, string val)
        {
            if (key.Length > 4096) return;
            if (_cache.Count >= 4096)
            {
                _olderCache.Clear();
                var reusable = _olderCache;
                _olderCache = _cache;
                _cache = reusable;
            }
            _cache[key] = val;
        }

        private static string TranslateComposed(string input)
        {
            var sb = new StringBuilder(input.Length + 32);
            bool keepPunct = _activeInfo.KeepCjkPunctuation;
            bool endsWithPhraseWord = false;
            int i = 0;
            while (i < input.Length)
            {
                char c = input[i];
                if (c == '<')
                {
                    int close = input.IndexOf('>', i + 1);
                    if (close > i && close - i <= 128)
                    {
                        sb.Append(input, i, close - i + 1);
                        i = close + 1;
                        continue;
                    }
                }

                List<KeyValuePair<string, string>> bucket;
                bool matched = false;
                if (_byFirstChar.TryGetValue(c, out bucket))
                {
                    for (int b = 0; b < bucket.Count; b++)
                    {
                        var phrase = bucket[b];
                        string key = phrase.Key;
                        if (i + key.Length > input.Length ||
                            string.CompareOrdinal(input, i, key, 0, key.Length) != 0) continue;
                        bool leftCjk = i > 0 && IsCjkIdeograph(input[i - 1]);
                        bool rightCjk = i + key.Length < input.Length && IsCjkIdeograph(input[i + key.Length]);
                        if (key.Length <= 2 && (leftCjk || rightCjk) && !_embeddedPhrases.Contains(key)) continue;

                        string value = phrase.Value;
                        if (!keepPunct && i > 0 && sb.Length > 0 && value.Length > 0 &&
                            IsLatinOrDigit(sb[sb.Length - 1]) && IsLatinOrDigit(value[0]))
                            sb.Append(' ');
                        sb.Append(value);
                        endsWithPhraseWord = value.Length > 0 && IsLatinOrDigit(value[value.Length - 1]);
                        i += key.Length;
                        matched = true;
                        break;
                    }
                }
                if (matched) continue;

                if (!keepPunct && endsWithPhraseWord && IsLatinOrDigit(c)) sb.Append(' ');
                endsWithPhraseWord = false;
                if (!keepPunct)
                {
                    switch (c)
                    {
                        case '（': sb.Append('('); i++; continue;
                        case '）': sb.Append(')'); i++; continue;
                        case '【': sb.Append('['); i++; continue;
                        case '】': sb.Append(']'); i++; continue;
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
                        case '　': sb.Append(' '); i++; continue;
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
            return (c >= '\u3400' && c <= '\u4DBF') || (c >= '\u4E00' && c <= '\u9FFF') ||
                (c >= '\uF900' && c <= '\uFAFF');
        }
    }
}
