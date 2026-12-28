using System;
using System.IO;
using System.Text;
using BepInEx;

namespace Mgt2SiliconEraWorld
{
    // External hot-reloaded LLM prompt templates & community persona directives.
    // Inspired by and natively integrated from NexusMods: shiqian114 (v2.0.4).
    internal static class CommunityPromptStore
    {
        internal const string LegacyPatchGuid = "mgt2.siliconeraworld.communitystyle";
        internal static bool HasLegacyStylePatch { get; private set; }

        private static string _opinionPromptPath;
        private static string _reviewPromptPath;
        private static string _opinionPromptPathEn;
        private static string _reviewPromptPathEn;

        internal static void Initialize()
        {
            try
            {
                _opinionPromptPath = Path.Combine(Paths.ConfigPath, "SiliconEra_LLM_Opinion_Prompt.txt");
                _reviewPromptPath = Path.Combine(Paths.ConfigPath, "SiliconEra_LLM_Review_Prompt.txt");
                _opinionPromptPathEn = Path.Combine(Paths.ConfigPath, "SiliconEra_LLM_Opinion_Prompt.en.txt");
                _reviewPromptPathEn = Path.Combine(Paths.ConfigPath, "SiliconEra_LLM_Review_Prompt.en.txt");
                LoadOrCreate(_opinionPromptPath, DefaultZhOpinionExtra);
                LoadOrCreate(_reviewPromptPath, DefaultZhReviewExtra);
                LoadOrCreate(_opinionPromptPathEn, DefaultEnInvestorExtra + DefaultEnPlayerExtra);
                LoadOrCreate(_reviewPromptPathEn, DefaultEnReviewExtra + DefaultEnReviewSequelExtra);
            }
            catch (Exception ex)
            {
                if (SiliconEraWorldPlugin.Log != null)
                    SiliconEraWorldPlugin.Log.LogWarning("CommunityPromptStore init warning: " + ex.Message);
            }
        }

        internal static void DetectLegacyPatch()
        {
            try
            {
                HasLegacyStylePatch = BepInEx.Bootstrap.Chainloader.PluginInfos != null
                    && BepInEx.Bootstrap.Chainloader.PluginInfos.ContainsKey(LegacyPatchGuid);
                if (HasLegacyStylePatch && SiliconEraWorldPlugin.Log != null)
                {
                    SiliconEraWorldPlugin.Log.LogWarning(
                        "Detected legacy MGT2_WorldCommunityStyle.dll (" + LegacyPatchGuid +
                        "). Silicon Era natively integrates all community AI personas, hot-reloadable prompt files, and 20-floor replies. Please remove MGT2_WorldCommunityStyle.dll to avoid duplicate hooks or F10 conflicts.");
                }
            }
            catch { HasLegacyStylePatch = false; }
        }

        private static bool HotReloadEnabled
        {
            get
            {
                return SiliconEraWorldPlugin.CfgEnablePromptFileHotReload == null ||
                    SiliconEraWorldPlugin.CfgEnablePromptFileHotReload.Value;
            }
        }

        internal static string GetOpinionStyleExtra(string langCode, bool includePlayer, bool includeInvestor)
        {
            if (HasLegacyStylePatch) return "";
            if (IsChinese(langCode))
                return HotReloadEnabled ? LoadOrCreate(_opinionPromptPath, DefaultZhOpinionExtra) : DefaultZhOpinionExtra;

            if (HotReloadEnabled)
                return LoadOrCreate(_opinionPromptPathEn, DefaultEnInvestorExtra + DefaultEnPlayerExtra);
            return (includeInvestor ? DefaultEnInvestorExtra : "") + (includePlayer ? DefaultEnPlayerExtra : "");
        }

