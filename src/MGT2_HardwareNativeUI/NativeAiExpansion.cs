using System;
using System.Globalization;
using Mgt2Industry;
using SiliconEra.UI;
using UnityEngine;

namespace Mgt2HardwareNativeUI
{
    internal static partial class NativeAiWindow
    {
        private static int _awardPage;
        private static class Expansion
        {
            private static readonly Type Engine = Type.GetType("Mgt2SiliconEraWorld.AiExpansion, MGT2_SiliconEraWorld", false);
            internal static readonly Func<int> Revision = Connect<Func<int>>(Engine, "UiRevision");
            internal static readonly Func<string[]> Supply = Connect<Func<string[]>>(Engine, "SupplyStatus");
            internal static readonly Func<string[][]> Targets = Connect<Func<string[][]>>(Engine, "SupplyTargets");
            internal static readonly Func<int,int,string> SetSupply = Connect<Func<int,int,string>>(Engine, "SetSupply");
            internal static readonly Func<string,string[]> Model = Connect<Func<string,string[]>>(Engine, "ModelStatus");
            internal static readonly Func<string,string> Revise = Connect<Func<string,string>>(Engine, "Revise");
            internal static readonly Func<string,bool,string> License = Connect<Func<string,bool,string>>(Engine, "License");
            internal static readonly Func<string[][]> Awards = Connect<Func<string[][]>>(Engine, "AwardWall");
        }

        private static void SetSupply(int strategy, int target)
        {
            _notice = Expansion.SetSupply(strategy, target);
            Rebuild();
        }

        private static void BuildSupply()
        {
            if (Expansion.Supply == null || Expansion.Targets == null || Expansion.SetSupply == null) return;
            var data = Expansion.Supply();
            var card = LabCard(false);
            NativeThemeKit.CreateText(card, L("全球算力供货"), 15, FontStyle.Bold, NativeThemeKit.ColTextDark);
            if (data.Length == 1)
            {
                NativeThemeKit.CreateText(card, data[0], 13, FontStyle.Normal, NativeThemeKit.ColTextMuted);
                return;
            }
            int current = int.Parse(data[0], CultureInfo.InvariantCulture);
            int target = int.Parse(data[2], CultureInfo.InvariantCulture);
            bool writable = data[1] == "1";
            string[] strategies = { "开放供货", "限额配给", "全面断供" };
            var row = MakeRow(card, 5).transform;
            for (int i = 0; i < strategies.Length; i++)
            {
                int next = i;
                var button = Chip(row, L(strategies[i]), current == i, delegate { SetSupply(next, -1); });
                button.interactable = writable && current != i;
            }
            NativeThemeKit.CreateText(card, data[3], 13, FontStyle.Bold, NativeThemeKit.ColInfoText);
            if (current != 2) return;
            var targets = Expansion.Targets();
            if (targets.Length == 0) return;
            NativeThemeKit.CreateText(card, L("定向重点断供（追加 −6 分）"), 13, FontStyle.Bold, NativeThemeKit.ColTextDark);
            row = MakeRow(card, 5).transform;
            Chip(row, L("不指定目标"), target < 0, delegate { SetSupply(2, -1); }).interactable = writable && target >= 0;
            for (int i = 0; i < targets.Length; i++)
            {
                if ((i + 1) % 4 == 0) row = MakeRow(card, 5).transform;
                int lab = int.Parse(targets[i][0], CultureInfo.InvariantCulture);
                Chip(row, targets[i][1], lab == target, delegate { SetSupply(2, lab); }).interactable = writable && lab != target;
            }
        }

        private static void BuildModelEvolution(Transform parent, AiModel model)
        {
            if (Expansion.Model == null || Expansion.Revise == null || Expansion.License == null) return;
            var data = Expansion.Model(model.name);
            if (data == null) return;
            string name = model.name;
            var row = MakeRow(parent, 6).transform;
            NativeThemeKit.CreateText(row, data[0], 15, FontStyle.Bold, NativeThemeKit.ColTextDark);
            if (data[2] == "1")
                Chip(row, data[1], false, delegate { _notice = Expansion.Revise(name); Rebuild(); });
            else
                NativeThemeKit.CreateText(row, data[1], 13, FontStyle.Normal, NativeThemeKit.ColInfoText);
            bool open = data[3] == "1";
            bool canChange = data[4] == "1";
            row = MakeRow(parent, 5).transform;
            Chip(row, L("闭源商业独占 · 企业 +6%"), !open,
                delegate { _notice = Expansion.License(name, false); Rebuild(); }).interactable = canChange && open;
            Chip(row, L("开源权重生态 · 企业 −8% · 榜单 +4"), open,
                delegate { _notice = Expansion.License(name, true); Rebuild(); }).interactable = canChange && !open;
            if (data[5].Length != 0)
                NativeThemeKit.CreateText(row, data[5], 13, FontStyle.Normal, NativeThemeKit.ColWarnText);
        }

        private static void AwardPage(int page)
        {
            _awardPage = page;
            Rebuild();
        }

        private static void BuildAwards()
        {
            if (Expansion.Awards == null) return;
            var awards = Expansion.Awards();
            var card = LabCard(true);
            var row = MakeRow(card, 5).transform;
            var title = NativeThemeKit.CreateText(row, L("年度 AI 大模型评奖"), 15, FontStyle.Bold, NativeThemeKit.ColTextDark);
            UiPool.Add<UnityEngine.UI.LayoutElement>(title).flexibleWidth = 1;
            if (awards.Length == 0)
            {
                NativeThemeKit.CreateText(card, L("每年第 48 周公布五项年度 AI 大奖。"), 13, FontStyle.Normal, NativeThemeKit.ColInfoText);
                return;
            }
            int page = Mathf.Clamp(_awardPage, 0, awards.Length - 1);
            Chip(row, L("较早一届"), false, delegate { AwardPage(page + 1); }).interactable = page + 1 < awards.Length;
            Chip(row, awards[page][0], true, delegate { }).interactable = false;
            Chip(row, L("较新一届"), false, delegate { AwardPage(page - 1); }).interactable = page > 0;
            for (int i = 1; i < awards[page].Length; i++)
                if (awards[page][i].Length != 0)
                    NativeThemeKit.CreateText(card, awards[page][i], 13, FontStyle.Normal, NativeThemeKit.ColInfoText);
        }
    }
}

