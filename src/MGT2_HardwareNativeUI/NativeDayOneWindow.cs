using System;
using MGT2Subscription;
using UnityEngine;
using UnityEngine.UI;

namespace Mgt2HardwareNativeUI
{
    // 100% Native Unity UGUI window replacing SubscriptionPlugin's floating IMGUI Day-1 window (8118).
    internal static class NativeDayOneWindow
    {
        private static GameObject _root;
        private static RectTransform _bodyParent;
        private static Text _bannerText;
        private static Text _noticeText;

        internal static bool IsOpen { get { return _root != null && _root.activeSelf; } }

        internal static void Open()
        {
            if (!NativeThemeKit.EnsureReady()) return;
            EnsureShell();
            if (!_root.activeSelf)
            {
                _root.SetActive(true);
                _root.transform.SetAsLastSibling();
                NativeThemeKit.OpenModal();
            }
            Rebuild();
        }

        internal static void Close()
        {
            if (_root != null && _root.activeSelf)
            {
                _root.SetActive(false);
                NativeThemeKit.CloseModal();
            }
        }

        private static void EnsureShell()
        {
            if (_root) return;
            RectTransform content;
            _root = NativeThemeKit.CreateWindowShell("NativeDayOneWindow", "订阅目录 · 首发入库与预约 (Day-1)", 780f, 600f, Close, out content);

            var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f; vlg.childControlWidth = true; vlg.childControlHeight = true; vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;

            var banner = NativeThemeKit.CreateBanner(content, "首发分成 +40% · 前 4 周分流 35% · 目录规模加成上限 60%", NativeThemeKit.ColInfoBg, NativeThemeKit.ColInfoText);
            _bannerText = banner.GetComponentInChildren<Text>();

            ScrollRect sr;
            _bodyParent = NativeThemeKit.CreateScrollView(content, out sr);
            var sle = sr.gameObject.AddComponent<LayoutElement>();
            sle.minHeight = 200f; sle.flexibleHeight = 1f;

            var foot = NativeThemeKit.CreatePanel(content, NativeThemeKit.ColCardBg, true);
            var fle = foot.AddComponent<LayoutElement>();
            fle.minHeight = 32f; fle.preferredHeight = 32f; fle.flexibleHeight = 0f;
            var fhlg = foot.AddComponent<HorizontalLayoutGroup>();
            fhlg.padding = new RectOffset(10, 10, 4, 4); fhlg.spacing = 8f; fhlg.childControlWidth = true; fhlg.childControlHeight = true; fhlg.childForceExpandWidth = false;
            var nGo = NativeThemeKit.CreateText(foot.transform, "发售前可预约，发售后 4 周内可正式首发入库。", 12, FontStyle.Normal, NativeThemeKit.ColTextMuted, TextAnchor.MiddleLeft);
            nGo.AddComponent<LayoutElement>().flexibleWidth = 1f;
            _noticeText = nGo.GetComponent<Text>();
            NativeThemeKit.CreateButton(foot.transform, "最近作品加入/移出目录 (T)", NativeThemeKit.ColBtnNormal, NativeThemeKit.ColTextDark, delegate
            {
                SubscriptionApi.ToggleRecent();
                Rebuild();
            }, 190f, 24f, 11);

            _root.SetActive(false);
        }

        private static void Rebuild()
        {
            if (!_root || !_bodyParent) return;
            for (int i = _bodyParent.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(_bodyParent.GetChild(i).gameObject);

            var cat = SubscriptionApi.GetCatalog();
            if (cat == null || !cat.Ready)
            {
                NativeThemeKit.CreateBanner(_bodyParent, "请先进入已载入的游戏存档。", NativeThemeKit.ColWarnBg, NativeThemeKit.ColWarnText);
                return;
            }
            _bannerText.text = string.Format("目录 {0} 部（在售 {1} 部） · 目录加成 {2:P0} · 预计每周 ${3:N0} · 首发分成 +40% / 前4周分流 35%",
                cat.EnrolledCount, cat.PayableCount, cat.LibraryMultiplier - 1f, cat.WeeklyIncome);

            if (!cat.DayOneAvailable)
            {
                NativeThemeKit.CreateBanner(_bodyParent, "联机兼容尚未确认，首发预约/入库暂不可用。", NativeThemeKit.ColWarnBg, NativeThemeKit.ColWarnText);
                return;
            }
            if (cat.Titles.Count == 0)
            {
                NativeThemeKit.CreateBanner(_bodyParent, "当前没有开发中、发售 4 周内或在册的自有作品。", NativeThemeKit.ColInfoBg, NativeThemeKit.ColInfoText);
                return;
            }

            for (int i = 0; i < cat.Titles.Count; i++)
            {
                var item = cat.Titles[i];
                int gid = item.GameId;
                var card = NativeThemeKit.CreatePanel(_bodyParent, NativeThemeKit.ColCardBg, true);
                var hr = card.AddComponent<HorizontalLayoutGroup>();
                hr.padding = new RectOffset(10, 10, 8, 8); hr.spacing = 8f; hr.childAlignment = TextAnchor.MiddleLeft;
                hr.childControlWidth = true; hr.childControlHeight = true; hr.childForceExpandWidth = false;

                string tag = item.Developing ? (item.Reserved ? "<color=#1D4ED8>[已预约首发]</color>" : "<color=#64748B>[开发中]</color>")
                    : (item.DayOne ? "<color=#0F6E3C>[首发在册 +40%]</color>" : string.Format("<color=#64748B>[第 {0} 周]</color>", item.WeeksOnMarket));
                string sub = item.Developing ? "发售后首周将自动转入首发目录"
                    : string.Format("评分 {0} · {1}", item.Review, item.Payable ? ("当前分成 $" + item.WeeklyIncome.ToString("N0") + "/周") : "发售后 4 周内可入库");

                var info = NativeThemeKit.CreateText(card.transform, "<b>《" + item.Name + "》</b> " + tag + "\n<size=11><color=#64748B>" + sub + "</color></size>", 13, FontStyle.Normal, NativeThemeKit.ColTextDark);
                info.AddComponent<LayoutElement>().flexibleWidth = 1f;

                if (item.Developing)
                {
                    NativeThemeKit.CreateButton(card.transform, item.Reserved ? "取消预约" : "预约首发",
                        item.Reserved ? NativeThemeKit.ColBtnNormal : NativeThemeKit.ColBtnActive,
                        item.Reserved ? NativeThemeKit.ColTextDark : Color.white,
                        delegate { SubscriptionApi.ToggleReservation(gid); Rebuild(); }, 104f, 28f, 12);
                }
                else
                {
                    NativeThemeKit.CreateButton(card.transform, item.DayOne ? "取消首发" : "首发入库",
                        item.DayOne ? NativeThemeKit.ColBtnNormal : NativeThemeKit.ColBtnGreen,
                        item.DayOne ? NativeThemeKit.ColTextDark : Color.white,
                        delegate { SubscriptionApi.ToggleDayOne(gid); Rebuild(); }, 104f, 28f, 12);
                }
            }
        }
    }
}
