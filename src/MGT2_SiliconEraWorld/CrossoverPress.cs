using System.Text;

namespace Mgt2SiliconEraWorld
{
    internal static class CrossoverPress
    {
        private static readonly string[] Press = { "玩法月刊", "像素周报", "玩家电台" };
        private static readonly string[] Positive = {
            "客座角色原有的招式变成了新解法，老玩家一眼就能认出来。",
            "彩蛋藏得巧，即使没玩过另一部也能顺着线索找到乐趣。",
            "这次客串让两边的玩家都有理由去试试对方的作品。",
            "居然连那个小动作都还原了！", "我为了找彩蛋把老存档翻出来了。", "以前只玩主线，这次支线我全清了。",
            "从隔壁来的，这里比想象中好玩。", "下次能让两边的角色真正组队吗？"
        };
        private static readonly string[] Critical = {
            "换了一套衣服，角色的手感却丢了。", "彩蛋更像一张广告牌，几乎没有探索空间。", "两边的玩家都来了，却很难说服他们留下。",
            "除了徽标，哪里像我喜欢的角色？", "我还以为彩蛋背后有隐藏关呢。", "原来预告片已经把联动演完了。",
            "没玩过另一部，完全接不上这个梗。", "先把手感做好再谈情怀吧。"
        };
        internal static string Offline(CrossoverPlan plan)
        {
            var b=new StringBuilder();
            b.AppendLine(CrossoverEngine.Text("联动评测 · {0} × {1} · {2}", plan.HostName,plan.GuestName,
                CrossoverEngine.Text(CrossoverEngine.Themes[plan.Theme])));
            b.Append(CrossoverEngine.Text(plan.Score<65 ? "联动未能兑现承诺" : "两边玩家都能找到惊喜"))
                .Append(" · ").Append(plan.Score).AppendLine("/100");
            for (int i=0;i<8;i++)
            {
                int topic=i;
                if (i==0 && plan.Theme==0) topic=1;
                else if (i==1 && plan.Theme==0) topic=0;
                bool good=plan.Score>=65 && (plan.Score>=80 || (i!=1 && i!=6));
                if (i<3) b.Append('\n').Append(CrossoverEngine.Text(Press[i])).Append(" · ");
                else
                {
                    if (i==3) b.AppendLine().AppendLine(CrossoverEngine.Text("玩家短评"));
                    b.Append(i-2).Append(". ");
                }
                b.AppendLine(CrossoverEngine.Text((good?Positive:Critical)[topic]));
            }
            return b.ToString().TrimEnd();
        }
        // Offline dossiers remain localizable after a language switch, even in another session.
        internal static string Display(AiReviewDossier d)
        {
            CrossoverPlan p=d.FromLlm ? null : CrossoverEngine.Review(d.GameId);
            return p==null ? d.FullText : Offline(p);
        }
    }
}