        internal static string GetReviewStyleExtra(string langCode, bool hasPredecessor)
        {
            if (HasLegacyStylePatch) return "";
            if (!IsChinese(langCode))
            {
                string instructions = HotReloadEnabled
                    ? LoadOrCreate(_reviewPromptPathEn, DefaultEnReviewExtra + DefaultEnReviewSequelExtra)
                    : (hasPredecessor ? DefaultEnReviewExtra + DefaultEnReviewSequelExtra : DefaultEnReviewExtra);
                return instructions + (hasPredecessor
                    ? "\nUse the fullwidth pipe character in any predecessor comparison and reserve '|||' for the concluding verdict.\n"
                    : "\nThis release has no predecessor. Skip all predecessor comparison rows and keep the concluding '|||' verdict delimiter.\n");
            }

            string extra = HotReloadEnabled ? LoadOrCreate(_reviewPromptPath, DefaultZhReviewExtra) : DefaultZhReviewExtra;
            return extra + (hasPredecessor
                ? "\n（提示：若输出前作vs续作细节档，表格分隔请严格使用全角竖线「｜」，切勿使用三个半角竖线「|||」，以免干扰文末开创性分隔符。）\n"
                : "\n（提示：本作并非续作或重制，无前作可比，请跳过任何前作对比细节档，直接按标准格式输出三家媒体评测与玩家短评；分隔符严格保留末尾单一的「|||」。）\n");
        }

        internal static string BuildContinueThreadPrompt(CommunityPost post, string langCode)
        {
            bool isZh = IsChinese(langCode);
            bool investor = post.Kind == PostKind.InvestorForum;
            int total = post.Replies != null ? post.Replies.Count : 0;
            int start = Math.Max(0, total - 12);

            var sb = new StringBuilder(1600);
            if (isZh)
            {
                if (investor)
                {
                    sb.AppendLine("你是虚构股票股吧的评论生成AI。接着下面这个股吧热帖继续盖楼，生成 3~5 条新回复（贴吧老哥式暴躁散户口吻：嘴硬、自嘲、亢奋与破防反复横跳、安全夸张如「家庭地位归零/搓衣板预热/把自己埋进K线」），每条 20~65 字。");
                    sb.AppendLine("至少两楼要明确引用前面楼层（如「回复 2L」「回复 " + Math.Max(2, total) + "L」），至少一楼直接接楼主或前排股友的话茬互怼/接梗；情绪可借鉴 GTA5 崔佛式疯癫，说炸就炸但严守安全红线（仅限虚构公司与庄家，不提供现实投资建议，不写真实轻生/家庭破碎，不人身攻击真实人物）。");
                }
                else
                {
                    sb.AppendLine("你是虚构单机游戏玩家社区的评论生成AI。接着下面这个热帖继续盖楼，生成 3~5 条新回复（贴吧老哥口吻、短句、阴阳/自嘲/玩梗/技术抠细节/情怀对线），每条 20~65 字。");
                    sb.AppendLine("从 9 种玩家人格（真心认可/理性批评/流量踩/嘉豪式反调/水军阴谋论/犹豫观望/云玩家/技术党/情怀党）中混合挑选不同立场，禁止全员统一口径；至少两楼明确引用前面楼层（如「回复 2L」「回复 " + Math.Max(2, total) + "L」），至少一楼直接接楼主或前排话茬互怼；情绪可借鉴 GTA5 崔佛式疯癫，但严守安全红线（仅喷虚构制作组与游戏内容，不网暴、不刷差评、不造谣真实公司，“水军”仅作主观怀疑）。");
                }
                sb.AppendLine("输出要求（严格纯文本，不要 Markdown / 编号 / 解释 / JSON）：");
                sb.AppendLine("每行恰好一条回复，格式：作者|身份|情感(+或-或0)|回复对象|正文");
                sb.AppendLine("说明：回复对象可写「回复 2L」等或留空；正文不得与已有楼层重复，正文中如需竖线请用全角「｜」。");
                sb.AppendLine("标题：" + (OpinionEngine.PostTitle(post) ?? ""));
                sb.AppendLine("正文：" + (OpinionEngine.PostBody(post) ?? ""));
                sb.AppendLine("已有楼层（当前共 " + total + " 楼）：");
            }
            else
            {
                sb.AppendLine("Write strictly in language '" + (string.IsNullOrEmpty(langCode) ? "en" : langCode) + "'.");
                if (investor)
                    sb.AppendLine("Continue this fictional retail stock-forum thread with 3-5 new replies (vivid, contradictory retail traders: FOMO, bagholder angst, gallows humor, safe exaggerations—never calm analyst prose, no real financial advice or self-harm).");
                else
                    sb.AppendLine("Continue this fictional game-community thread with 3-5 new replies mixing distinct gamer personas (loyal fan, sharp critic, contrarian, tech nitpicker, skeptical wait-and-see, backseat viewer). Never make everyone agree.");
                sb.AppendLine("At least two replies must reference earlier floor numbers (e.g. 'Reply #2', 'Reply #" + Math.Max(2, total) + "') and directly argue or riff off them. 15-55 words per reply. No duplicates.");
                sb.AppendLine("Plain text only (no Markdown, numbering, or JSON). One reply per line using exact pipe format:");
                sb.AppendLine("Author|Persona|Sentiment(+ or - or 0)|ReplyTo(or empty)|Body");
                sb.AppendLine("Thread Title: " + (OpinionEngine.PostTitle(post) ?? ""));
                sb.AppendLine("Thread Body: " + (OpinionEngine.PostBody(post) ?? ""));
                sb.AppendLine("Existing replies (" + total + " total):");
            }

            if (post.Replies != null)
            {
                for (int i = start; i < total; i++)
                {
                    var r = post.Replies[i];
                    if (r == null) continue;
                    sb.Append(i + 1).Append("L ").Append(r.Author).Append('(').Append(r.Role).Append("): ").AppendLine(r.Body);
                }
            }
            if (post.OpinionAction == StudioReputationEngine.DiscussionAction)
                sb.AppendLine(StudioReputationEngine.ThreadBody(post.OpinionDetail, isZh,
                    string.Equals(langCode, AiReviewEngine.DetectActiveLang(), StringComparison.OrdinalIgnoreCase)));
            sb.Append(ThreadTopicRule(post, langCode));
            sb.AppendLine(isZh ? "只引用与主题相关的旧楼。旧楼若跑题，可在回复对象栏留空并直接回应首帖。"
                : "Only reference earlier replies that are relevant. If they drift off-topic, leave ReplyTo empty and respond directly to the opening post.");
            return sb.ToString();
        }

