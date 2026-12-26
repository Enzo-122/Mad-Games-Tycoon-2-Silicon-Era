using System;

namespace Mgt2SiliconEraWorld
{
    internal static partial class OpinionEngine
    {
        // Keep OpinionAction empty on direct posts: their headline and body use LegacyPostText.
        internal static string LegacyThreadKey(CommunityPost post)
        {
            if (post == null) return "";
            switch (post.Author)
            {
                case "业内匿名爆料": case "全网炎上头条": return "legacy.award";
                case "剧情考据党热议": case "玩家论坛吵翻天": case "核心玩家讨论区":
                case "前沿叙事专栏": case "玩家热评精选": return "legacy.story";
                case "全球玩家社区热帖": return "legacy.launch";
            }
            string title = post.Title ?? "";
            if (title.Contains("专利侵权") || title.IndexOf("patent infringement",StringComparison.OrdinalIgnoreCase)>=0) return "legacy.patent";
            if (title.Contains("官方联动官宣") || title.IndexOf("crossover",StringComparison.OrdinalIgnoreCase)>=0) return "legacy.crossover";
            if (title.Contains("反垄断听证") || title.IndexOf("antitrust hearing",StringComparison.OrdinalIgnoreCase)>=0)
            {
                if (title.Contains("开放互通") || title.IndexOf("interoperability",StringComparison.OrdinalIgnoreCase)>=0) return "event.2.0";
                if (title.Contains("暂未回应") || title.IndexOf("stays quiet",StringComparison.OrdinalIgnoreCase)>=0) return "event.2.2";
                return "event.2.1";
            }
            if (title.Contains("评委") || title.IndexOf("award jury",StringComparison.OrdinalIgnoreCase)>=0) return "legacy.award";
            if (title.Contains("剧情") || title.Contains("叙事")) return "legacy.story";
            return "";
        }
    }
}