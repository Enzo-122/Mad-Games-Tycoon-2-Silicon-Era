using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Mgt2SiliconEraOps
{
    internal static partial class NativeOpsHubWindow
    {
        // The selector lives inside the existing scroll view and uses its pooled controls.
        private static int _licenseStage = -1;
        private static int _licenseRootId = -1;
        private static int _licenseSubId = -1;
        private static int _licensePage;
        private static long _licenseQuote = -1;
        private const int LicensePageSize = 6;

        private static long LicensedIpDisplayKey(mainScript main)
        {
            if (_licenseStage < 1 || main == null) return 0L;
            List<gameScript> roots = LicensedIp.GetRoots(main);
            gameScript root = null;
            for (int i = 0; i < roots.Count; i++)
                if (roots[i].myID == _licenseRootId) { root = roots[i]; break; }
            if (root == null) return -1L;
            List<publisherScript> subs = SubsidiaryOpsEngine.GetActiveSubsidiaries(main);
            long key = 17L;
            unchecked
            {
                for (int i = 0; i < subs.Count; i++)
                {
                    publisherScript sub = subs[i];
                    if (_licenseStage == 2 && sub.myID != _licenseSubId) continue;
                    if (_licenseStage == 1 && (i < _licensePage * LicensePageSize ||
                        i >= (_licensePage + 1) * LicensePageSize)) continue;
                    long fee;
                    string reason;
                    bool valid = LicensedIp.TryPreview(main, sub, root, out fee, out reason);
                    key = key * 31 + sub.myID;
                    key = key * 31 + fee.GetHashCode();
                    key = key * 31 + (valid ? 1 : 0);
                    key = key * 31 + (reason == null ? 0 : reason.GetHashCode());
                }
            }
            return key;
        }
        private static void ResetLicensedIpPage()
        {
            _licenseStage = -1;
            _licenseRootId = _licenseSubId = -1;
            _licensePage = 0;
            _licenseQuote = -1L;
        }

        private static long LicensedIpStructureKey()
        {
            unchecked
            {
                return (((_licenseStage * 31L + _licenseRootId) * 31 + _licenseSubId) * 31 + _licensePage) * 31 + _licenseQuote.GetHashCode();
            }
        }

        internal static void HandleEscape()
        {
            if (_activeTab == 0 && _licenseStage >= 0)
            {
                ReturnLicensedIpPage();
                return;
            }
            Close();
        }

        private static void ReturnLicensedIpPage()
        {
            _licenseQuote = -1L;
            _noticeText = "";
            _licensePage = 0;
            if (_licenseStage == 2)
            {
                _licenseStage = 1;
                _licenseSubId = -1;
            }
            else if (_licenseStage == 1)
            {
                _licenseStage = 0;
                _licenseRootId = _licenseSubId = -1;
            }
            else ResetLicensedIpPage();
            ScrollToStart();
            RefreshUi();
        }

        private static void AddLicensedIpEntry(mainScript main)
        {
            var card = CreateLayoutCard(ColCard, 60f);
            CreateText(card.transform, T("子公司 IP 授权立项"), 15, FontStyle.Bold, ColDark, TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(12f, 2f), new Vector2(-186f, -2f));
            CreateButton(card.transform, T("选择授权项目"), ColBtnGreen, Color.white, 13,
                new Vector2(1f, .5f), new Vector2(1f, .5f), new Vector2(-176f, -20f), new Vector2(-10f, 20f),
                delegate
                {
                    ResetLicensedIpPage();
                    _licenseStage = 0;
                    _noticeText = "";
                    ScrollToStart();
                    RefreshUi();
                });
            // Browsing remains available in read-only sessions.
        }

        private static void BuildLicensedIpPage(mainScript main)
        {
            var nav = CreateLayoutCard(ColSubtle, 44f);
            CreateButton(nav.transform, T("返回"), ColBtn, ColDark, 13, new Vector2(0f, .5f), new Vector2(0f, .5f),
                new Vector2(8f, -16f), new Vector2(108f, 16f), ReturnLicensedIpPage);
            CreateText(nav.transform, T("子公司 IP 授权立项"), 15, FontStyle.Bold, ColDark, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.one, new Vector2(120f, 0f), new Vector2(-10f, 0f));
            var rules = CreateLayoutCard(ColGoodBg, 70f);
            CreateText(rules.transform, T("每个根 IP 仅可授权一家子公司；母公司可同时开展自己的项目。授权项目由母公司支付研发费，发售收入母公司 70%、子公司 30%。"),
                13, FontStyle.Normal, ColGoodText, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                new Vector2(12f, 4f), new Vector2(-12f, -4f));

            List<gameScript> roots = LicensedIp.GetRoots(main);
            gameScript root = null;
            for (int i = 0; i < roots.Count; i++)
                if (roots[i].myID == _licenseRootId) { root = roots[i]; break; }

            if (_licenseStage == 0)
            {
                AddSectionTitle(T("选择已发售的根 IP"));
                if (roots.Count == 0) { AddInfoCard(T("暂无可选择的母公司已发售根 IP。"), ColWarnBg, ColWarnText); return; }
                int start, end;
                LicensePageBounds(roots.Count, out start, out end);
                for (int i = start; i < end; i++)
                {
                    gameScript candidate = roots[i];
                    var card = CreateLayoutCard(ColCard, 50f);
                    CreateText(card.transform, candidate.GetNameSimple(), 14, FontStyle.Bold, ColDark, TextAnchor.MiddleLeft,
                        Vector2.zero, Vector2.one, new Vector2(12f, 0f), new Vector2(-140f, 0f));
                    CreateButton(card.transform, T("选择 IP"), ColBtnActive, Color.white, 13,
                        new Vector2(1f, .5f), new Vector2(1f, .5f), new Vector2(-130f, -18f), new Vector2(-10f, 18f),
                        delegate
                        {
                            _licenseRootId = candidate.myID;
                            _licenseStage = 1;
                            _licensePage = 0;
                            ScrollToStart();
                            RefreshUi();
                        });
                }
                AddLicensePager(roots.Count);
                return;
            }

            if (root == null)
            {
                AddInfoCard(T("所选根 IP 已不可用，请返回重新选择。"), ColWarnBg, ColWarnText);
                return;
            }
            AddInfoCard(T("根 IP") + " · " + root.GetNameSimple(), ColCard, ColDark);
            List<publisherScript> subs = SubsidiaryOpsEngine.GetActiveSubsidiaries(main);
            if (_licenseStage == 1)
            {
                AddSectionTitle(T("选择子公司"));
                if (subs.Count == 0) { AddInfoCard(T("当前暂无已收购的在运营子公司。"), ColWarnBg, ColWarnText); return; }
                int start, end;
                LicensePageBounds(subs.Count, out start, out end);
                for (int i = start; i < end; i++)
                {
                    publisherScript sub = subs[i];
                    long fee;
                    string reason;
                    bool available = LicensedIp.TryPreview(main, sub, root, out fee, out reason);
                    var card = CreateLayoutCard(available ? ColCard : ColWarnBg, 78f);
                    CreateText(card.transform, sub.GetName(), 14, FontStyle.Bold, ColDark, TextAnchor.MiddleLeft,
                        new Vector2(0f, .5f), new Vector2(1f, 1f), new Vector2(12f, 0f), new Vector2(-144f, -2f));
                    CreateText(card.transform, available ? T("可立项") + " · " + Money(main, fee) : T(reason),
                        13, FontStyle.Normal, available ? ColGoodText : ColWarnText, TextAnchor.MiddleLeft,
                        Vector2.zero, new Vector2(1f, .5f), new Vector2(12f, 1f), new Vector2(-144f, 0f));
                    CreateButton(card.transform, T("查看详情"), ColBtn, ColDark, 13,
                        new Vector2(1f, .5f), new Vector2(1f, .5f), new Vector2(-130f, -18f), new Vector2(-10f, 18f),
                        delegate
                        {
                            _licenseSubId = sub.myID;
                            _licenseStage = 2;
                            _licensePage = 0;
                            _licenseQuote = -1L;
                            ScrollToStart();
                            RefreshUi();
                        });
                }
                AddLicensePager(subs.Count);
                return;
            }

            publisherScript selected = null;
            for (int i = 0; i < subs.Count; i++)
                if (subs[i].myID == _licenseSubId) { selected = subs[i]; break; }
            if (selected == null)
            {
                AddInfoCard(T("所选子公司已不可用，请返回重新选择。"), ColWarnBg, ColWarnText);
                return;
            }
            long quote;
            string status;
            bool valid = LicensedIp.TryPreview(main, selected, root, out quote, out status);
            AddInfoCard(T("授权子公司") + " · " + selected.GetName(), ColCard, ColDark);
            AddInfoCard(T("母公司实付研发费") + " · " + Money(main, quote), ColCard, ColDark);
            AddInfoCard(T("发售收入分成") + " · " + T("母公司 70% · 子公司 30%"), ColCard, ColDark);
            if (!valid) AddInfoCard(T(status), ColWarnBg, ColWarnText);
            else if (!SiliconEraOpsPlugin.CanMutate(main)) AddInfoCard(T("联机模式只读"), ColWarnBg, ColWarnText);
            if (!valid || (_licenseQuote >= 0L && _licenseQuote != quote)) _licenseQuote = -1L;
            var action = CreateLayoutCard(ColCard, 50f);
            Button confirm = CreateButton(action.transform, T(_licenseQuote < 0L ? "批准授权立项" : "确认支付并立项"),
                ColBtnGreen, Color.white, 13, Vector2.zero, new Vector2(1f, 1f),
                new Vector2(10f, 6f), new Vector2(-10f, -6f),
                delegate
                {
                    if (!SiliconEraOpsPlugin.CanMutate(main)) return;
                    long currentFee;
                    string message;
                    if (!LicensedIp.TryPreview(main, selected, root, out currentFee, out message))
                    {
                        _licenseQuote = -1L;
                        _noticeText = T(message);
                    }
                    else if (_licenseQuote != currentFee)
                    {
                        _licenseQuote = currentFee;
                        _noticeText = T("请确认支付研发费后立项。");
                    }
                    else
                    {
                        bool started = LicensedIp.TryStart(main, selected, root, out message);
                        _noticeText = T(message);
                        _licenseQuote = -1L;
                        if (started)
                        {
                            ResetLicensedIpPage();
                            ScrollToStart();
                        }
                    }
                    RefreshUi();
                });
            confirm.interactable = valid && SiliconEraOpsPlugin.CanMutate(main);
        }

        private static void LicensePageBounds(int count, out int start, out int end)
        {
            int pages = Math.Max(1, (count + LicensePageSize - 1) / LicensePageSize);
            _licensePage = Mathf.Clamp(_licensePage, 0, pages - 1);
            start = _licensePage * LicensePageSize;
            end = Math.Min(count, start + LicensePageSize);
        }

        private static void AddLicensePager(int count)
        {
            int pages = Math.Max(1, (count + LicensePageSize - 1) / LicensePageSize);
            if (pages <= 1) return;
            var card = CreateLayoutCard(ColSubtle, 40f);
            CreateText(card.transform, string.Format(T("第 {0} / {1} 页"), _licensePage + 1, pages), 13,
                FontStyle.Bold, ColDark, TextAnchor.MiddleCenter, new Vector2(.25f, 0f), new Vector2(.75f, 1f), Vector2.zero, Vector2.zero);
            Button prev = CreateButton(card.transform, T("上一页"), ColBtn, ColDark, 13, new Vector2(0f, .5f), new Vector2(0f, .5f),
                new Vector2(8f, -15f), new Vector2(128f, 15f), delegate { _licensePage--; ScrollToStart(); RefreshUi(); });
            Button next = CreateButton(card.transform, T("下一页"), ColBtn, ColDark, 13, new Vector2(1f, .5f), new Vector2(1f, .5f),
                new Vector2(-128f, -15f), new Vector2(-8f, 15f), delegate { _licensePage++; ScrollToStart(); RefreshUi(); });
            prev.interactable = _licensePage > 0;
            next.interactable = _licensePage < pages - 1;
        }
    }
}
