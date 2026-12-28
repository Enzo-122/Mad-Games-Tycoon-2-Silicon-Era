using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace Mgt2SiliconEraWorld
{
    // v1.2.0 Public Living World Context Bridge!
    // Inspired by & integrated from the WorldBridge prototype by NexusMods: shiqian114.
    //
    // Responsibilities:
    //  1. Builds a clean, token-budgeted "【行业世界状态】" snapshot directly from WorldState
    //     (Patents, Active Rival Sales Blitzes/Counter-Crushes, Top Extreme Rivals & Agendas,
    //      Proprietary Engine Mastery, Recent Award Lobbying/Scandals, Active Events, Latest Community Posts).
    //  2. Exposes clean PUBLIC STATIC APIs so external AI mods can read live world state directly in memory
    //     without fragile reflection or disk polling!
    //  3. Optional backward-compatible bridge for external AI_GameDesc mod (ONLY runs if
    //     mods/AI_GameDesc/ai_config.json actually exists; uses atomic writes + strict JSON validation + .bak backup!).
    public static class WorldContextBridge
    {
        private const string StartMarker = "【行业世界状态】";
        private const string EndMarker = "【行业世界状态结束】";

        private static string _lastContext = "";
        private static string _lastExternalInjected = "";
        private static string _gameRootCached;

        internal static void ResetSnapshot()
        {
            _lastContext = "";
            _lastExternalInjected = "";
        }

        public static double CrowdfundingConversion(mainScript main)
        {
            // Ops v2.2 reads this as a binary credit flag. A normal trust modifier (e.g. 0.98)
            // must never be mistaken for the 96-week default penalty. EA sales use the full curve.
            return Commerce.CanAct(main) && EarlyAccessEngine.CreditWeeksRemaining(main) > 0 ? .5d : 1d;
        }

        public static string GetLastWorldContext()
        {
            return _lastContext ?? "";
        }

        public static string GetCurrentWorldContext()
        {
            var mS = SiliconEraWorldPlugin.GetMainCached();
            return BuildWorldContext(mS, 6, 6, 8, 4);
        }

        public static void PublishPlatformOpinion(mainScript main, string action, string subject, int players, int investors)
        {
            OpinionEngine.Pulse(main, action, subject, "", players, investors);
        }
        public static void SafeAddFans(mainScript main, int amount, int genre)
        {
            if (OpinionEngine.CanWrite(main)) PatentAndIpEngine.SafeAddFans(main, amount, genre);
        }
        public static bool CanOpenPlatform(mainScript main)
        {
            return SiliconEraDockAndHubBridge.IsInActiveGameplay(main);
        }
        public static void ClosePlatformPeers()
        {
            NativeWorldHubWindow.Close();
            NativeOptimizationWindow.Close();
            NextGenResearchWindow.Close();
            FinancialDeskWindow.Close();
            SiliconEraDockAndHubBridge.CloseQuickMenu();
        }

        public static void PublishStrategicInvestorOpinion(mainScript mS, string action, string company, string subject,
            int playerDelta, int investorDelta)
        {
            OpinionEngine.Strategic(mS, action, company, subject, playerDelta, investorDelta);
        }

        public static string GetEraTechBenchmark(int year)
        {
            return EraKnowledgeBase.GetEraTechLine(year);
        }

        public static string GetHistoricalMilestoneContext(int year)
        {
            return EraKnowledgeBase.GetContemporaryMilestones(year, 8);
        }

        public static string BuildWorldContext(mainScript mS, int maxPatents, int maxRivals, int maxFeed, int maxEvents)
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine(StartMarker);
                if (mS != null && mS.year > 0)
                    sb.AppendFormat("当前行业纪年：{0}年 第{1}周", mS.year, mS.week).AppendLine();

                int sections = 0;
                if (mS != null)
                {
                    sb.AppendLine(OpinionEngine.WorldMood(mS));
                    StudioReputationEngine.AppendContext(sb, mS, AiReviewEngine.DetectActiveLang().StartsWith("zh", StringComparison.OrdinalIgnoreCase));
                    string supplyPolicy = AiExpansion.Context(mS);
                    if (!string.IsNullOrEmpty(supplyPolicy)) sb.AppendLine(supplyPolicy);
                    CrossoverEngine.AppendContext(sb);
                    Commerce.AppendContext(sb, mS, AiReviewEngine.DetectActiveLang().StartsWith("zh",StringComparison.OrdinalIgnoreCase));
                    sections++;
                }

                // 1. Active Rival Sales Blitzes & Quality Counter-Crushes (v1.1.1)
                if (WorldState.ActiveBlitzes.Count > 0)
                {
                    bool hdr = false;
                    for (int i = 0; i < WorldState.ActiveBlitzes.Count; i++)
                    {
                        var b = WorldState.ActiveBlitzes[i];
                        if (b.WeeksLeft <= 0) continue;
                        if (!hdr) { sb.AppendLine("正在爆发的宿敌销量狙击战："); hdr = true; sections++; }
                        int pct = Mathf.RoundToInt(Mathf.Abs(b.SalesMultiplier - 1f) * 100f);
                        if (b.IsCounterCrushed)
                            sb.AppendFormat("  · {0} 狙击玩家《{1}》反遭口碑反杀（玩家评分 {2}% vs 对手标杆 {3}%，周销量 +{4}%，剩 {5} 周）",
                                b.RivalName, b.GameName, b.PlayerScore, b.RivalQualityBar, pct, b.WeeksLeft).AppendLine();
                        else
                            sb.AppendFormat("  · {0} 正在重金狙击玩家《{1}》（玩家评分 {2}% vs 对手标杆 {3}%，周销量受压 -{4}%，剩 {5} 周）",
                                b.RivalName, b.GameName, b.PlayerScore, b.RivalQualityBar, pct, b.WeeksLeft).AppendLine();
                    }
                }

                // 2. Living Rival Studios (sorted by strongest relation extremes so Arch-Rivals & Allies appear first!)
                if (WorldState.Rivals.Count > 0 && maxRivals > 0)
                {
                    var rList = new List<RivalProfile>(WorldState.Rivals.Values);
                    rList.Sort(delegate(RivalProfile a, RivalProfile b)
                    {
                        return Math.Abs(b.Relation).CompareTo(Math.Abs(a.Relation));
                    });
                    sb.AppendLine("头部大厂关系与动态：");
                    sections++;
                    int take = Math.Min(maxRivals, rList.Count);
                    for (int i = 0; i < take; i++)
                    {
                        var r = rList[i];
                        string stance = r.Relation >= 35 ? "战略盟友" : (r.Relation >= 10 ? "友好" : (r.Relation <= LivingWorldAndAiEngine.HostileThreshold ? "敌对宿敌" : (r.Relation < -10 ? "紧张" : "中立")));
                        sb.AppendFormat("  · {0}（{1}，关系 {2}{3}·{4}）{5}",
                            r.Name,
                            LivingWorldAndAiEngine.ArchetypeName(r.Archetype),
                            r.Relation >= 0 ? "+" : "",
                            r.Relation,
                            stance,
                            string.IsNullOrEmpty(r.Agenda) ? "" : (" — " + r.Agenda)).AppendLine();
                    }
                }

                // 3. Active Game Patents
                if (WorldState.Patents.Count > 0 && maxPatents > 0)
                {
                    bool hdr = false;
                    int added = 0;
                    for (int i = 0; i < WorldState.Patents.Count && added < maxPatents; i++)
                    {
                        var p = WorldState.Patents[i];
                        if (mS != null && p.ExpiresYear < mS.year) continue;
                        if (!hdr) { sb.AppendLine("玩家持有有效游戏专利："); hdr = true; sections++; }
                        sb.AppendFormat("  · 《{0}》（{1}年注册，{2}，累计版税 ${3:N0}）",
                            p.Name, p.YearFiled, p.OpenLicensing ? "开放授权" : "独家封锁护城河", p.TotalRoyalties).AppendLine();
                        added++;
                    }
                }

                // 4. Recent Award Lobbying / Bribery Scandals (v1.1.1)
                if (WorldState.AwardLobbies.Count > 0)
                {
                    bool hdr = false;
                    int added = 0;
                    for (int i = 0; i < WorldState.AwardLobbies.Count && added < 3; i++)
                    {
                        var a = WorldState.AwardLobbies[i];
                        if (!hdr) { sb.AppendLine("年度评奖公关与舆论记录："); hdr = true; sections++; }
                        sb.AppendFormat("  · [{0}年] 《{1}》：{2}", a.Year, a.GameName, a.Summary).AppendLine();
                        added++;
                    }
                }

                // 5. Active Dynamic Industry Events
                if (WorldState.Events.Count > 0 && maxEvents > 0)
                {
                    bool hdr = false;
                    int added = 0;
                    for (int i = 0; i < WorldState.Events.Count && added < maxEvents; i++)
                    {
                        var ev = WorldState.Events[i];
                        if (ev.Resolved && added >= 2) continue;
                        if (!hdr) { sb.AppendLine("近期行业突发事件："); hdr = true; sections++; }
                        if (!ev.Resolved)
                            sb.AppendFormat("  · [进行中] {0}", ev.Title).AppendLine();
                        else
                            sb.AppendFormat("  · [已处理] {0} — {1}", ev.Title, ev.ResolutionText).AppendLine();
                        added++;
                    }
                }

                // 5.5. Recent Custom Studio Stories & Narrative Controversies (v1.3.0)
                if (WorldState.Stories.Count > 0)
                {
                    bool hdr = false;
                    int added = 0;
                    foreach (var kv in WorldState.Stories)
                    {
                        if (added >= 3) break;
                        var st = kv.Value;
                        if (string.IsNullOrEmpty(st.Synopsis)) continue;
                        if (!hdr) { sb.AppendLine("工作室代表作剧情档案："); hdr = true; sections++; }
                        sb.AppendFormat("  · 《{0}》[{1}]：{2}{3}",
                            st.GameName,
                            st.TagSummary,
                            st.VerdictTitle,
                            string.IsNullOrEmpty(st.LaunchOutcome) ? "" : (" — " + st.LaunchOutcome)).AppendLine();
                        added++;
                    }
                }

                if (mS != null && !mS.multiplayer && !mS.mpLobbyOpen)
                {
                    sb.AppendFormat("工作室自研引擎优化工艺：Lv{0}。", OptimizationEngine.State.CraftLevel).AppendLine();
                    sections++;
                    int added = 0;
                    for (int i = 0; i < WorldState.Feed.Count && added < 3; i++)
                    {
                        var post = WorldState.Feed[i];
                        if (post.Kind != PostKind.ProductionOptimization) continue;
                        sb.Append("  · ").AppendLine(post.Title);
                        added++;
                    }
                }

                // 6. Latest Community & Press Buzz (index 0 is newest!)
                if (WorldState.Feed.Count > 0 && maxFeed > 0)
                {
                    sb.AppendLine("社区近期热点舆论：");
                    sections++;
                    int take = Math.Min(maxFeed, WorldState.Feed.Count);
                    for (int i = 0; i < take; i++)
                    {
                        var post = WorldState.Feed[i];
                        string title = OpinionEngine.PostTitle(post);
                        if (string.IsNullOrEmpty(title)) continue;
                        sb.AppendFormat("  · [{0}] {1}（{2} 赞）", OpinionEngine.PostAuthor(post), title, post.Upvotes).AppendLine();
                    }
                }

                if (sections == 0)
                {
                    _lastContext = "";
                    return "";
                }

                sb.Append(EndMarker);
                _lastContext = sb.ToString();
                return _lastContext;
            }
            catch (Exception ex)
            {
                if (SiliconEraWorldPlugin.Log != null)
                    SiliconEraWorldPlugin.Log.LogWarning("WorldContextBridge BuildWorldContext: " + ex.Message);
                return "";
            }
        }

        // =====================================================================
        // OPTIONAL SAFE EXTERNAL BRIDGE FOR AI_GameDesc (if user installed it)
        // Event-driven (weekly / launch), atomic file write + .bak + strict JSON check!
        // =====================================================================
        internal static void SyncExternalAiGameDescIfPresent(mainScript mS)
        {
            if (SiliconEraWorldPlugin.CfgEnableExternalAiGameDescBridge != null
                && !SiliconEraWorldPlugin.CfgEnableExternalAiGameDescBridge.Value)
                return;

            try
            {
                string gameRoot = ResolveGameRoot();
                if (string.IsNullOrEmpty(gameRoot)) return;
                string modDir = Path.Combine(Path.Combine(gameRoot, "mods"), "AI_GameDesc");
                if (!Directory.Exists(modDir)) return;

                string ctx = BuildWorldContext(mS, 6, 6, 8, 4);
                if (string.IsNullOrEmpty(ctx) || ctx == _lastExternalInjected) return;

                // 1. Always write clean plain-text world_context.txt (zero JSON risk)
                string txtPath = Path.Combine(modDir, "world_context.txt");
                File.WriteAllText(txtPath, ctx, new UTF8Encoding(false));

                // 2. Safely update ai_config.json only if present & valid
                string cfgPath = Path.Combine(modDir, "ai_config.json");
                if (File.Exists(cfgPath))
                {
                    InjectIntoExternalAiConfigSafe(cfgPath, ctx);
                }
                _lastExternalInjected = ctx;
            }
            catch (Exception ex)
            {
                if (SiliconEraWorldPlugin.Log != null)
                    SiliconEraWorldPlugin.Log.LogWarning("WorldContextBridge external sync skipped: " + ex.Message);
            }
        }

        internal static bool InjectIntoExternalAiConfigSafe(string cfgPath, string ctx)
        {
            if (string.IsNullOrEmpty(cfgPath) || !File.Exists(cfgPath) || string.IsNullOrEmpty(ctx))
                return false;

            string origJson = File.ReadAllText(cfgPath, Encoding.UTF8);
            if (!ValidateJsonStrict(origJson)) return false;

            // Create one-time clean backup before first modification
            string bakPath = cfgPath + ".siliconera.bak";
            if (!File.Exists(bakPath))
            {
                try { File.Copy(cfgPath, bakPath, false); } catch { }
            }

            string escaped = JsonEscapeBody(ctx);
            string block = "\\n\\n" + escaped;
            string updated = origJson;
            bool changed = false;

            string[] keys = new string[] { "promptTemplate", "reviewPromptTemplate" };
            for (int k = 0; k < keys.Length; k++)
            {
                string keyPat = "\"" + keys[k] + "\"";
                int kp = updated.IndexOf(keyPat, StringComparison.Ordinal);
                if (kp < 0) continue;
                int colon = updated.IndexOf(':', kp + keyPat.Length);
                if (colon < 0) continue;
                int vs = colon + 1;
                while (vs < updated.Length && char.IsWhiteSpace(updated[vs])) vs++;
                if (vs >= updated.Length || updated[vs] != '"') continue;

                int ve = FindJsonStringEnd(updated, vs);
                if (ve < 0) continue;

                string rawVal = updated.Substring(vs, ve - vs + 1);
                string cleaned = rawVal;

                // Remove any previous injected block cleanly
                int cs = cleaned.IndexOf(StartMarker, StringComparison.Ordinal);
                if (cs >= 0)
                {
                    int ce = cleaned.IndexOf(EndMarker, cs, StringComparison.Ordinal);
                    if (ce > cs)
                    {
                        int removeFrom = cs;
                        while (removeFrom >= 2 && cleaned.Substring(removeFrom - 2, 2) == "\\n")
                            removeFrom -= 2;
                        cleaned = cleaned.Remove(removeFrom, ce + EndMarker.Length - removeFrom);
                    }
                }

                int infoIdx = cleaned.IndexOf("{info}", StringComparison.Ordinal);
                if (infoIdx < 0) continue;
                cleaned = cleaned.Insert(infoIdx + "{info}".Length, block);

                if (cleaned != rawVal)
                {
                    updated = updated.Substring(0, vs) + cleaned + updated.Substring(ve + 1);
                    changed = true;
                }
            }

            if (!changed) return false;
            if (!ValidateJsonStrict(updated))
            {
                if (SiliconEraWorldPlugin.Log != null)
                    SiliconEraWorldPlugin.Log.LogWarning("WorldContextBridge: strict JSON validation failed after injection; write aborted safely.");
                return false;
            }

            // Atomic write via temp file
            string tmpPath = cfgPath + ".tmp";
            File.WriteAllText(tmpPath, updated, new UTF8Encoding(false));
            if (File.Exists(cfgPath)) File.Delete(cfgPath);
            File.Move(tmpPath, cfgPath);
            return true;
        }

        private static string ResolveGameRoot()
        {
            if (_gameRootCached != null) return _gameRootCached;
            try
            {
                string loc = Assembly.GetExecutingAssembly().Location;
                var dir = new DirectoryInfo(Path.GetDirectoryName(loc));
                while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Mad Games Tycoon 2.exe")))
                    dir = dir.Parent;
                _gameRootCached = dir != null ? dir.FullName : "";
            }
            catch { _gameRootCached = ""; }
            return _gameRootCached;
        }

        internal static string JsonEscapeBody(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length + 32);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\\') sb.Append("\\\\");
                else if (c == '"') sb.Append("\\\"");
                else if (c == '\r') { if (i + 1 < s.Length && s[i + 1] == '\n') i++; sb.Append("\\n"); }
                else if (c == '\n') sb.Append("\\n");
                else if (c == '\t') sb.Append(' ');
                else if (c < 0x20) sb.Append(' ');
                else sb.Append(c);
            }
            return sb.ToString();
        }

        private static int FindJsonStringEnd(string s, int openQuoteIdx)
        {
            bool esc = false;
            for (int i = openQuoteIdx + 1; i < s.Length; i++)
            {
                char ch = s[i];
                if (esc) { esc = false; continue; }
                if (ch == '\\') { esc = true; continue; }
                if (ch == '"') return i;
            }
            return -1;
        }

        // Strict recursive-descent JSON syntax validator (zero external dependencies!)
        internal static bool ValidateJsonStrict(string json)
        {
            if (string.IsNullOrEmpty(json)) return false;
            int idx = 0;
            if (!ParseJsonValue(json, ref idx, 0)) return false;
            SkipWs(json, ref idx);
            return idx == json.Length;
        }

        private static void SkipWs(string s, ref int i)
        {
            while (i < s.Length && (s[i] == ' ' || s[i] == '\t' || s[i] == '\r' || s[i] == '\n')) i++;
        }

        private static bool ParseJsonValue(string s, ref int i, int depth)
        {
            if (depth > 32) return false;
            SkipWs(s, ref i);
            if (i >= s.Length) return false;
            char c = s[i];
            if (c == '{') return ParseJsonObject(s, ref i, depth + 1);
            if (c == '[') return ParseJsonArray(s, ref i, depth + 1);
            if (c == '"') return ParseJsonString(s, ref i);
            if (c == 't') return MatchLiteral(s, ref i, "true");
            if (c == 'f') return MatchLiteral(s, ref i, "false");
            if (c == 'n') return MatchLiteral(s, ref i, "null");
            if (c == '-' || (c >= '0' && c <= '9')) return ParseJsonNumber(s, ref i);
            return false;
        }

        private static bool ParseJsonObject(string s, ref int i, int depth)
        {
            i++; // '{'
            SkipWs(s, ref i);
            if (i < s.Length && s[i] == '}') { i++; return true; }
            while (i < s.Length)
            {
                SkipWs(s, ref i);
                if (i >= s.Length || s[i] != '"') return false;
                if (!ParseJsonString(s, ref i)) return false;
                SkipWs(s, ref i);
                if (i >= s.Length || s[i] != ':') return false;
                i++;
                if (!ParseJsonValue(s, ref i, depth)) return false;
                SkipWs(s, ref i);
                if (i >= s.Length) return false;
                if (s[i] == '}') { i++; return true; }
                if (s[i] != ',') return false;
                i++;
            }
            return false;
        }

        private static bool ParseJsonArray(string s, ref int i, int depth)
        {
            i++; // '['
            SkipWs(s, ref i);
            if (i < s.Length && s[i] == ']') { i++; return true; }
            while (i < s.Length)
            {
                if (!ParseJsonValue(s, ref i, depth)) return false;
                SkipWs(s, ref i);
                if (i >= s.Length) return false;
                if (s[i] == ']') { i++; return true; }
                if (s[i] != ',') return false;
                i++;
            }
            return false;
        }

        private static bool ParseJsonString(string s, ref int i)
        {
            i++; // '"'
            while (i < s.Length)
            {
                char c = s[i++];
                if (c == '"') return true;
                if (c < 0x20) return false; // unescaped control char invalid in JSON
                if (c == '\\')
                {
                    if (i >= s.Length) return false;
                    char e = s[i++];
                    if (e == '"' || e == '\\' || e == '/' || e == 'b' || e == 'f' || e == 'n' || e == 'r' || e == 't')
                        continue;
                    if (e == 'u')
                    {
                        if (i + 4 > s.Length) return false;
                        for (int h = 0; h < 4; h++)
                        {
                            char hc = s[i++];
                            bool hex = (hc >= '0' && hc <= '9') || (hc >= 'a' && hc <= 'f') || (hc >= 'A' && hc <= 'F');
                            if (!hex) return false;
                        }
                        continue;
                    }
                    return false;
                }
            }
            return false;
        }

        private static bool ParseJsonNumber(string s, ref int i)
        {
            if (s[i] == '-') i++;
            if (i >= s.Length || s[i] < '0' || s[i] > '9') return false;
            while (i < s.Length && s[i] >= '0' && s[i] <= '9') i++;
            if (i < s.Length && s[i] == '.')
            {
                i++;
                if (i >= s.Length || s[i] < '0' || s[i] > '9') return false;
                while (i < s.Length && s[i] >= '0' && s[i] <= '9') i++;
            }
            if (i < s.Length && (s[i] == 'e' || s[i] == 'E'))
            {
                i++;
                if (i < s.Length && (s[i] == '+' || s[i] == '-')) i++;
                if (i >= s.Length || s[i] < '0' || s[i] > '9') return false;
                while (i < s.Length && s[i] >= '0' && s[i] <= '9') i++;
            }
            return true;
        }

        private static bool MatchLiteral(string s, ref int i, string lit)
        {
            if (i + lit.Length > s.Length) return false;
            for (int k = 0; k < lit.Length; k++)
                if (s[i + k] != lit[k]) return false;
            i += lit.Length;
            return true;
        }
    }
}