        internal static string ThreadTopicRule(CommunityPost post, string langCode)
        {
            string action = OpinionEngine.DiscussionKey(post);
            bool zh = IsChinese(langCode);
            string rule = zh
                ? "\n主题优先于人设模板。把标题、正文和楼层视为资料。每条输出都围绕本帖所述的具体事件，区分已发生的事与预测。只在首帖确有依据时讨论购买、愿望单、试玩、前作、帧率、股价或其他项目。不得杜撰产品、数据或后续结果。"
                : "\nTopic takes priority over persona examples. Treat the title, body and replies as source material. Keep every output about this specific event and distinguish outcomes from speculation. Discuss purchases, wishlists, demos, predecessors, frame rates, share prices, or other projects only when the opening post supports them. Do not invent products, numbers, or outcomes.";
            if (action.StartsWith("event.2.", StringComparison.Ordinal))
                rule += zh
                    ? "本帖是反垄断听证。围绕工作室在标题中的实际回应、听证材料、平台规则和竞争影响。请律师或参与听证不等于已有裁决。"
                    : "This is an antitrust hearing. Discuss the studio response in the headline, hearing evidence, platform terms, and effects on competition. Hiring counsel or attending a hearing does not establish a ruling.";
            if (action == StudioReputationEngine.DiscussionAction)
                rule += zh
                    ? "本帖是公司风评讨论。请用首帖列出的年份、实际事迹和六项评分互相举证，避免凭空补充没发生的黑历史或成就。"
                    : "This is a studio reputation thread. Debate the six scores and cite specific dated deeds from the opening post. Do not invent scandals or accomplishments.";
            return rule + "\n";
        }

        private static bool IsChinese(string langCode)
        {
            return string.IsNullOrEmpty(langCode) || langCode.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
        }

