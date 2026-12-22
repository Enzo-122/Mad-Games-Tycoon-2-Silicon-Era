using System;
using System.Collections.Generic;
using System.Diagnostics;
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
        private static readonly Dictionary<int, List<TranslationTemplate>> _templatesByPrefix =
            new Dictionary<int, List<TranslationTemplate>>();
        private static readonly Dictionary<char, List<TranslationTemplate>> _templatesByAnchor =
            new Dictionary<char, List<TranslationTemplate>>();
        private static readonly HashSet<string> _embeddedPhrases = new HashSet<string>(StringComparer.Ordinal);
        private static readonly Regex _parameter = new Regex(@"\{([0-9]{1,2})(?::([dnmr]))?\}", RegexOptions.CultureInvariant);

        // Matching collects candidates before expanding nested captures. A nested
        // translation can then reuse the same scratch buffers.
        [ThreadStatic]
        private static List<TranslationTemplate> _candidateTemplates;
        [ThreadStatic]
        private static HashSet<char> _seenAnchors;

        private sealed class TranslationTemplate
        {
            internal Regex Match;
            internal string Prefix;
            internal string Anchor;
            internal string Suffix;
            internal string Pattern;
            internal string Target;
            internal TemplatePart[] Parts;
            internal int LiteralLength;
            internal int Rank;
        }

        private struct TemplatePart
        {
            internal int Start;
            internal int Length;
            internal int Group;
            internal bool Translate;
        }

        private sealed class UiSource
        {
            internal string Language;
            internal string Original;
            internal string Displayed;
        }

        private static readonly Dictionary<string, string> _exact = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<char, KeyValuePair<string, string>> _singlePhrases =
            new Dictionary<char, KeyValuePair<string, string>>();
        private static readonly Dictionary<int, List<KeyValuePair<string, string>>> _phrasesByPrefix =
            new Dictionary<int, List<KeyValuePair<string, string>>>();

        private const int EntriesPerGeneration = 4096;
        private const int CharactersPerGeneration = 512 * 1024;
        private const int CharactersPerEntry = 8192;
        private static Dictionary<string, string> _cache = new Dictionary<string, string>(StringComparer.Ordinal);
        private static Dictionary<string, string> _olderCache = new Dictionary<string, string>(StringComparer.Ordinal);
        private static int _cachedCharacters;
        private static int _olderCachedCharacters;

        // Profiling is opt-in and scoped to the caller (the Unity main thread).
        [ThreadStatic]
        private static PerformanceSample _sample;
        private static readonly Comparison<TranslationTemplate> CompareRanks = CompareTemplateRank;

        private sealed class PerformanceSample
        {
            internal long Calls;
            internal long Bypasses;
            internal long Hits;
            internal long Misses;
            internal long Ticks;
            internal long RegexAttempts;
            internal long UiRefreshes;
            internal long DictionaryHits;
        }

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
            SiliconEra.UI.UiPool.LanguageRevision++;
            _activeInfo = GetInfo(target);
            LoadDictionary(target);
            _cache.Clear();
            _olderCache.Clear();
            _cachedCharacters = 0;
            _olderCachedCharacters = 0;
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
            _templatesByPrefix.Clear();
            _templatesByAnchor.Clear();
            _embeddedPhrases.Clear();
            _singlePhrases.Clear();
            _phrasesByPrefix.Clear();

            if (langCode == "zh-CN" || string.IsNullOrEmpty(_langDir)) return;
            string file = Path.Combine(_langDir, langCode + ".tsv");
            var rules = new Dictionary<string, string>(StringComparer.Ordinal);
            try
            {
                // Overlay the selected pack on English so translations added in
                // future updates have a readable fallback in every locale.
                if (langCode != "en") ReadPack(Path.Combine(_langDir, "en.tsv"), rules);
                ReadPack(file, rules);

                var templates = new List<TranslationTemplate>(rules.Count);
                foreach (var rule in rules)
                {
                    var template = BuildTemplate(rule.Key, rule.Value);
                    if (template != null) templates.Add(template);
                }
                templates.Sort(CompareTemplatePriority);
                for (int i = 0; i < templates.Count; i++)
                {
                    TranslationTemplate template = templates[i];
                    template.Rank = i;
                    if (template.Prefix.Length == 0)
                    {
                        // A leading placeholder can match any first character. Every
                        // match still contains the selected literal anchor character.
                        char anchor = GetAnchorCharacter(template.Anchor);
                        GetOrAddBucket(_templatesByAnchor, anchor).Add(template);
                    }
                    else
                        GetOrAddBucket(_templatesByPrefix, PrefixKey(template.Prefix, 0)).Add(template);
                }

                CompanyAndGameLocalizer.InjectCompanyDictionary(langCode, _exact);
                CompanyAndGameLocalizer.InjectGameFranchises(_langDir, langCode, _exact);
                foreach (var pair in _exact)
                {
                    if (!HasCjkOrFullwidth(pair.Key)) continue;
                    if (pair.Key.Length == 1)
                        _singlePhrases.Add(pair.Key[0], pair);
                    else
                        GetOrAddBucket(_phrasesByPrefix, PrefixKey(pair.Key, 0)).Add(pair);
                }
                foreach (var bucket in _phrasesByPrefix.Values)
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

        private static TranslationTemplate BuildTemplate(string source, string target)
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
            if (literalLength < 2 || !HasCjkOrFullwidth(source)) return null;

            expression.Append(Regex.Escape(suffix)).Append(@"\z");
            string pattern = expression.ToString();
            var regex = new Regex(pattern, RegexOptions.CultureInvariant | RegexOptions.Compiled,
                TimeSpan.FromMilliseconds(10));
            var parts = new List<TemplatePart>();
            start = 0;
            foreach (Match token in _parameter.Matches(target))
            {
                string argument = token.Groups[1].Value;
                if (!arguments.Contains(argument)) return null;
                if (token.Index > start)
                    parts.Add(new TemplatePart { Start = start, Length = token.Index - start });
                parts.Add(new TemplatePart
                {
                    Group = regex.GroupNumberFromName("arg" + argument),
                    Translate = !raw.Contains(argument)
                });
                start = token.Index + token.Length;
            }
            if (target.Length > start)
                parts.Add(new TemplatePart { Start = start, Length = target.Length - start });

            _formats[_parameter.Replace(source, "{$1}")] = target;
            return new TranslationTemplate
            {
                Match = regex,
                Prefix = prefix,
                Anchor = anchor,
                Suffix = suffix,
                Pattern = pattern,
                Target = target,
                Parts = parts.ToArray(),
                LiteralLength = literalLength
            };
        }

        private static int CompareTemplatePriority(TranslationTemplate a, TranslationTemplate b)
        {
            int comparison = b.LiteralLength.CompareTo(a.LiteralLength);
            return comparison != 0 ? comparison : string.CompareOrdinal(a.Pattern, b.Pattern);
        }

        private static int CompareTemplateRank(TranslationTemplate a, TranslationTemplate b)
        {
            return a.Rank.CompareTo(b.Rank);
        }

        private static int PrefixKey(string text, int start)
        {
            if (start + 1 == text.Length) return text[start];
            return (text[start] << 16) | text[start + 1];
        }

        private static char GetAnchorCharacter(string anchor)
        {
            for (int i = 0; i < anchor.Length; i++)
                if (IsCjkOrFullwidth(anchor[i])) return anchor[i];
            return anchor[0];
        }

        private static List<TValue> GetOrAddBucket<TKey, TValue>(
            Dictionary<TKey, List<TValue>> buckets, TKey key)
        {
            List<TValue> bucket;
            if (!buckets.TryGetValue(key, out bucket))
            {
                bucket = new List<TValue>();
                buckets.Add(key, bucket);
            }
            return bucket;
        }

        internal static bool HasCjkOrFullwidth(string s)
        {
            for (int i = 0; i < s.Length; i++)
                if (s[i] >= '\u3000' && IsCjkOrFullwidth(s[i])) return true;
            return false;
        }

        internal static bool IsCjkOrFullwidth(char c)
        {
            return IsCjkIdeograph(c) || (c >= '\u3000' && c <= '\u303F') ||
                (c >= '\uFF00' && c <= '\uFFEF');
        }

        internal static string TranslateUiAssignment(Component component, string original)
        {
            PerformanceSample sample = _sample;
            if (sample == null) return TranslateUiAssignmentCore(component, original, null);
            long started = Stopwatch.GetTimestamp();
            try { return TranslateUiAssignmentCore(component, original, sample); }
            finally
            {
                sample.Calls++;
                sample.Ticks += Stopwatch.GetTimestamp() - started;
            }
        }

        private static string TranslateUiAssignmentCore(Component component, string original, PerformanceSample sample)
        {
            if (ActiveLang == "zh-CN")
            {
                if (sample != null) sample.Bypasses++;
                return RewriteCredit(original);
            }
            if (object.ReferenceEquals(component, null)) return original;
            UiSource record;
            _originalUiTexts.TryGetValue(component, out record);
            if (string.IsNullOrEmpty(original) || !HasCjkOrFullwidth(original))
            {
                // ASCII, numeric and empty updates can replace an earlier translated label.
                if (record != null && !string.Equals(original, record.Displayed, StringComparison.Ordinal))
                    _originalUiTexts.Remove(component);
                if (sample != null) sample.Bypasses++;
                return RewriteCredit(original);
            }

            if (LocalizationHooks.ShouldSkipUiText(component, original))
            {
                if (record != null) _originalUiTexts.Remove(component);
                if (sample != null) sample.Bypasses++;
                return original;
            }

            if (record != null && string.Equals(original, record.Displayed, StringComparison.Ordinal))
                original = record.Original;
            if (record != null && record.Language == ActiveLang &&
                string.Equals(original, record.Original, StringComparison.Ordinal))
            {
                if (sample != null) sample.Bypasses++;
                return record.Displayed;
            }
            string displayed = TranslatePrepared(RewriteCredit(original), sample);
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
            record.Language = ActiveLang;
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
            if (ActiveLang == "zh-CN" && record == null) return;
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
            if (_sample != null) _sample.UiRefreshes++;
            // Include inactive scene objects for pooled and cached UI. A scene check
            // in ReapplyUiText keeps assets and prefabs out of this pass.
            var texts = Resources.FindObjectsOfTypeAll<Text>();
            for (int i = 0; i < texts.Length; i++) ReapplyUiText(texts[i]);
            var tmpTexts = Resources.FindObjectsOfTypeAll<TMP_Text>();
            for (int i = 0; i < tmpTexts.Length; i++) ReapplyUiText(tmpTexts[i]);
        }

        internal static void BeginPerformanceSample()
        {
            _sample = new PerformanceSample();
        }

        internal static long[] EndPerformanceSample()
        {
            // Calls (direct and UI setters), bypasses, cache hits, cache misses,
            // elapsed Stopwatch ticks, regex attempts, refreshes, cache entries,
            // dictionary hits, retained cache UTF-16 characters.
            PerformanceSample sample = _sample;
            _sample = null;
            if (sample == null) return new long[10];
            return new[]
            {
                sample.Calls, sample.Bypasses, sample.Hits, sample.Misses, sample.Ticks,
                sample.RegexAttempts, sample.UiRefreshes, _cache.Count + _olderCache.Count,
                sample.DictionaryHits, _cachedCharacters + _olderCachedCharacters
            };
        }

        internal static string Translate(string input)
        {
            PerformanceSample sample = _sample;
            if (sample == null) return TranslateInput(input, null);
            long started = Stopwatch.GetTimestamp();
            try { return TranslateInput(input, sample); }
            finally
            {
                sample.Calls++;
                sample.Ticks += Stopwatch.GetTimestamp() - started;
            }
        }

        private static string TranslateInput(string input, PerformanceSample sample)
        {
            input = RewriteCredit(input);
            if (string.IsNullOrEmpty(input) || ActiveLang == "zh-CN" || !HasCjkOrFullwidth(input))
            {
                if (sample != null) sample.Bypasses++;
                return input;
            }
            return TranslatePrepared(input, sample);
        }

        internal static string RewriteCredit(string text)
        {
            const string creditTail = "y Enzo";
            const string credit = "· zjjans / Enzo-122 / hhx79";
            if (text == null || text.Length <= creditTail.Length) return text;
            int index = text.IndexOf(creditTail, 1, StringComparison.Ordinal);
            while (index >= 0)
            {
                char initial = text[index - 1];
                if (initial == 'B' || initial == 'b')
                    return text.Replace("By Enzo", credit).Replace("by Enzo", credit);
                index = text.IndexOf(creditTail, index + creditTail.Length, StringComparison.Ordinal);
            }
            return text;
        }

        private static string TranslatePrepared(string input, PerformanceSample sample)
        {
            if (ActiveLang == "zh-CN")
            {
                if (sample != null) sample.Bypasses++;
                return input;
            }

            string result;
            if (_exact.TryGetValue(input, out result) || _formats.TryGetValue(input, out result))
            {
                if (sample != null) sample.DictionaryHits++;
                return result;
            }
            if (_cache.TryGetValue(input, out result))
            {
                if (sample != null) sample.Hits++;
                return result;
            }
            if (_olderCache.TryGetValue(input, out result))
            {
                if (sample != null) sample.Hits++;
                _olderCache.Remove(input);
                _olderCachedCharacters -= input.Length + result.Length;
                CachePut(input, result);
                return result;
            }

            if (sample != null) sample.Misses++;
            result = TranslateDynamic(input, 0);
            CachePut(input, result);
            return result;
        }

        private static string TranslateCore(string input, int depth)
        {
            string result;
            if (_exact.TryGetValue(input, out result) || _formats.TryGetValue(input, out result))
                return result;
            // Nested translations have a smaller remaining depth budget.
            return TranslateDynamic(input, depth);
        }

        private static string TranslateDynamic(string input, int depth)
        {
            int start = 0;
            int end = input.Length;
            while (start < end && char.IsWhiteSpace(input[start])) start++;
            while (end > start && char.IsWhiteSpace(input[end - 1])) end--;
            if (end == start) return input;
            if (start != 0 || end != input.Length)
                return input.Substring(0, start) + TranslateCore(input.Substring(start, end - start), depth)
                    + input.Substring(end);
            string translated;
            return TryTemplate(input, depth, out translated) ? translated : TranslateSegments(input, depth);
        }

        private static bool TryTemplate(string input, int depth, out string translated)
        {
            translated = null;
            if (depth >= 4 || input.Length > 4096 ||
                (_templatesByPrefix.Count == 0 && _templatesByAnchor.Count == 0)) return false;

            List<TranslationTemplate> candidates = _candidateTemplates;
            if (candidates == null) _candidateTemplates = candidates = new List<TranslationTemplate>();
            List<TranslationTemplate> bucket;
            if (input.Length >= 2 && _templatesByPrefix.TryGetValue(PrefixKey(input, 0), out bucket))
                candidates.AddRange(bucket);
            if (_templatesByPrefix.TryGetValue(input[0], out bucket)) candidates.AddRange(bucket);
            if (_templatesByAnchor.Count != 0)
            {
                HashSet<char> seen = _seenAnchors;
                if (seen == null) _seenAnchors = seen = new HashSet<char>();
                for (int i = 0; i < input.Length; i++)
                {
                    if (_templatesByAnchor.TryGetValue(input[i], out bucket) && seen.Add(input[i]))
                        candidates.AddRange(bucket);
                }
                seen.Clear();
            }
            if (candidates.Count > 1) candidates.Sort(CompareRanks);

            TranslationTemplate matchedTemplate = null;
            Match match = null;
            PerformanceSample sample = _sample;
            for (int i = 0; i < candidates.Count; i++)
            {
                TranslationTemplate template = candidates[i];
                if (input.Length < template.LiteralLength ||
                    !input.StartsWith(template.Prefix, StringComparison.Ordinal) ||
                    !input.EndsWith(template.Suffix, StringComparison.Ordinal) ||
                    (template.Anchor != template.Prefix && template.Anchor != template.Suffix &&
                        input.IndexOf(template.Anchor, StringComparison.Ordinal) < 0)) continue;
                if (sample != null) sample.RegexAttempts++;
                try { match = template.Match.Match(input); }
                catch (RegexMatchTimeoutException) { continue; }
                if (!match.Success) continue;
                matchedTemplate = template;
                break;
            }
            candidates.Clear();
            if (matchedTemplate == null) return false;

            var output = new StringBuilder(input.Length);
            TemplatePart[] parts = matchedTemplate.Parts;
            for (int i = 0; i < parts.Length; i++)
            {
                TemplatePart part = parts[i];
                if (part.Group == 0)
                    output.Append(matchedTemplate.Target, part.Start, part.Length);
                else
                {
                    string captured = match.Groups[part.Group].Value;
                    output.Append(part.Translate ? TranslateSegment(captured, depth) : captured);
                }
            }
            translated = output.ToString();
            return true;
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

        private static void CachePut(string key, string value)
        {
            int characters = key.Length + value.Length;
            if (characters > CharactersPerEntry) return;
            if (_cache.Count >= EntriesPerGeneration || _cachedCharacters + characters > CharactersPerGeneration)
            {
                _olderCache.Clear();
                var reusable = _olderCache;
                _olderCache = _cache;
                _cache = reusable;
                _olderCachedCharacters = _cachedCharacters;
                _cachedCharacters = 0;
            }
            _cache.Add(key, value);
            _cachedCharacters += characters;
        }

        private static bool TryPhrase(string input, int start, out KeyValuePair<string, string> phrase)
        {
            List<KeyValuePair<string, string>> bucket;
            if (start + 1 < input.Length && _phrasesByPrefix.TryGetValue(PrefixKey(input, start), out bucket))
            {
                for (int i = 0; i < bucket.Count; i++)
                {
                    phrase = bucket[i];
                    int end = start + phrase.Key.Length;
                    if (end > input.Length ||
                        string.CompareOrdinal(input, start, phrase.Key, 0, phrase.Key.Length) != 0) continue;
                    if (phrase.Key.Length > 2 || CanUseShortPhrase(input, start, end, phrase.Key))
                        return true;
                }
            }
            return _singlePhrases.TryGetValue(input[start], out phrase) &&
                CanUseShortPhrase(input, start, start + 1, phrase.Key);
        }

        private static bool CanUseShortPhrase(string input, int start, int end, string key)
        {
            return ((start == 0 || !IsCjkIdeograph(input[start - 1])) &&
                (end == input.Length || !IsCjkIdeograph(input[end]))) || _embeddedPhrases.Contains(key);
        }

        private static string TranslateComposed(string input)
        {
            StringBuilder output = null;
            bool keepPunct = _activeInfo.KeepCjkPunctuation;
            bool endsWithPhraseWord = false;
            int literalStart = 0;
            int i = 0;
            while (i < input.Length)
            {
                char c = input[i];
                if (c == '<')
                {
                    int close = input.IndexOf('>', i + 1);
                    if (close > i && close - i <= 128)
                    {
                        i = close + 1;
                        continue;
                    }
                }

                KeyValuePair<string, string> phrase;
                if (TryPhrase(input, i, out phrase))
                {
                    if (output == null) output = new StringBuilder(input.Length + 32);
                    output.Append(input, literalStart, i - literalStart);
                    string value = phrase.Value;
                    if (!keepPunct && output.Length > 0 && value.Length > 0 &&
                        IsLatinOrDigit(output[output.Length - 1]) && IsLatinOrDigit(value[0]))
                        output.Append(' ');
                    output.Append(value);
                    endsWithPhraseWord = value.Length > 0 && IsLatinOrDigit(value[value.Length - 1]);
                    i += phrase.Key.Length;
                    literalStart = i;
                    continue;
                }

                if (!keepPunct)
                {
                    if (endsWithPhraseWord && IsLatinOrDigit(c))
                    {
                        output.Append(input, literalStart, i - literalStart).Append(' ');
                        literalStart = i;
                    }
                    string punct = GetPunctuation(c);
                    if (punct != null)
                    {
                        if (output == null) output = new StringBuilder(input.Length + 32);
                        output.Append(input, literalStart, i - literalStart).Append(punct);
                        literalStart = i + 1;
                    }
                }
                endsWithPhraseWord = false;
                i++;
            }
            if (output == null) return input;
            return output.Append(input, literalStart, input.Length - literalStart).ToString();
        }

        private static string GetPunctuation(char c)
        {
            switch (c)
            {
                case '（': return "(";
                case '）': return ")";
                case '【': return "[";
                case '】': return "]";
                case '《':
                case '「':
                case '》':
                case '」': return "\"";
                case '：': return ": ";
                case '，':
                case '、': return ", ";
                case '。': return ".";
                case '！': return "!";
                case '？': return "?";
                case '；': return "; ";
                case '　': return " ";
                default: return null;
            }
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
