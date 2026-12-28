using System;
using System.Globalization;
using Mgt2Industry;
using SiliconEra.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Mgt2HardwareNativeUI
{
    internal static partial class NativeAiWindow
    {
        private static int _architecture, _track;
        // Resolve the optional World plugin only once, independently of partial-class field order.
        private static class Lab
        {
            internal static readonly Type Engine = Type.GetType("Mgt2SiliconEraWorld.AiTrainingLabEngine, MGT2_SiliconEraWorld", false);
            internal static readonly Func<int> Revision = Connect<Func<int>>(Engine, "UiRevision");
            internal static readonly Func<string,string> Translate = Connect<Func<string,string>>(Engine, "Translate");
            internal static readonly Func<int,int,string[]> Summary = Connect<Func<int,int,string[]>>(Engine, "LabOverview");
            internal static readonly Func<string[][]> Rooms = Connect<Func<string[][]>>(Engine, "Rooms");
            internal static readonly Func<int,int,string> Assign = Connect<Func<int,int,string>>(Engine, "Configure");
            internal static readonly Func<string,float[]> Progress = Connect<Func<string,float[]>>(Engine, "ModelProgress");
            internal static readonly Func<int,string> Architecture = Connect<Func<int,string>>("ArchitectureName");
            internal static readonly Func<string,int> Route = Connect<Func<string,int>>("ModelArchitecture");
            internal static readonly Func<int,int,long> Cost = Connect<Func<int,int,long>>("ArchitectureTrainingCost");
            internal static readonly Func<string,int,int,string> Train = Connect<Func<string,int,int,string>>("StartArchitectureTraining");
            internal static readonly Func<int,string[][]> Rankings = Connect<Func<int,string[][]>>("Leaderboard");
            internal static bool Ready { get { return Summary != null && Rooms != null && Assign != null && Cost != null &&
                Train != null && Progress != null && Architecture != null && Route != null; } }
        }

        private static T Connect<T>(Type owner, string method) where T : class
        {
            return owner == null ? null : Delegate.CreateDelegate(typeof(T), owner, method, false, false) as T;
        }
        private static string L(string key) { return Lab.Translate == null ? key : Lab.Translate(key); }
        private static Button Chip(Transform row, string label, bool selected, UnityEngine.Events.UnityAction action)
        {
            return NativeThemeKit.CreateButton(row, label, selected ? NativeThemeKit.ColBtnActive : NativeThemeKit.ColBtnNormal,
                selected ? Color.white : NativeThemeKit.ColTextDark, action, -1, 32, 13);
        }
        private static Transform LabCard(bool highlight)
        {
            var card = NativeThemeKit.CreatePanel(_bodyParent, highlight ? NativeThemeKit.ColInfoBg : NativeThemeKit.ColCardBg, true);
            var col = UiPool.Add<VerticalLayoutGroup>(card);
            if (UiPool.NeedsLayout(card)) col.padding = new RectOffset(12, 12, 7, 7);
            col.childControlWidth = col.childControlHeight = col.childForceExpandWidth = true;
            col.childForceExpandHeight = false;
            col.spacing = 5;
            return card.transform;
        }
        private static void AssignLab(int id, int speed)
        {
            _notice = Lab.Assign(id, speed);
            Rebuild();
        }
        private static void BuildLab()
        {
            if (!Lab.Ready) return;
            string[] data = Lab.Summary(_modelTier + 1, _architecture);
            if (data == null) return;
            int current = int.Parse(data[0], CultureInfo.InvariantCulture);
            int speed = int.Parse(data[1], CultureInfo.InvariantCulture);
            bool editable = data[2] == "1";
            var card = LabCard(false);
            var heading = MakeRow(card, 8).transform;
            var title = NativeThemeKit.CreateText(heading, L("AI 算法训练室与加速集群"), 15, FontStyle.Bold, NativeThemeKit.ColTextDark);
            UiPool.Add<LayoutElement>(title).flexibleWidth = 1;
            NativeThemeKit.CreateText(heading, data[4], 12, FontStyle.Normal, NativeThemeKit.ColTextMuted, TextAnchor.MiddleRight);
            var rooms = Lab.Rooms();
            Transform row = null;
            for (int i = 0; i < rooms.Length; i++)
            {
                if (i % 3 == 0) row = MakeRow(card, 5).transform;
                int id = int.Parse(rooms[i][0], CultureInfo.InvariantCulture);
                Chip(row, rooms[i][1], current == id, delegate { AssignLab(id, speed); }).interactable = editable;
            }
            string[] names = { "标准训练", "集群加速", "极限超频" };
            row = MakeRow(card, 5).transform;
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                Chip(row, L(names[i]), speed == i, delegate { AssignLab(current, index); }).interactable = editable;
            }
            NativeThemeKit.CreateText(card, data[3], 13, FontStyle.Bold, NativeThemeKit.ColInfoText);
            if (data[5].Length != 0 || !editable)
                NativeThemeKit.CreateText(card, editable ? data[5] : L("当前仅可查看。"), 13, FontStyle.Bold, NativeThemeKit.ColWarnText);
        }
        private static void RoutePicker(Transform parent)
        {
            if (!Lab.Ready) return;
            var row = MakeRow(parent, 5).transform;
            for (int i = 0; i < 5; i++)
            {
                int index = i;
                Chip(row, Lab.Architecture(i), i == _architecture, delegate { _architecture = index; Rebuild(); });
            }
            NativeThemeKit.CreateText(parent, L(_architecture == 0 ?
                "多模态 · 立项费 +25%，可参加全部榜单和竞标。" :
                "专精 · 训练 +15%，本榜 +14，跨榜 −18，匹配合同 +18%。"), 13, FontStyle.Normal, NativeThemeKit.ColInfoText);
        }
        private static void ModelStatus(Transform parent, AiModel model)
        {
            if (!Lab.Ready) return;
            string arch = Lab.Architecture(Lab.Route(model.name));
            float[] values = Lab.Progress(model.name);
            if (values == null)
            {
                NativeThemeKit.CreateText(parent, arch, 13, FontStyle.Normal, NativeThemeKit.ColInfoText);
                return;
            }
            string estimate = values[1] <= 0 ? L("训练暂停") :
                string.Format(L("基础剩余 {0} 周 · {1:0.00}× · 预计实需 {2} 周"), model.researchWeeksLeft, values[1], (int)values[2]);
            NativeThemeKit.CreateText(parent, arch + "  ·  " + estimate, 13, FontStyle.Bold, NativeThemeKit.ColInfoText);
            NativeThemeKit.CreateProgressBar(parent, values[0], NativeThemeKit.ColBtnActive, 10f);
        }
        private static void Cell(Transform row, string label, float width, bool bold, Color tone)
        {
            var text = NativeThemeKit.CreateText(row, label, bold ? 14 : 13, bold ? FontStyle.Bold : FontStyle.Normal,
                tone, width == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter);
            var layout = UiPool.Add<LayoutElement>(text);
            layout.minHeight = 33;
            layout.preferredHeight = 33;
            layout.flexibleWidth = width == 0 ? 1f : 0f;
            layout.minWidth = layout.preferredWidth = width;
        }
        private static void BuildRankingTab(int year)
        {
            if (year < 2015 || Lab.Rankings == null)
            {
                NativeThemeKit.CreateBanner(_bodyParent, L("全球 AI 榜单自 2015 年起发布。"), NativeThemeKit.ColInfoBg, NativeThemeKit.ColInfoText);
                return;
            }
            BuildAwards();
            BuildSupply();
            string[] tracks = { "综合总榜", "代码推理榜", "图像视频榜", "对话剧情榜", "竞技风控榜" };
            var head = LabCard(false);
            var filter = MakeRow(head, 5).transform;
            for (int i = 0; i < tracks.Length; i++)
            {
                int index = i;
                Chip(filter, L(tracks[i]), _track == index, delegate { _track = index; Rebuild(); });
            }
            var labels = MakeRow(head, 6).transform;
            Color muted = NativeThemeKit.ColTextMuted;
            Cell(labels, "#", 38, true, muted);
            Cell(labels, L("季变动"), 77, false, muted);
            Cell(labels, L("模型与机构"), 0, false, muted);
            Cell(labels, L("架构"), 166, false, muted);
            Cell(labels, L("基准分"), 80, false, muted);
            Cell(labels, L("估算算力"), 115, false, muted);
            foreach (string[] data in Lab.Rankings(_track))
            {
                bool mine = data[4] == "1";
                var row = MakeRow(LabCard(mine), 6).transform;
                Color tone = mine ? NativeThemeKit.ColInfoText : NativeThemeKit.ColTextDark;
                Cell(row, data[4] == "2" ? "—" : "#" + data[0], 38, true, tone);
                Cell(row, data[1], 77, true, data[1].StartsWith("▲", StringComparison.Ordinal) ? NativeThemeKit.ColGoodText :
                    data[1].StartsWith("▼", StringComparison.Ordinal) ? NativeThemeKit.ColBadText : muted);
                Cell(row, (mine ? "★ " : "") + data[2] + "\n" + data[3], 0, mine, tone);
                Cell(row, data[5], 166, false, tone);
                Cell(row, data[6], 80, true, NativeThemeKit.ColInfoText);
                Cell(row, data[7], 115, false, tone);
            }
        }
    }
}