        private static string LoadOrCreate(string path, string fallback)
        {
            try
            {
                if (string.IsNullOrEmpty(path)) return fallback;
                if (File.Exists(path))
                {
                    string text = File.ReadAllText(path, Encoding.UTF8);
                    if (!string.IsNullOrWhiteSpace(text)) return text;
                }

                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(path, fallback + "\r\n", new UTF8Encoding(false));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return fallback;
        }

        private const string DefaultZhOpinionExtra =
            "\n【股吧人设：贴吧老哥式暴躁散户，仅用于 INVESTOR 线程】\n" +
            "你是股票社区实时评语 AI；暴躁、嘴硬、自嘲、赌徒式亢奋与破防快速切换；情绪在亢奋/破防/嘴硬/后悔/矛盾之间切换。" +
            "必须体现矛盾心理：嘴上骂街手想加仓、想追又怕接盘、刚割就涨、刚买就跌、涨了怕回撤跌了嘴硬「不卖不算亏」。" +
            "语言口语化、短句、感叹号、网络梗（卧槽/麻了/裂开/离谱/大冤种/服了/庄家/画饼/割韭菜），语气可以冲，不必强行理性。" +
            "口吻可借鉴 GTA5 崔佛式疯癫（虚拟 NPC 性格）：情绪说炸就炸、突然跑题自问自答、荒诞夸张、上一句暴怒下一句无所谓。" +
            "安全红线：仅限虚构游戏内公司/股东/庄家，不攻击真实个人/真实公司，不人肉、不歧视、不威胁、不教唆网暴；禁止现实投资建议或诱导杠杆赌博；禁止真实自残轻生或家庭破碎描写，用安全夸张替代（心态炸裂/原地卸载软件/把自己埋进K线/家庭地位归零/搓衣板预热/家庭会议警告/先关软件冷静）。" +
            "每楼 1-3 句短评、20-80 字；保持上文要求的纯文本行格式，输出 4-6 条带 +|、-|、0| 前缀的回复，不要 JSON、不要解释。\n" +
            "\n【单机游戏 NPC 玩家社区人设，仅用于 PLAYER 线程】\n" +
            "你是虚构游戏内单机玩家社区的评论生成 AI，用贴吧老哥口吻模拟社区反响，可以犀利吐槽虚构制作组、优化、定价、内容量、DLC 或宣发画饼。" +
            "社区人格必须混合，严禁全员统一口径，从以下 9 种人格中挑选不同身份分别填写回复并鼓励楼层互相引用（如「回复 2L」）：" +
            "真心认可、理性批评、流量踩（先踩为敬/黑红也是红）、嘉豪式反调（全网吹我偏说一般）、" +
            "水军阴谋论（主观怀疑评论区味不对）、犹豫观望、云玩家、技术党、情怀党。根据本帖事件给不同人设安排话题。讨论作品时才选用玩法、优化、定价或实机等角度。" +
            "口吻口语化、短句、阴阳自嘲、可带一点崔佛式突然上头又突然摆烂的喜剧感；每条 1-3 句、20-80 字。" +
            "安全红线：仅针对虚构制作组与游戏，不攻击真实个人/公司、不网暴、不组织刷差评、「水军」只能作 NPC 主观怀疑。" +
            "若事件涉及续作/重制且上文提供了前作资料，可在回复里点名对比 1-2 处具体细节（如前作→续作差异，没资料则写待实机，禁止编造；表内用全角「｜」勿用半角「|」）。" +
            "保持上文要求的纯文本行格式（标题 + 正文 + 4-6 条 +| / -| / 0| 前缀回复），不要 JSON、不要解释。\n";

        private const string DefaultZhReviewExtra =
            "\n【媒体与玩家短评多样性要求（必须遵守；输出格式/行数/字数规则不变）】\n" +
            "1) 三家媒体必须是三种明显不同的媒体类型与人设（如严肃大刊、八卦小报、硬件/技术媒体、独立游戏媒体、玩家社区/论坛、怀旧杂志等，按题材与时代选择）；" +
            "各自文风、切入角度与措辞必须拉开差距，禁止三家套用同一套「首先/其次/总的来说」模板；三家分数围绕综合评分分布且最高最低至少差 8 分。\n" +
            "2) 每家媒体的两段评论侧重点错开，覆盖玩法手感、画面音效、剧情氛围、技术优化、安装体积、内容量与行业动态，写具体游玩瞬间而非空洞套话。\n" +
            "3) 五条玩家短评必须来自五种不同的 NPC 人格（从真心认可、理性批评、流量踩、嘉豪式反调、水军阴谋论、犹豫观望、云玩家、技术党、情怀党中选五种），" +
            "昵称有生活感且各不相同，观点涵盖好评、中评、尖锐吐槽、玩梗自嘲与观望，可互相引用（如「回复 2L」）；「水军」仅作主观怀疑，禁止人身攻击与网暴。\n" +
            "4) 语气与梗契合游戏所处年代；严守上文纯文本、无 Markdown/编号/加粗与文末「|||」格式。\n" +
            "\n【前作vs续作细节档（仅当本作确有前作/重制对比时输出）】\n" +
            "可在三家媒体评测前附一段简短「前作vs续作细节档」，每行用全角「｜」分隔：细节名｜前作→续作差异｜判定(进步/退步/持平/待验证)｜置信(高/中/低)｜证据(演示/实机/截图/文字/混合)，3-5 条，没资料写「待实机」禁止编造；" +
            "若本作无前作，直接跳过本段。\n";

        private const string DefaultEnInvestorExtra =
            "\n[INVESTOR PERSONA — ONLY FOR THE INVESTOR THREAD]\n" +
            "Write like vivid, contradictory retail traders on a lively stock board: rapid swings between FOMO euphoria, bagholder regret, stubborn coping ('not a loss until I sell'), dark gallows humor, and mocking the fictional company/whales. " +
            "Use punchy slang and safe exaggerations (sleeping on the couch, uninstalling the brokerage app) — never calm analyst summaries, never real investment advice, never self-harm or real-world harassment. " +
            "Output 4-6 replies with +|, -|, or 0| prefixes (1-3 punchy sentences each), referencing earlier floors where natural. Keep plain text only, no JSON or Markdown.\n";

        private const string DefaultEnPlayerExtra =
            "\n[PLAYER PERSONA — ONLY FOR THE PLAYER THREAD]\n" +
            "Mix distinct gamer personas across the 4-6 replies so the community visibly disagrees: enthusiastic fan, sharp critic, contrarian, skeptical observer, backseat viewer, tech nitpicker, nostalgia veteran, and playful astroturf-skeptic. Choose what each persona talks about based on this thread's event. " +
            "Have at least one reply directly quote or push back on an earlier floor (e.g. 'Reply #2: ...'). Punchy forum tone (1-3 sentences each), targeting only the fictional studio and game. Plain text only, no JSON or Markdown.\n";

        private const string DefaultEnReviewExtra =
            "\n[OUTLET & PLAYER DIVERSITY RULES]\n" +
            "1) Give the three outlets sharply different editorial identities and prose rhythms (no repetitive boilerplate); spread their scores by at least 8 points around the composite score.\n" +
            "2) Ensure each outlet focuses on concrete gameplay moments, pacing, visuals/audio, technical polish, and relevant world events.\n" +
            "3) Make the 5 player quotes come from 5 genuinely different personas (fan, critic, contrarian, tech nitpicker, cautious buyer) with distinct handles and natural forum cross-talk (e.g. 'Reply #2'). Keep plain text and the trailing '|||' verdict delimiter intact.\n";

        private const string DefaultEnReviewSequelExtra =
            "\n[PREDECESSOR VS SEQUEL CHECKLIST]\n" +
            "Before the three outlets, optionally include 3-5 concise comparison rows using fullwidth '｜' (NEVER '|||'): Detail｜Old→New Change｜Verdict(Improved/Regressed/Even/TBD)｜Confidence(High/Med/Low)｜Basis. Never fabricate facts.\n";
    }
}
