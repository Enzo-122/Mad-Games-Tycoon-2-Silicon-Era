using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Mgt2SiliconEraWorld
{
    // v1.3.0 Custom Game Story & Narrative Mechanics Engine!
    // Deeply integrated and expanded from the MGT2 GameLore prototype by NexusMods: shiqian114 / hudanping1.
    //
    // Features:
    //  1. 5 Curated Narrative Slots x 20 Handcrafted Tags = 100 Tags (3,200,000 story combinations).
    //  2. Verified Real EngineFeatures.txt Tech-Ahead (★) Unlocking:
    //     Tags unlock when (CurrentYear >= UnlockYear) OR (Player has researched the mapped EngineFeature ahead of era!).
    //  3. 8 Dynamic Narrative Synopsis Templates + Pure-Gameplay Guard + Automatic Sequel / IP Continuity.
    //  4. Real Gameplay Impact & Risk/Reward Tradeoffs:
    //     - Genre & Tag Harmony -> Quality Ceiling (+2%..+6%) & IP Prestige (+10..+24)
    //     - Tech-Ahead (★) Innovation -> Quality Ceiling (+3%..+7%) & Launch Hype (+8..+14)
    //     - Bold Mashup / Narrative Controversy -> Launch Hype (+12..+22) + 4-Week Viral Sales Buzz (+10%..+18%),
    //       with real Post-Launch Reputation Verdict (>=80 Cult Classic boost vs <76 Backlash IP/Fan hit!)
    //     - Pure Gameplay Purity ("无剧情纯玩法") -> Steady +3.5% Gameplay focus, zero controversy risk.
    //  5. Deeply connected to AI Press Reviews (both Offline & Live LLM), WorldContextBridge, Community Feed, & Save Slots.
    internal static class GameStoryEngine
    {
        private const int DefaultCultClassicThreshold = 80;
        private const int DefaultBacklashThreshold = 76;

        internal sealed class StoryTagDef
        {
            public string Label;
            public int UnlockYear;
            public int FeatureId; // Verified real EngineFeatures.txt ID, or -1 if pure calendar
            public string ThemeGroup; // "modern", "scifi", "fantasy", "wuxia", "dark", "historical", "meta", "pure"

            public StoryTagDef(string label, int unlockYear, int featureId, string themeGroup)
            {
                Label = label;
                UnlockYear = unlockYear;
                FeatureId = featureId;
                ThemeGroup = themeGroup;
            }
        }

        internal sealed class StorySlotDef
        {
            public string Name;
            public StoryTagDef[] Tags;

            public StorySlotDef(string name, StoryTagDef[] tags)
            {
                Name = name;
                Tags = tags;
            }
        }

        internal struct StoryEvaluation
        {
            public string VerdictTitle;
            public string VerdictDetail;
            public float QualityBonus;       // -0.04 .. +0.14 applied in CalcReview
            public float LaunchHypeBonus;    // 0 .. +28 applied on launch
            public float SalesBuzzMult;      // 1.00 .. 1.18 for 4 weeks on launch
            public int ControversyLevel;     // 0=None, 1=Mild Debate, 2=High Controversy / Wild Mashup
            public int HarmonyLevel;         // 0=Neutral, 1=Good Fit, 2=Masterpiece Synergy
            public int TechAheadCount;       // Count of ★ tags unlocked ahead of era via player R&D
            public bool IsPureGameplay;
            public int IpPreLaunchEstimate;  // Expected IP bonus if well received
            public int DesignerCount;
            public float AverageDesignSkill;
            public float LeadDesignSkill;
            public int NarrativeDifficulty; // 0=Pure Gameplay, 1=Standard, 2=Complex, 3=Ambitious
            public float DesignerQualityBonus;
            public int CultClassicThreshold;
            public int BacklashThreshold;
        }

        internal static readonly StorySlotDef[] Slots = BuildSlots();

        private static StorySlotDef[] BuildSlots()
        {
            // Verified EngineFeatures.txt IDs:
            //   5 = Primitive 3D Vector (1984), 7 = Modern 3D Vector (1990), 11 = 3D Graphics (1996),
            //  13 = Advanced 3D (1998), 14 = Modern 3D (2001), 15 = OpenWorld 3D (2006),
            //  16 = Advanced OpenWorld 3D (2011), 17 = Modern OpenWorld 3D (2015), 19 = Real 3D (2022)
            //  27 = 32-Bit Sound (1992), 29 = Surround Sound (2003), 31 = 3D Sound 5.1 (2010)
            //  37 = Improved AI Lv1 (1988), 39 = Improved AI Lv3 (1996), 40 = Advanced AI Lv1 (2000),
            //  42 = Advanced AI Lv3 (2008), 43 = Highly Advanced AI Lv1 (2012)
            //  50 = Improved Physics Lv2 (1992), 52 = Advanced Physics Lv1 (2000), 54 = Advanced Physics Lv3 (2008)
            return new StorySlotDef[]
            {
                new StorySlotDef("世界观", new StoryTagDef[]
                {
                    new StoryTagDef("现代都市", 1976, -1, "modern"),
                    new StoryTagDef("中世纪王国", 1976, -1, "fantasy"),
                    new StoryTagDef("奇幻大陆", 1976, -1, "fantasy"),
                    new StoryTagDef("冷战谍战", 1976, -1, "historical"),
                    new StoryTagDef("西部荒野", 1976, -1, "historical"),
                    new StoryTagDef("江湖武林", 1976, -1, "wuxia"),
                    new StoryTagDef("星际殖民地", 1986, 5, "scifi"),
                    new StoryTagDef("近未来东京", 1991, 7, "scifi"),
                    new StoryTagDef("蒸汽朋克帝国", 1992, 7, "fantasy"),
                    new StoryTagDef("维多利亚哥特", 1993, 27, "dark"),
                    new StoryTagDef("赛博朋克都市", 1998, 11, "scifi"),
                    new StoryTagDef("深海科研基地", 1998, 50, "dark"),
                    new StoryTagDef("克苏鲁雾都", 1999, 13, "dark"),
                    new StoryTagDef("架空东方仙侠", 1995, -1, "wuxia"),
                    new StoryTagDef("末日废土世界", 2004, 14, "dark"),
                    new StoryTagDef("魔法学院都市", 2002, -1, "fantasy"),
                    new StoryTagDef("极地孤立前哨", 2005, 29, "dark"),
                    new StoryTagDef("巨型轨道空间站", 2006, 52, "scifi"),
                    new StoryTagDef("意识虚拟网络", 2012, 42, "scifi"),
                    new StoryTagDef("多元宇宙裂隙", 2018, 17, "meta")
                }),
                new StorySlotDef("主角身份", new StoryTagDef[]
                {
                    new StoryTagDef("落魄侦探", 1976, -1, "modern"),
                    new StoryTagDef("退伍老兵", 1976, -1, "modern"),
                    new StoryTagDef("少年冒险者", 1976, -1, "fantasy"),
                    new StoryTagDef("隐世侠客", 1976, -1, "wuxia"),
                    new StoryTagDef("王牌特工", 1980, -1, "historical"),
                    new StoryTagDef("考古学者", 1984, -1, "historical"),
                    new StoryTagDef("天才科学家", 1985, -1, "scifi"),
                    new StoryTagDef("街头赛车手", 1985, -1, "modern"),
                    new StoryTagDef("雇佣兵团长", 1982, -1, "fantasy"),
                    new StoryTagDef("流亡王储", 1980, -1, "fantasy"),
                    new StoryTagDef("赏金猎人", 1986, 5, "scifi"),
                    new StoryTagDef("王牌机械师", 1990, -1, "scifi"),
                    new StoryTagDef("战地记者", 1994, -1, "modern"),
                    new StoryTagDef("天才黑客", 1998, 39, "scifi"),
                    new StoryTagDef("无名快递员", 2002, -1, "dark"),
                    new StoryTagDef("异乡旅人", 1988, -1, "fantasy"),
                    new StoryTagDef("程序员", 2004, 40, "meta"),
                    new StoryTagDef("仿生人", 2006, 40, "scifi"),
                    new StoryTagDef("失忆实验体", 2008, 29, "dark"),
                    new StoryTagDef("独立游戏制作人", 2012, -1, "meta")
                }),
                new StorySlotDef("核心冲突", new StoryTagDef[]
                {
                    new StoryTagDef("寻找失踪亲人", 1976, -1, "modern"),
                    new StoryTagDef("复仇之路", 1976, -1, "dark"),
                    new StoryTagDef("破解古老谜题", 1976, -1, "historical"),
                    new StoryTagDef("寻找传说宝藏", 1980, -1, "fantasy"),
                    new StoryTagDef("拯救濒危世界", 1984, -1, "fantasy"),
                    new StoryTagDef("洗刷冤屈证明清白", 1985, -1, "modern"),
                    new StoryTagDef("阻止帝国侵略", 1982, -1, "historical"),
                    new StoryTagDef("揭开巨企阴谋", 1992, 37, "scifi"),
                    new StoryTagDef("逃离封闭禁区", 1994, 50, "dark"),
                    new StoryTagDef("残酷生存竞赛", 1997, 11, "dark"),
                    new StoryTagDef("平息阵营内战", 1996, 39, "fantasy"),
                    new StoryTagDef("对抗神秘瘟疫", 2000, -1, "dark"),
                    new StoryTagDef("追查连环真相", 1995, -1, "modern"),
                    new StoryTagDef("守护濒危文明", 2001, 14, "scifi"),
                    new StoryTagDef("打破阶层枷锁", 2004, -1, "modern"),
                    new StoryTagDef("改写历史宿命", 2006, 40, "fantasy"),
                    new StoryTagDef("阻止AI失控叛乱", 2008, 40, "scifi"),
                    new StoryTagDef("拯救衰败的老牌IP", 2010, -1, "meta"),
                    new StoryTagDef("寻回失落的人类记忆", 2012, 42, "scifi"),
                    new StoryTagDef("跨越次元重返故乡", 2016, 43, "meta")
                }),
                new StorySlotDef("叙事结构", new StoryTagDef[]
                {
                    new StoryTagDef("线性叙事", 1976, -1, "modern"),
                    new StoryTagDef("无剧情纯玩法", 1976, -1, "pure"),
                    new StoryTagDef("章节式剧集", 1978, -1, "modern"),
                    new StoryTagDef("多结局分支", 1990, 37, "fantasy"),
                    new StoryTagDef("单人内心独白", 1990, -1, "dark"),
                    new StoryTagDef("箱庭关卡探索", 1994, 11, "fantasy"),
                    new StoryTagDef("倒叙悬疑拼图", 1996, 27, "modern"),
                    new StoryTagDef("碎片化魂系叙事", 2000, 13, "dark"),
                    new StoryTagDef("多主角群像剧", 2001, 39, "historical"),
                    new StoryTagDef("双线时空并行", 2004, 40, "scifi"),
                    new StoryTagDef("无缝开放世界", 2009, 15, "fantasy"),
                    new StoryTagDef("沉浸式模拟沙盒", 2006, 52, "scifi"),
                    new StoryTagDef("伪纪录片档案", 2008, 29, "dark"),
                    new StoryTagDef("环状多周目真结局", 2010, 42, "meta"),
                    new StoryTagDef("实时动态因果网", 2013, 16, "scifi"),
                    new StoryTagDef("纯环境无台词叙事", 2011, 31, "dark"),
                    new StoryTagDef("时间循环悖论", 2014, 42, "scifi"),
                    new StoryTagDef("打破第四面墙元叙事", 2015, 43, "meta"),
                    new StoryTagDef("实时全局演算世界", 2018, 17, "scifi"),
                    new StoryTagDef("玩家共创演化编年史", 2022, 19, "meta")
                }),
                new StorySlotDef("结局基调", new StoryTagDef[]
                {
                    new StoryTagDef("热血胜利", 1976, -1, "modern"),
                    new StoryTagDef("悲壮牺牲", 1976, -1, "dark"),
                    new StoryTagDef("苦尽甘来", 1976, -1, "modern"),
                    new StoryTagDef("幽默收场", 1976, -1, "modern"),
                    new StoryTagDef("史诗凯旋", 1980, -1, "fantasy"),
                    new StoryTagDef("开放留白", 1986, -1, "dark"),
                    new StoryTagDef("反转真相", 1990, -1, "modern"),
                    new StoryTagDef("未完待续", 1993, -1, "modern"),
                    new StoryTagDef("悬疑暗涌", 1994, -1, "dark"),
                    new StoryTagDef("温情治愈", 1996, -1, "modern"),
                    new StoryTagDef("个人和解", 1999, -1, "modern"),
                    new StoryTagDef("宿命轮回", 2001, -1, "fantasy"),
                    new StoryTagDef("双雄落幕", 2002, -1, "wuxia"),
                    new StoryTagDef("自我救赎", 2003, -1, "dark"),
                    new StoryTagDef("荒诞讽刺", 2005, -1, "meta"),
                    new StoryTagDef("虚无沉默", 2006, -1, "dark"),
                    new StoryTagDef("细思极恐", 2008, -1, "dark"),
                    new StoryTagDef("全社会变革", 2010, -1, "scifi"),
                    new StoryTagDef("文明新生", 2012, -1, "scifi"),
                    new StoryTagDef("破晓微光", 2014, -1, "fantasy")
                })
            };
        }

        // True if calendar year reached OR player has genuinely researched the mapped EngineFeature!
        internal static bool IsTagUnlocked(mainScript mS, int slotIdx, int tagIdx, out bool isTechAhead)
        {
            isTechAhead = false;
            if (slotIdx < 0 || slotIdx >= Slots.Length) return false;
            var slot = Slots[slotIdx];
            if (tagIdx < 0 || tagIdx >= slot.Tags.Length) return false;

            var tag = slot.Tags[tagIdx];
            int year = (mS != null && mS.year > 1970) ? mS.year : 1976;
            if (year >= tag.UnlockYear) return true;

            if (tag.FeatureId >= 0 && IsPlayerFeatureResearched(mS, tag.FeatureId))
            {
                isTechAhead = true;
                return true;
            }
            return false;
        }

        internal static bool IsPlayerFeatureResearched(mainScript mS, int featureId)
        {
            try
            {
                if (mS == null || mS.eF_ == null || featureId < 0) return false;
                var ef = mS.eF_;
                if (ef.engineFeatures_UNLOCK == null || featureId >= ef.engineFeatures_UNLOCK.Length) return false;
                if (!ef.engineFeatures_UNLOCK[featureId]) return false;
                if (ef.engineFeatures_RES_POINTS_LEFT != null && featureId < ef.engineFeatures_RES_POINTS_LEFT.Length)
                    return ef.engineFeatures_RES_POINTS_LEFT[featureId] <= 0.001f;
                return true;
            }
            catch { return false; }
        }

        internal static string GetFeatureHintName(mainScript mS, int featureId)
        {
            if (featureId < 0 || mS == null || mS.eF_ == null) return "";
            try
            {
                var ef = mS.eF_;
                if (ef.engineFeatures_NAME_CH != null && featureId < ef.engineFeatures_NAME_CH.Length && !string.IsNullOrEmpty(ef.engineFeatures_NAME_CH[featureId]))
                    return ef.engineFeatures_NAME_CH[featureId];
                if (ef.engineFeatures_NAME_EN != null && featureId < ef.engineFeatures_NAME_EN.Length && !string.IsNullOrEmpty(ef.engineFeatures_NAME_EN[featureId]))
                    return ef.engineFeatures_NAME_EN[featureId];
            }
            catch { }
            return "引擎特性#" + featureId;
        }

        internal static List<gameScript> GetPlayerGames(mainScript mS, bool inDevOnly)
        {
            var list = new List<gameScript>();
            if (mS == null || mS.games_ == null || mS.games_.arrayGamesScripts == null) return list;
            var arr = mS.games_.arrayGamesScripts;
            for (int i = 0; i < arr.Length; i++)
            {
                var g = arr[i];
                if (g == null || g.typ_contractGame) continue;
                if (g.developerID != mS.myID && g.ownerID != mS.myID) continue;
                if (inDevOnly)
                {
                    if (g.inDevelopment) list.Add(g);
                }
                else
                {
                    if (!g.inDevelopment && g.reviewTotal > 0) list.Add(g);
                }
            }
            if (!inDevOnly)
            {
                list.Sort(delegate(gameScript a, gameScript b)
                {
                    int c = b.date_year.CompareTo(a.date_year);
                    return c != 0 ? c : b.date_month.CompareTo(a.date_month);
                });
            }
            return list;
        }

        // Find predecessor story if this game is a sequel / spinoff / remaster of an existing IP!
        internal static GameStoryRecord FindPredecessorStory(mainScript mS, gameScript g)
        {
            if (mS == null || g == null) return null;
            if (!g.typ_nachfolger && !g.typ_remaster && !g.typ_spinoff) return null;

            int rootIp = g.mainIP != -1 ? g.mainIP : g.myID;
            if (g.script_mainIP != null)
            {
                GameStoryRecord direct;
                if (WorldState.Stories.TryGetValue(g.script_mainIP.myID, out direct) && direct.GameId != g.myID)
                    return direct;
            }
            if (mS.games_ != null && mS.games_.arrayGamesScripts != null)
            {
                var arr = mS.games_.arrayGamesScripts;
                GameStoryRecord best = null;
                int bestYear = -1;
                for (int i = 0; i < arr.Length; i++)
                {
                    var other = arr[i];
                    if (other == null || other.myID == g.myID || other.inDevelopment) continue;
                    int otherIp = other.mainIP != -1 ? other.mainIP : other.myID;
                    if (otherIp != rootIp) continue;
                    GameStoryRecord rec;
                    if (WorldState.Stories.TryGetValue(other.myID, out rec) && other.date_year >= bestYear)
                    {
                        best = rec;
                        bestYear = other.date_year;
                    }
                }
                return best;
            }
            return null;
        }

        internal static string BuildSynopsis(mainScript mS, gameScript g, int[] indices)
        {
            if (indices == null || indices.Length < 5) return "";
            int s0 = Mathf.Clamp(indices[0], 0, Slots[0].Tags.Length - 1);
            int s1 = Mathf.Clamp(indices[1], 0, Slots[1].Tags.Length - 1);
            int s2 = Mathf.Clamp(indices[2], 0, Slots[2].Tags.Length - 1);
            int s3 = Mathf.Clamp(indices[3], 0, Slots[3].Tags.Length - 1);
            int s4 = Mathf.Clamp(indices[4], 0, Slots[4].Tags.Length - 1);

            string w = Slots[0].Tags[s0].Label;
            string h = Slots[1].Tags[s1].Label;
            string c = Slots[2].Tags[s2].Label;
            string st = Slots[3].Tags[s3].Label;
            string e = Slots[4].Tags[s4].Label;

            string prefix = "";
            var pred = FindPredecessorStory(mS, g);
            if (pred != null)
            {
                if (g.typ_remaster)
                    prefix = "【经典重制】重塑原作《" + pred.GameName + "》的叙事舞台：";
                else
                    prefix = "【系列延续】承接前作《" + pred.GameName + "》的世界余波：";
            }

            // Pure gameplay guard: don't force an awkward ending tone when player picks "无剧情纯玩法"!
            if (s3 == 1) // "无剧情纯玩法"
            {
                return prefix + "本作以「" + w + "」为美术舞台，摒弃冗长过场剧情，将全部制作重心倾注于纯正核心玩法与操作反馈（背景仅以「" + h + " · " + c + "」作极简氛围点缀）。";
            }

            int seed = Math.Abs((g != null ? g.myID : 17) + s0 * 31 + s1 * 17 + s2 * 13 + s3 * 7 + s4 * 3);
            int tpl = seed % 8;

            // Theme-flavored template bias
            string wg = Slots[0].Tags[s0].ThemeGroup;
            if (wg == "dark" && tpl % 2 == 0) tpl = 2;
            else if (wg == "wuxia" && tpl % 2 == 0) tpl = 4;
            else if (wg == "scifi" && tpl % 2 == 1) tpl = 5;

            string core;
            switch (tpl)
            {
                case 0:
                    core = "故事发生在" + w + "，一名" + h + "为了「" + c + "」踏上未知征途。作品以" + st + "层层推进，最终迎来「" + e + "」的难忘落幕。";
                    break;
                case 1:
                    core = "在暗流涌动的" + w + "之中，身负宿命的" + h + "被迫卷入「" + c + "」的漩涡；依托" + st + "的叙事节奏，将玩家一步步推向「" + e + "」。";
                    break;
                case 2:
                    core = "阴影笼罩着" + w + "。作为孤身入局的" + h + "，唯一的目标便是「" + c + "」。冷峻克制的" + st + "步步紧逼，直至揭晓「" + e + "」的终章。";
                    break;
                case 3:
                    core = "聚焦于" + w + "的风云变幻，玩家将化身" + h + "，围绕「" + c + "」做出一连串关键抉择。整部作品采用" + st + "，最终收束于「" + e + "」。";
                    break;
                case 4:
                    core = "风云际会的" + w + "里，" + h + "仗义行道，誓要「" + c + "」。作品借" + st + "铺陈恩怨情仇，终局定格在荡气回肠的「" + e + "」。";
                    break;
                case 5:
                    core = "立足于高度异化的" + w + "，边缘人物" + h + "直面「" + c + "」的终极考验；借助" + st + "构建沉浸交互体验，在「" + e + "」中留下深刻余韵。";
                    break;
                case 6:
                    core = "一段始于" + w + "的传奇：" + h + "因「" + c + "」被迫打破平静生活。游戏大胆采用" + st + "讲故事，并以极富张力的「" + e + "」画下句点。";
                    break;
                default:
                    core = "以" + w + "为画卷，描绘" + h + "为「" + c + "」孤注一掷的冒险史诗。透过" + st + "的精巧编排，引领玩家见证「" + e + "」。";
                    break;
            }
            return prefix + core;
        }

        private static void ReadDesignerSkills(mainScript mS, ref StoryEvaluation ev)
        {
            // The vanilla personnel cache contains the local studio's employed Character objects.
            // Applicants are stored separately, and multiplayer does not instantiate remote staff here.
            var employees = mS != null ? mS.arrayCharactersScripts : null;
            if (employees == null) return;

            float totalSkill = 0f;
            for (int i = 0; i < employees.Length; i++)
            {
                var employee = employees[i];
                if (employee == null || employee.mS_ != mS || employee.myID <= 0 || employee.beruf != 0) continue;

                float skill = employee.s_gamedesign;
                if (float.IsNaN(skill) || float.IsInfinity(skill)) continue;
                skill = Mathf.Clamp(skill, 0f, 100f);
                totalSkill += skill;
                ev.DesignerCount++;
                ev.LeadDesignSkill = Mathf.Max(ev.LeadDesignSkill, skill);
            }

            if (ev.DesignerCount > 0)
                ev.AverageDesignSkill = totalSkill / ev.DesignerCount;
        }

        private static int GetNarrativeDifficulty(int structure, int controversy, int techAheadCount)
        {
            if (controversy >= 2 || structure >= 13 || techAheadCount >= 2) return 3;
            if (structure == 3 || structure >= 6 || techAheadCount == 1) return 2;
            return 1;
        }

        private static void ApplyDesignerSkills(ref StoryEvaluation ev)
        {
            if (ev.DesignerCount == 0) return;

            float designSkill = ev.AverageDesignSkill * 0.65f + ev.LeadDesignSkill * 0.35f;
            float execution = (designSkill - 50f) / 50f;
            float qualityAdjustment = execution * ev.NarrativeDifficulty *
                (execution >= 0f ? 0.016f : 0.009f);
            float baseQuality = ev.QualityBonus;
            ev.QualityBonus = Mathf.Clamp(baseQuality + qualityAdjustment, -0.04f, 0.14f);
            ev.DesignerQualityBonus = ev.QualityBonus - baseQuality;

            if (ev.ControversyLevel >= 2)
            {
                int thresholdShift = Mathf.RoundToInt(execution * 5f);
                ev.CultClassicThreshold -= thresholdShift;
                ev.BacklashThreshold -= thresholdShift;
            }
            else if (ev.NarrativeDifficulty >= 2 && designSkill < 40f)
            {
                // A difficult but noncontroversial script can fall flat. This never grants a viral sales boost.
                ev.BacklashThreshold = Mathf.RoundToInt(55f + (40f - designSkill) * 0.25f
                    + (ev.NarrativeDifficulty == 3 ? 4f : 0f));
            }
        }

        // Evaluates real, balanced gameplay impact of the 5-tag combination + tech-ahead status!
        internal static StoryEvaluation Evaluate(mainScript mS, gameScript g, int[] indices)
        {
            var ev = new StoryEvaluation
            {
                VerdictTitle = "稳健叙事架构",
                VerdictDetail = "结构均衡，能为评测与玩家社区提供清晰的主题识别度。",
                QualityBonus = 0.015f,
                LaunchHypeBonus = 4f,
                SalesBuzzMult = 1.00f,
                ControversyLevel = 0,
                HarmonyLevel = 0,
                TechAheadCount = 0,
                IsPureGameplay = false,
                IpPreLaunchEstimate = 6,
                CultClassicThreshold = DefaultCultClassicThreshold,
                BacklashThreshold = DefaultBacklashThreshold
            };

            if (indices == null || indices.Length < 5) return ev;
            ReadDesignerSkills(mS, ref ev);
            int s0 = Mathf.Clamp(indices[0], 0, Slots[0].Tags.Length - 1);
            int s1 = Mathf.Clamp(indices[1], 0, Slots[1].Tags.Length - 1);
            int s2 = Mathf.Clamp(indices[2], 0, Slots[2].Tags.Length - 1);
            int s3 = Mathf.Clamp(indices[3], 0, Slots[3].Tags.Length - 1);
            int s4 = Mathf.Clamp(indices[4], 0, Slots[4].Tags.Length - 1);

            var t0 = Slots[0].Tags[s0];
            var t1 = Slots[1].Tags[s1];
            var t2 = Slots[2].Tags[s2];
            var t3 = Slots[3].Tags[s3];
            var t4 = Slots[4].Tags[s4];

            // 1. Count Tech-Ahead (★) tags unlocked via early player EngineFeature research!
            int aheadCount = 0;
            for (int k = 0; k < 5; k++)
            {
                bool ahead;
                if (IsTagUnlocked(mS, k, indices[k], out ahead) && ahead)
                    aheadCount++;
            }
            ev.TechAheadCount = aheadCount;

            // 2. Pure Gameplay branch ("无剧情纯玩法")
            if (s3 == 1)
            {
                ev.IsPureGameplay = true;
                ev.HarmonyLevel = 1;
                ev.QualityBonus = 0.035f + Math.Min(0.03f, aheadCount * 0.02f);
                ev.LaunchHypeBonus = 4f + aheadCount * 5f;
                ev.IpPreLaunchEstimate = 8;
                ev.VerdictTitle = aheadCount > 0 ? "纯玩法先驱（★ 技术驱动）" : "纯正玩法至上";
                ev.VerdictDetail = "摒弃冗长剧情，专注核心手感与玩法打磨：品质上限 +" + Mathf.RoundToInt(ev.QualityBonus * 100f) + "%，零剧情争议风险！";
                return ev;
            }

            // 3. Measure Theme Harmony across Setting / Protagonist / Conflict / Structure / Tone
            int themeMatches = 0;
            if (t0.ThemeGroup == t1.ThemeGroup) themeMatches++;
            if (t0.ThemeGroup == t2.ThemeGroup) themeMatches++;
            if (t1.ThemeGroup == t2.ThemeGroup) themeMatches++;
            if (t0.ThemeGroup == t3.ThemeGroup || t2.ThemeGroup == t3.ThemeGroup) themeMatches++;
            if (t0.ThemeGroup == t4.ThemeGroup || t3.ThemeGroup == t4.ThemeGroup) themeMatches++;

            // 4. Detect Bold Mashup / Narrative Controversy Patterns!
            bool ancientSetting = (s0 == 1 || s0 == 2 || s0 == 5 || s0 == 13); // Medieval / Fantasy / Wuxia / Xianxia
            bool highTechHeroOrConflict = (s1 == 13 || s1 == 16 || s1 == 17 || s2 == 16); // Hacker / Programmer / Android / AI Rebellion
            bool wildMashup = ancientSetting && highTechHeroOrConflict;

            bool plotKillControversy = (s4 == 1 && (s3 == 3 || s3 == 6 || s3 == 17 || s2 == 0 || s2 == 1)) // 悲壮牺牲 + 反转/分支/寻亲复仇
                                    || (s4 == 6 && s2 == 1); // 反转真相 + 复仇
            bool pretentiousDebate = (s4 == 15 || s4 == 16 || s4 == 14) // 虚无沉默 / 细思极恐 / 荒诞讽刺
                                  && (s3 == 3 || s3 == 7 || s3 == 13 || s3 == 17); // 多结局/碎片化/多周目/元叙事
            bool cliffhangerHeat = (s4 == 7); // 未完待续

            int controversy = 0;
            string controversyReason = "";
            if (wildMashup)
            {
                controversy = 2;
                controversyReason = "古今科幻跨界混搭（极高话题争议：好评封神破格，差评被批设定割裂）";
            }
            else if (pretentiousDebate)
            {
                controversy = 2;
                controversyReason = "先锋争议叙事（易引发「神作 vs 故弄玄虚」两极论战，首月自带热度与销量冲高）";
            }
            else if (plotKillControversy)
            {
                controversy = 2;
                controversyReason = "高风险悲剧/强反转（极易引爆「神转折 vs 剧情杀」社区大讨论）";
            }
            else if (cliffhangerHeat)
            {
                controversy = 1;
                controversyReason = "「未完待续」留钩结局（推高续作期待度，但若品质欠佳易被吐槽断章）";
            }

            ev.ControversyLevel = controversy;
            ev.NarrativeDifficulty = GetNarrativeDifficulty(s3, controversy, aheadCount);

            // 5. Sequel continuity bonus
            bool hasPredecessor = FindPredecessorStory(mS, g) != null;

            // 6. Compute balanced Quality / Hype / Sales Buzz / IP Impact
            float qBonus = 0.015f;
            float hype = 4f;
            float buzzMult = 1.00f;
            int ipEst = 8;

            if (themeMatches >= 3)
            {
                ev.HarmonyLevel = 2;
                qBonus += 0.045f; // classic masterpiece synergy!
                hype += 6f;
                ipEst += 14;
            }
            else if (themeMatches >= 1)
            {
                ev.HarmonyLevel = 1;
                qBonus += 0.025f;
                hype += 3f;
                ipEst += 8;
            }

            if (aheadCount > 0)
            {
                qBonus += Math.Min(0.055f, aheadCount * 0.03f);
                hype += Math.Min(14f, aheadCount * 7f);
                ipEst += aheadCount * 6;
            }

            if (hasPredecessor)
            {
                qBonus += 0.015f;
                hype += 5f;
                ipEst += 6;
            }

            if (controversy >= 2)
            {
                // High-risk, high-buzz narrative!
                hype += 16f;
                buzzMult = wildMashup ? 1.16f : 1.13f;
                // Slight execution risk on review floor unless harmony/tech compensates
                if (wildMashup && aheadCount == 0) qBonus -= 0.015f;
            }
            else if (controversy == 1)
            {
                hype += 9f;
                buzzMult = 1.07f;
            }

            ev.QualityBonus = Mathf.Clamp(qBonus, -0.02f, 0.10f);
            if (ev.ControversyLevel < 2) ev.BacklashThreshold = 0;
            ApplyDesignerSkills(ref ev);
            ev.LaunchHypeBonus = Mathf.Clamp(hype, 0f, 28f);
            ev.SalesBuzzMult = buzzMult;
            ev.IpPreLaunchEstimate = ipEst;

            // Craft clear, human-readable verdict title & detail
            if (controversy >= 2)
            {
                ev.VerdictTitle = wildMashup ? "破格跨界混搭（高争议 / 高流量）" : "高话题争议剧情（高风险 / 高爆发）";
                ev.VerdictDetail = controversyReason + " · 发售热度 +" + Mathf.RoundToInt(ev.LaunchHypeBonus)
                    + "，首月周销量 +" + Mathf.RoundToInt((ev.SalesBuzzMult - 1f) * 100f) + "%；评分≥"
                    + ev.CultClassicThreshold + " 封神，评分<" + ev.BacklashThreshold + " 遭口碑反噬！";
            }
            else if (aheadCount > 0 && ev.HarmonyLevel >= 1)
            {
                ev.VerdictTitle = "时代先驱杰作（★ 科技领先 + 高度契合）";
                ev.VerdictDetail = "依托领先时代的研发技术解锁 " + aheadCount + " 项前沿叙事标签！品质上限 +"
                    + Mathf.RoundToInt(ev.QualityBonus * 100f) + "%，发售热度 +" + Mathf.RoundToInt(ev.LaunchHypeBonus)
                    + "，IP 声望预计 +" + ev.IpPreLaunchEstimate + "。";
            }
            else if (ev.HarmonyLevel >= 2)
            {
                ev.VerdictTitle = "经典黄金叙事（高度契合）";
                ev.VerdictDetail = "世界观、主角与核心冲突严丝合缝！品质上限 +"
                    + Mathf.RoundToInt(ev.QualityBonus * 100f) + "%，发售热度 +" + Mathf.RoundToInt(ev.LaunchHypeBonus)
                    + "，发售 IP 声望预计 +" + ev.IpPreLaunchEstimate + (hasPredecessor ? "（含系列传承加成）" : "") + "。";
            }
            else if (aheadCount > 0)
            {
                ev.VerdictTitle = "前沿实验叙事（★ 科技领先解锁）";
                ev.VerdictDetail = "抢先启用 " + aheadCount + " 项超前时代标签，品质上限 +"
                    + Mathf.RoundToInt(ev.QualityBonus * 100f) + "%，发售热度 +" + Mathf.RoundToInt(ev.LaunchHypeBonus) + "。";
            }
            else if (controversy == 1)
            {
                ev.VerdictTitle = "悬念留钩叙事（轻度话题）";
                ev.VerdictDetail = controversyReason + " · 品质上限 +" + Mathf.RoundToInt(ev.QualityBonus * 100f)
                    + "%，首月话题销量 +" + Mathf.RoundToInt((ev.SalesBuzzMult - 1f) * 100f) + "%。";
            }
            else
            {
                ev.VerdictTitle = ev.HarmonyLevel >= 1 ? "扎实商业叙事（良好契合）" : "自由创意组合";
                ev.VerdictDetail = "品质上限 +" + Mathf.RoundToInt(ev.QualityBonus * 100f)
                    + "%，发售热度 +" + Mathf.RoundToInt(ev.LaunchHypeBonus)
                    + "，发售 IP 声望预计 +" + ev.IpPreLaunchEstimate + (hasPredecessor ? "（含系列传承加成）" : "") + "。";
            }

            return ev;
        }

        internal static bool SaveStoryForGame(mainScript mS, gameScript g, int[] indices, out string message)
        {
            message = "";
            if (mS == null || g == null || !g.inDevelopment) { message = "请先选择一款开发中的游戏。"; return false; }
            if (indices == null || indices.Length < 5) { message = "剧情槽位数据不完整。"; return false; }

            // Verify every selected tag is genuinely unlocked
            for (int k = 0; k < 5; k++)
            {
                bool ahead;
                if (!IsTagUnlocked(mS, k, indices[k], out ahead))
                {
                    message = "槽位【" + Slots[k].Name + "】所选标签尚未解锁（需达到对应年份或提前研发对应引擎特性）。";
                    return false;
                }
            }

            var eval = Evaluate(mS, g, indices);
            string synopsis = BuildSynopsis(mS, g, indices);
            string tagSummary = Slots[0].Tags[indices[0]].Label + " / "
                + Slots[1].Tags[indices[1]].Label + " / "
                + Slots[2].Tags[indices[2]].Label + " / "
                + (indices[3] == 1 ? Slots[3].Tags[indices[3]].Label : (Slots[3].Tags[indices[3]].Label + " / " + Slots[4].Tags[indices[4]].Label));

            var rec = new GameStoryRecord
            {
                GameId = g.myID,
                GameName = g.GetNameSimple(),
                YearCreated = mS.year,
                Slot0 = indices[0],
                Slot1 = indices[1],
                Slot2 = indices[2],
                Slot3 = indices[3],
                Slot4 = indices[4],
                TagSummary = tagSummary,
                Synopsis = synopsis,
                VerdictTitle = eval.VerdictTitle,
                QualityBonus = eval.QualityBonus,
                LaunchHypeBonus = eval.LaunchHypeBonus,
                SalesBuzzMult = eval.SalesBuzzMult,
                ControversyLevel = eval.ControversyLevel,
                HarmonyLevel = eval.HarmonyLevel,
                TechAheadCount = eval.TechAheadCount,
                IsPureGameplay = eval.IsPureGameplay,
                IpPreLaunchEstimate = eval.IpPreLaunchEstimate,
                CultClassicThreshold = eval.CultClassicThreshold,
                BacklashThreshold = eval.BacklashThreshold,
                LaunchEvaluated = false
            };

            WorldState.Stories[g.myID] = rec;
            message = "已保存剧情设定。";
            return true;
        }

        // Hooked in Prefix_GameCalcReview: applies real narrative craftsmanship / tech-ahead quality modifier!
        internal static float GetStoryQualityBonus(gameScript g)
        {
            if (g == null || (SiliconEraWorldPlugin.CfgEnableGameStory != null && !SiliconEraWorldPlugin.CfgEnableGameStory.Value))
                return 0f;
            GameStoryRecord rec;
            if (!WorldState.Stories.TryGetValue(g.myID, out rec)) return 0f;
            return rec.QualityBonus;
        }

        // Hooked in Prefix_GameSellGame: applies 4-week viral launch controversy/buzz multiplier!
        internal static float GetActiveStorySalesMultiplier(int gameId)
        {
            if (SiliconEraWorldPlugin.CfgEnableGameStory != null && !SiliconEraWorldPlugin.CfgEnableGameStory.Value)
                return 1f;
            for (int i = 0; i < WorldState.StoryBuzzes.Count; i++)
            {
                var b = WorldState.StoryBuzzes[i];
                if (b.GameId == gameId && b.WeeksLeft > 0)
                    return b.SalesMultiplier;
            }
            return 1f;
        }

        internal static void TickWeekly(mainScript mS)
        {
            for (int i = WorldState.StoryBuzzes.Count - 1; i >= 0; i--)
            {
                WorldState.StoryBuzzes[i].WeeksLeft--;
                if (WorldState.StoryBuzzes[i].WeeksLeft <= 0)
                    WorldState.StoryBuzzes.RemoveAt(i);
            }
        }

        // Hooked in Postfix_GameSetOnMarket: resolves launch hype, IP prestige, controversy backlash vs cult-classic surge, & community threads!
        internal static void OnGameReleased(mainScript mS, gameScript g)
        {
            if (mS == null || g == null) return;
            if (SiliconEraWorldPlugin.CfgEnableGameStory != null && !SiliconEraWorldPlugin.CfgEnableGameStory.Value) return;

            GameStoryRecord rec;
            if (!WorldState.Stories.TryGetValue(g.myID, out rec)) return;
            if (rec.LaunchEvaluated) return;
            rec.LaunchEvaluated = true;
            rec.GameName = g.GetNameSimple();
            rec.ReleaseYear = g.date_year > 1970 ? g.date_year : mS.year;
            rec.ReleaseScore = g.reviewTotal;

            // 1. Apply Launch Hype
            if (rec.LaunchHypeBonus > 0.5f)
                g.AddHype(rec.LaunchHypeBonus);

            // 2. Register 4-week viral topic sales multiplier for controversial/buzz titles
            if (rec.SalesBuzzMult > 1.01f)
            {
                WorldState.StoryBuzzes.Add(new StoryBuzzRecord
                {
                    GameId = g.myID,
                    GameName = rec.GameName,
                    WeeksLeft = 4,
                    SalesMultiplier = rec.SalesBuzzMult
                });
            }

            // 3. Post-Launch Reputation Verdict (IP Prestige + Fans + Community Debate!)
            int score = g.reviewTotal;
            int totalFans = mS.genres_ != null ? mS.genres_.GetAmountFans() : 0;
            gameScript ipRoot = (g.mainIP != -1 && g.script_mainIP != null) ? g.script_mainIP : g;

            if (rec.ControversyLevel >= 2)
            {
                // Older records do not carry a designer snapshot and retain their original thresholds.
                int cultClassicThreshold = rec.CultClassicThreshold > 0 ? rec.CultClassicThreshold : DefaultCultClassicThreshold;
                int backlashThreshold = rec.BacklashThreshold > 0 ? rec.BacklashThreshold : DefaultBacklashThreshold;
                if (score >= cultClassicThreshold)
                {
                    // CULT CLASSIC / MASTERPIECE TWIST!
                    float ipGain = 22f + rec.TechAheadCount * 5f;
                    ipRoot.ipPunkte = Mathf.Clamp(ipRoot.ipPunkte + ipGain, 0f, 1000f);
                    int fanGain = Mathf.Clamp(Mathf.RoundToInt(totalFans * 0.025f) + 1200, 1200, 24000);
                    PatentAndIpEngine.SafeAddFans(mS, fanGain, g.maingenre);

                    rec.LaunchOutcome = "破格封神（评 " + score + "%）：大胆叙事大获成功，IP +" + Mathf.RoundToInt(ipGain) + "，粉丝 +" + fanGain.ToString("N0");
                    WorldState.AddPost(new CommunityPost
                    {
                        Year = mS.year,
                        Week = mS.week,
                        Kind = PostKind.CommunityThread,
                        Author = "剧情考据党热议",
                        Title = "【神作封神】《" + rec.GameName + "》大胆剧情引发全网通宵解析！",
                        Body = rec.Synopsis + " 发售评分高达 " + score + "%，原本充满风险的「" + rec.VerdictTitle + "」被玩家盛赞为年度最具记忆点的神级叙事（IP +" + Mathf.RoundToInt(ipGain) + "，首月话题销量 +" + Mathf.RoundToInt((rec.SalesBuzzMult - 1f) * 100f) + "%）！",
                        Sentiment = 1,
                        Upvotes = UnityEngine.Random.Range(3200, 14500)
                    });
                    WorldAlertHud.ShowToast(
                        "【剧情封神】《" + rec.GameName + "》大胆叙事引爆全网！",
                        "IP 声望 +" + Mathf.RoundToInt(ipGain) + " · 粉丝 +" + fanGain.ToString("N0") + " · 首月话题销量 +" + Mathf.RoundToInt((rec.SalesBuzzMult - 1f) * 100f) + "%",
                        4, 1);
                }
                else if (score < backlashThreshold)
                {
                    // PLOT CONTROVERSY BACKLASH ("剧情杀 / 设定割裂")!
                    float ipLoss = 16f;
                    ipRoot.ipPunkte = Mathf.Clamp(ipRoot.ipPunkte - ipLoss, 0f, 1000f);
                    int fanLoss = Mathf.Clamp(Mathf.RoundToInt(totalFans * 0.02f) + 600, 600, 16000);
                    PatentAndIpEngine.SafeAddFans(mS, -fanLoss, g.maingenre);

                    rec.LaunchOutcome = "剧情争议反噬（评 " + score + "%）：首月黑红销量 +" + Mathf.RoundToInt((rec.SalesBuzzMult - 1f) * 100f) + "%，但遭吐槽 IP -16、掉粉 -" + fanLoss.ToString("N0");
                    WorldState.AddPost(new CommunityPost
                    {
                        Year = mS.year,
                        Week = mS.week,
                        Kind = PostKind.CommunityThread,
                        Author = "玩家论坛吵翻天",
                        Title = "【剧情争议】《" + rec.GameName + "》剧情设定引发社区激烈争吵！",
                        Body = "标签「" + rec.TagSummary + "」虽然靠极高话题度推高了首月销量（+" + Mathf.RoundToInt((rec.SalesBuzzMult - 1f) * 100f) + "%），但仅 " + score + "% 的完成度未能撑起野心，大量玩家在论坛吐槽「设定割裂 / 强行反转」（IP -16，掉粉 -" + fanLoss.ToString("N0") + "）。",
                        Sentiment = -1,
                        Upvotes = UnityEngine.Random.Range(2800, 11800)
                    });
                    WorldAlertHud.ShowToast(
                        "【剧情争议反噬】《" + rec.GameName + "》引发玩家社区论战",
                        "首月黑红流量 +" + Mathf.RoundToInt((rec.SalesBuzzMult - 1f) * 100f) + "% · 但完成度不足导致 IP -16 / 掉粉 -" + fanLoss.ToString("N0"),
                        4, 3);
                }
                else
                {
                    // Mixed or polarizing reception between the two thresholds.
                    ipRoot.ipPunkte = Mathf.Clamp(ipRoot.ipPunkte + 6f, 0f, 1000f);
                    rec.LaunchOutcome = "两极分化热议（评 " + score + "%）：首月话题销量 +" + Mathf.RoundToInt((rec.SalesBuzzMult - 1f) * 100f) + "%，IP +6";
                    WorldState.AddPost(new CommunityPost
                    {
                        Year = mS.year,
                        Week = mS.week,
                        Kind = PostKind.CommunityThread,
                        Author = "核心玩家讨论区",
                        Title = "《" + rec.GameName + "》剧情口碑两极分化，热度居高不下",
                        Body = rec.Synopsis + " 综合评分 " + score + "%，喜欢的玩家直呼过瘾，反对派则认为收尾过于激进，但话题讨论量已拉动首月销量明显上涨！",
                        Sentiment = 0,
                        Upvotes = UnityEngine.Random.Range(1600, 6800)
                    });
                }
            }
            else
            {
                // Only new, explicitly marked complex scripts can fail this gate.
                // Old records have a zero threshold. Pure gameplay never risks a story penalty.
                if (!rec.IsPureGameplay && rec.BacklashThreshold > 0 && score < rec.BacklashThreshold)
                {
                    ipRoot.ipPunkte = Mathf.Clamp(ipRoot.ipPunkte - 4f, 0f, 1000f);
                    rec.LaunchOutcome = "叙事失手，玩家没能跟上剧情转折，IP 声望下降。";
                    return;
                }
                // Classic / Tech-Ahead / Pure-Gameplay story reward
                float ipGain = score >= 75 ? rec.IpPreLaunchEstimate : (rec.IpPreLaunchEstimate * 0.4f);
                if (ipGain > 1f)
                    ipRoot.ipPunkte = Mathf.Clamp(ipRoot.ipPunkte + ipGain, 0f, 1000f);
                rec.LaunchOutcome = rec.VerdictTitle + "（评 " + score + "%）：IP +" + Mathf.RoundToInt(ipGain);

                if (score >= 82 || rec.TechAheadCount > 0)
                {
                    WorldState.AddPost(new CommunityPost
                    {
                        Year = mS.year,
                        Week = mS.week,
                        Kind = PostKind.CommunityThread,
                        Author = rec.TechAheadCount > 0 ? "前沿叙事专栏" : "玩家热评精选",
                        Title = rec.TechAheadCount > 0
                            ? ("【领先时代叙事】《" + rec.GameName + "》凭超前技术拓宽游戏表达边界！")
                            : ("《" + rec.GameName + "》剧情与设定广受好评（" + score + "%）"),
                        Body = rec.Synopsis + " 玩家盛赞本作「" + rec.TagSummary + "」辨识度极强，IP 声望提升 +" + Mathf.RoundToInt(ipGain) + "！",
                        Sentiment = 1,
                        Upvotes = UnityEngine.Random.Range(1400, 7400)
                    });
                }
            }
        }

        // Helper for AiReviewEngine & WorldContextBridge: get rich formatted story block for a game!
        internal static string BuildPromptStoryBlock(mainScript mS, gameScript g, bool isZh)
        {
            if (g == null) return "";
            GameStoryRecord rec;
            if (!WorldState.Stories.TryGetValue(g.myID, out rec) || string.IsNullOrEmpty(rec.Synopsis))
                return "";

            var sb = new StringBuilder();
            if (isZh)
            {
                sb.AppendLine("【本作自定义剧情与叙事设定】");
                sb.AppendLine("叙事标签：" + rec.TagSummary);
                sb.AppendLine("剧情梗概：" + rec.Synopsis);
                sb.AppendLine("叙事评估：" + rec.VerdictTitle
                    + (rec.TechAheadCount > 0 ? ("（含 " + rec.TechAheadCount + " 项领先时代研发解锁的前沿叙事要素）") : "")
                    + (rec.ControversyLevel >= 2 ? "（具备强烈剧情争议与两极分化潜力）" : ""));
                sb.Append("（请在媒体与玩家评测中自然结合上述剧情设定，锐评其叙事契合度、转折张力、是否浪费设定或引发社区争议！）");
            }
            else
            {
                sb.AppendLine("[CUSTOM STORY & NARRATIVE DESIGN]");
                sb.AppendLine("Narrative Tags: " + rec.TagSummary);
                sb.AppendLine("Story Synopsis: " + rec.Synopsis);
                sb.AppendLine("Design Profile: " + rec.VerdictTitle
                    + (rec.TechAheadCount > 0 ? (" (" + rec.TechAheadCount + " tech-ahead-of-era narrative element(s))") : "")
                    + (rec.ControversyLevel >= 2 ? " (High narrative controversy / polarizing debate potential)" : ""));
                sb.Append("(Critique how well the gameplay and final polish deliver on this story premise, twists, or narrative controversies!)");
            }
            return sb.ToString();
        }

        // Optional seamless migration from legacy standalone GameLore.json if user upgrades from prototype
        internal static void TryImportLegacyGameLoreJsonIfPresent(string gameRoot)
        {
            try
            {
                if (string.IsNullOrEmpty(gameRoot)) return;
                string path = Path.Combine(Path.Combine(Path.Combine(gameRoot, "BepInEx"), "config"), "GameLore.json");
                if (!File.Exists(path)) return;
                string raw = File.ReadAllText(path, Encoding.UTF8);
                int p = 0;
                int imported = 0;
                while (p < raw.Length)
                {
                    int ob = raw.IndexOf('{', p);
                    if (ob < 0) break;
                    int cb = raw.IndexOf('}', ob);
                    if (cb < 0) break;
                    string obj = raw.Substring(ob, cb - ob + 1);
                    p = cb + 1;
                    int gid = ExtractJsonInt(obj, "id");
                    if (gid <= 0 || WorldState.Stories.ContainsKey(gid)) continue;
                    string gName = ExtractJsonStr(obj, "gameName");
                    string syn = ExtractJsonStr(obj, "synopsis");
                    string tags = ExtractJsonStr(obj, "tags");
                    if (string.IsNullOrEmpty(syn)) continue;
                    WorldState.Stories[gid] = new GameStoryRecord
                    {
                        GameId = gid,
                        GameName = gName,
                        Synopsis = syn,
                        TagSummary = tags.TrimEnd('/').Replace("/", " / "),
                        VerdictTitle = "导入自 GameLore 原型",
                        QualityBonus = 0.02f,
                        LaunchHypeBonus = 4f,
                        SalesBuzzMult = 1.0f,
                        IpPreLaunchEstimate = 8
                    };
                    imported++;
                }
                if (imported > 0 && SiliconEraWorldPlugin.Log != null)
                    SiliconEraWorldPlugin.Log.LogInfo("GameStoryEngine imported " + imported + " legacy GameLore.json entries.");
            }
            catch { }
        }

        private static int ExtractJsonInt(string o, string k)
        {
            int i = o.IndexOf("\"" + k + "\"", StringComparison.Ordinal);
            if (i < 0) return 0;
            int c = o.IndexOf(':', i);
            if (c < 0) return 0;
            int s = c + 1;
            while (s < o.Length && (o[s] == ' ' || o[s] == '\t')) s++;
            int e = s;
            while (e < o.Length && (char.IsDigit(o[e]) || o[e] == '-')) e++;
            int v;
            return e > s && int.TryParse(o.Substring(s, e - s), out v) ? v : 0;
        }

        private static string ExtractJsonStr(string o, string k)
        {
            int i = o.IndexOf("\"" + k + "\"", StringComparison.Ordinal);
            if (i < 0) return "";
            int c = o.IndexOf(':', i);
            if (c < 0) return "";
            int q = o.IndexOf('"', c);
            if (q < 0) return "";
            var sb = new StringBuilder();
            bool esc = false;
            for (int idx = q + 1; idx < o.Length; idx++)
            {
                char ch = o[idx];
                if (esc)
                {
                    if (ch == 'n') sb.Append('\n');
                    else sb.Append(ch);
                    esc = false;
                    continue;
                }
                if (ch == '\\') { esc = true; continue; }
                if (ch == '"') break;
                sb.Append(ch);
            }
            return sb.ToString();
        }
    }
}
