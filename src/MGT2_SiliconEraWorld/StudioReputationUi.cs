using System;
using UnityEngine;
using UnityEngine.UI;

namespace Mgt2SiliconEraWorld
{
    internal static partial class NativeWorldHubWindow
    {
        private static bool _openReputation;

        private static string RepLabel(string source) { return OpinionEngine.CommunityText(source); }

        private static void BuildReputationWall(mainScript main)
        {
            if (!StudioReputationEngine.Enabled) return;
            var card = CreateLayoutCard(ColCard, 44f);
            var root = card.transform;
            CreateButton(root, (_openReputation ? "▼ " : "▶ ") + RepLabel("公司风评墙"), ColBtn,
                ColDark, 13, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -37f),
                new Vector2(226f, -7f), delegate { _openReputation = !_openReputation; RefreshUi(); });
            CreateText(root, StudioReputationEngine.UiRating() + " · " + StudioReputationEngine.Overall + " / 100",
                13, FontStyle.Bold, ColDark, TextAnchor.MiddleRight, new Vector2(0f, 1f), Vector2.one,
                new Vector2(236f, -38f), new Vector2(-12f, -6f));
            if (!_openReputation) return;

            float top = FlowText(root, StudioReputationEngine.UiBadges(), 13, FontStyle.Bold, ColInfoText, 49f);
            for (int i = 0; i < StudioReputationEngine.AxisLabels.Length; i++)
            {
                int score = StudioReputationEngine.Score((ReputationAxis)i);
                CreateText(root, RepLabel(StudioReputationEngine.AxisLabels[i]), 13, FontStyle.Normal, ColDark,
                    TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(.37f, 1f),
                    new Vector2(12f, -top - 24f), new Vector2(-6f, -top));
                var track = CreateBox(root, "ReputationBar", ColSubtle, new Vector2(.37f, 1f), new Vector2(.92f, 1f),
                    new Vector2(0f, -top - 18f), new Vector2(0f, -top - 6f));
                CreateBox(track.transform, "ReputationFill", score >= 65 ? ColBtnGreen : score <= 35 ? ColBtnWarn : ColBtnActive,
                    Vector2.zero, new Vector2(score / 100f, 1f), Vector2.zero, Vector2.zero);
                CreateText(root, score.ToString(), 13, FontStyle.Bold, ColDark, TextAnchor.MiddleRight,
                    new Vector2(.92f, 1f), Vector2.one, new Vector2(0f, -top - 24f), new Vector2(-12f, -top));
                top += 24f;
            }

            top = FlowText(root, RepLabel("玩家记忆账本"), 13, FontStyle.Bold, ColDark, top + 8f);
            var memories = StudioReputationEngine.UiMemories(8);
            if (memories.Count == 0)
                top = FlowText(root, RepLabel("目前还没有玩家记下的事迹。"), 13, FontStyle.Normal, ColMuted, top);
            foreach (string memory in memories)
                top = FlowText(root, memory, 13, FontStyle.Normal, ColMuted, top);
            int weeks = StudioReputationEngine.WeeksToDiscussion(main);
            if (weeks == 0 && OpinionEngine.CanWrite(main))
            {
                CreateButton(root, RepLabel("刷新社区风评讨论"), ColBtnGreen, Color.white, 13,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -top - 38f),
                    new Vector2(326f, -top - 8f), delegate
                    {
                        if (StudioReputationEngine.Publish(main)) RefreshUi();
                    });
                top += 42f;
            }
            else
            {
                string status = weeks > 0 ? string.Format(RepLabel("距下次风评讨论还有 {0} 周"), weeks)
                    : RepLabel("本次会话仅可查看风评。");
                top = FlowText(root, status, 13, FontStyle.Normal, ColMuted, top + 6f);
            }
            var layout = card.GetComponent<LayoutElement>();
            layout.minHeight = layout.preferredHeight = top + 10f;
        }
    }
}
