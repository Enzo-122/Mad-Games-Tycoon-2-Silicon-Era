using SiliconEra.UI;
using System;
using MGT2Esports;
using UnityEngine;
using UnityEngine.UI;

namespace Mgt2HardwareNativeUI
{
    // 100% Native Unity UGUI window replacing EsportsPlugin's IMGUI Sponsorship window (739771).
    internal static class NativeEsportsWindow
    {
        private static readonly int[] Costs = { 0, 5000, 20000, 60000 };
        private static GameObject _root;
        private static ulong _lastUiKey;
        private static ulong _lastStructure;
        private static bool _hasUiKey;
        private static float _nextRefresh;
        private static RectTransform _bodyParent;
        private static Text _noticeText;
        private static string _notice = "选择每周投入；提高投入下周生效，降低投入立即生效。";

        internal static void ResetUi()
        {
            _root = null; _bodyParent = null; _hasUiKey = false;
            _noticeText = null;
        }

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

        internal static void Tick()
        {
            if (!IsOpen || UnityEngine.Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = UnityEngine.Time.unscaledTime + 1f;
            Rebuild();
        }

        private static void EnsureShell()
        {
            if (_root) return;
            _hasUiKey = false;
            RectTransform content;
            _root = NativeThemeKit.CreateWindowShell("NativeEsportsWindow", "官方电竞赛事赞助管理", 820f, 600f, Close, out content);

            var vlg = UiPool.Add<VerticalLayoutGroup>(content.gameObject);
            vlg.spacing = 8f; vlg.childControlWidth = true; vlg.childControlHeight = true; vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;

            NativeThemeKit.CreateBanner(content, "≥75 分在售生效（销量+粉丝+赛季留存最高+2.0%） · 65–74 分无加成 · <65 分或下架将产生亏损", NativeThemeKit.ColInfoBg, NativeThemeKit.ColInfoText);

            ScrollRect sr;
            _bodyParent = NativeThemeKit.CreateScrollView(content, out sr);
            var sle = UiPool.Add<LayoutElement>(sr.gameObject);
            sle.minHeight = 200f; sle.flexibleHeight = 1f;

            var foot = NativeThemeKit.CreatePanel(content, NativeThemeKit.ColCardBg, true);
            var fle = UiPool.Add<LayoutElement>(foot);
            fle.minHeight = 30f; fle.preferredHeight = 30f; fle.flexibleHeight = 0f;
            var fhlg = UiPool.Add<HorizontalLayoutGroup>(foot);
            if (UiPool.NeedsLayout(fhlg.gameObject)) fhlg.padding = new RectOffset(10, 10, 4, 4); fhlg.childControlWidth = true; fhlg.childControlHeight = true; fhlg.childForceExpandWidth = false;
            var nGo = NativeThemeKit.CreateText(foot.transform, _notice, 12, FontStyle.Normal, NativeThemeKit.ColInfoText, TextAnchor.MiddleLeft);
            UiPool.Add<LayoutElement>(nGo).flexibleWidth = 1f;
            _noticeText = nGo.GetComponent<Text>();
            NativeThemeKit.CreateText(foot.transform, "Ctrl+Shift+F7 · Esc 关闭", 12, FontStyle.Normal, NativeThemeKit.ColTextMuted, TextAnchor.MiddleRight);

            _root.SetActive(false);
        }

        private static void Rebuild()
        {
            if (!_root || !_bodyParent) return;
            var key = NativeHardwareKeys.Start(5); key.Add(_notice);
            if (_hasUiKey && _lastUiKey == key.Value) return;
            var structure = NativeHardwareKeys.Structure(5);
            bool sameStructure = _hasUiKey && _lastStructure == structure.Value;
            _lastStructure = structure.Value;
            _lastUiKey = key.Value; _hasUiKey = true;
            if (_noticeText) _noticeText.text = _notice;
            using (UiPool.Begin(_bodyParent, 0, sameStructure))
            {
                if (!EsportsApi.IsReady())
                {
                    NativeThemeKit.CreateBanner(_bodyParent, "当前不可用：请进入存档并确认电竞模组与联机校验已启用。", NativeThemeKit.ColWarnBg, NativeThemeKit.ColWarnText);
                    return;
                }
                var titles = EsportsApi.GetEligibleTitles();
                if (titles.Count == 0)
                {
                    NativeThemeKit.CreateBanner(_bodyParent, "当前没有符合条件的自研竞技/联机作品。", NativeThemeKit.ColInfoBg, NativeThemeKit.ColInfoText);
                    return;
                }

                for (int i = 0; i < titles.Count; i++)
                {
                    var t = titles[i];
                    int gid = t.GameId;
                    var card = NativeThemeKit.CreatePanel(_bodyParent, NativeThemeKit.ColCardBg, true);
                    var v = UiPool.Add<VerticalLayoutGroup>(card);
                    if (UiPool.NeedsLayout(v.gameObject)) v.padding = new RectOffset(10, 10, 8, 8); v.spacing = 6f;
                    v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true;

                    bool bad = !t.OnMarket || t.Review < 65;
                    bool good = t.OnMarket && t.Review >= 75;
                    string badge = good ? "<color=#0F6E3C>[生效]</color>" : (bad ? "<color=#B91C1C>[亏损预警]</color>" : "<color=#64748B>[无加成]</color>");
                    NativeThemeKit.CreateText(card.transform, string.Format("<b>《{0}》</b> · {1} 分 {2} · {3} · 当前赛季留存 +{4:P1}",
                        t.Name, t.Review, badge, t.OnMarket ? "在售" : "已下架", t.SeasonRetentionBonus), 13, FontStyle.Normal, NativeThemeKit.ColTextDark);

                    var row = UiPool.Get("Tiers", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                    UiPool.Place(row, card.transform);
                    var h = row.GetComponent<HorizontalLayoutGroup>();
                    h.spacing = 6f; h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = true;
                    for (int lv = 0; lv < 4; lv++)
                    {
                        int lvl = lv;
                        bool act = t.Level == lvl;
                        string lbl = lvl == 0 ? "关闭赞助" : "$" + Costs[lvl].ToString("N0") + "/周";
                        NativeThemeKit.CreateButton(row.transform, (act ? "● " : "") + lbl,
                            act ? NativeThemeKit.ColBtnActive : NativeThemeKit.ColBtnNormal,
                            act ? Color.white : NativeThemeKit.ColTextDark,
                            delegate
                            {
                                if (EsportsApi.SetLevel(gid, lvl))
                                {
                                    _notice = "已更新《" + t.Name + "》赞助档位：提高投入下周生效，降低投入立即生效。";
                                    Rebuild();
                                }
                            }, -1f, 28f, 12);
                    }
                }
            }
        }
    }
}
