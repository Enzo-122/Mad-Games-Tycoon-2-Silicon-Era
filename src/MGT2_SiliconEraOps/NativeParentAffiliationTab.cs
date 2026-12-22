using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mgt2SiliconEraOps
{
    internal static partial class NativeOpsHubWindow
    {
        private const int ParentPageSize = 8;
        private static int _parentPage;
        private static string _parentAction;
        private static long _parentActionQuote;

        private static long ParentStructureKey()
        {
            unchecked
            {
                long key = ParentAffiliationEngine.ParentId * 31L + ParentAffiliationEngine.OfferId;
                key = key * 31 + ParentAffiliationEngine.LicenseGame;
                key = key * 31 + _parentPage;
                return key * 31 + (_parentAction == null ? 0 : _parentAction.GetHashCode());
            }
        }

        private static long ParentDisplayKey(mainScript main)
        {
            unchecked
            {
                long key = main.money * 31 + ParentAffiliationEngine.CreditUsed;
                key = key * 31 + ParentAffiliationEngine.LastDividend;
                key = key * 31 + ParentAffiliationEngine.KpiDue;
                key = key * 31 + (ParentAffiliationEngine.KpiCompleted ? 1 : 0);
                return key * 31 + ParentAffiliationEngine.Misses;
            }
        }

        private static void BuildParentTab(mainScript main)
        {
            int now = SiliconEraOpsPlugin.WeekIndex(main);
            bool editable = ParentAffiliationEngine.Editable(main);
            if (!SiliconEraOpsPlugin.CanMutate(main)) AddInfoCard(T("联机模式只读"), ColWarnBg, ColWarnText);
            else if (!editable) AddInfoCard(T("无限资金模式无法签署母公司协议。"), ColWarnBg, ColWarnText);

            if (ParentAffiliationEngine.ParentId >= 0)
            {
                BuildParentContract(main, now, editable);
                return;
            }

            AddSectionTitle(T("独立工作室") + "   ·   " + Money(main, ParentAffiliationEngine.StudioValue(main)));
            AddInfoCard(T("向估值至少为你 1.8 倍且关系不低于 −10 的企业提案。资金紧张或游戏爆红时，巨头也可能发来溢价要约。"), ColCard, ColDark);
            long settlement = ParentAffiliationEngine.Settlement(main);
            if (settlement > 0L)
                AddInfoCard(string.Format(T("母公司将从并购款中支付 {0} 结清现有战略股东，避免重复分红。"), Money(main, settlement)), ColWarnBg, ColWarnText);

            int offerId = ParentAffiliationEngine.OfferId;
            int remaining = ParentAffiliationEngine.OfferUntil - now;
            if (offerId >= 0 && remaining > 0)
            {
                var bidder = StrategicEquityEngine.GetPublisher(main, offerId);
                if (bidder != null)
                {
                    long gross = ParentAffiliationEngine.OfferGross;
                    string offer = string.Format(T("{0} 的溢价要约 · 剩余 {1} 周 · 到账 {2}"),
                        bidder.GetName(), remaining, Money(main, Math.Max(0, gross - settlement)));
                    ParentActionCard(offer, "接受并购要约", "accept:" + offerId, gross - settlement,
                        editable && gross > settlement, delegate { return ParentAffiliationEngine.AcceptOffer(main, offerId); });
                    ParentActionCard(T("拒绝后本次要约失效。"), "拒绝要约", "decline:" + offerId, 0L,
                        editable, delegate { return ParentAffiliationEngine.DeclineOffer(main, offerId); });
                }
            }

            AddSectionTitle(T("可提案的母公司"));
            List<publisherScript> candidates = ParentAffiliationEngine.Candidates(main);
            if (candidates.Count == 0)
            {
                AddInfoCard(T("当前暂无符合条件的母公司。"), ColCard, ColMuted);
                return;
            }

            bool cooling = now < ParentAffiliationEngine.ProposalCooldown;
            if (cooling)
                AddInfoCard(string.Format(T("距离可再次提案还有 {0} 周。"), ParentAffiliationEngine.ProposalCooldown - now), ColWarnBg, ColWarnText);
            long net = ParentAffiliationEngine.GrossQuote(main, false) - settlement;
            int pages = (candidates.Count + ParentPageSize - 1) / ParentPageSize;
            _parentPage = Mathf.Clamp(_parentPage, 0, pages - 1);
            int start = _parentPage * ParentPageSize;
            for (int i = start; i < Math.Min(candidates.Count, start + ParentPageSize); i++)
            {
                var company = candidates[i];
                int id = company.myID;
                string quote = string.Format(T("{0} · 估值 {1} · 关系 {2:0} · 到账 {3}"),
                    company.GetName(), Money(main, ParentAffiliationEngine.CompanyValue(company)),
                    company.GetRelation(), Money(main, Math.Max(0L, net)));
                ParentActionCard(quote, "提交并购提案", "apply:" + id, net, editable && !cooling && net > 0,
                    delegate { return ParentAffiliationEngine.Apply(main, id); });
            }
            if (pages > 1)
            {
                var card = CreateLayoutCard(ColCard, 40f);
                CreateText(card.transform, (_parentPage + 1) + " / " + pages, 12, FontStyle.Normal, ColDark,
                    TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                CreateButton(card.transform, T("上一页"), ColBtn, ColDark, 12, new Vector2(0f, .5f), new Vector2(0f, .5f),
                    new Vector2(12f, -15f), new Vector2(122f, 15f), delegate { ChangeParentPage(-1); }).interactable = _parentPage > 0;
                CreateButton(card.transform, T("下一页"), ColBtn, ColDark, 12, new Vector2(1f, .5f), new Vector2(1f, .5f),
                    new Vector2(-122f, -15f), new Vector2(-12f, 15f), delegate { ChangeParentPage(1); }).interactable = _parentPage < pages - 1;
            }
        }

        private static void ChangeParentPage(int delta)
        {
            _parentPage += delta;
            ResetConfirmation();
            ScrollToStart();
            RefreshUi();
        }

        private static void BuildParentContract(mainScript main, int now, bool editable)
        {
            var parent = ParentAffiliationEngine.Parent(main);
            string name = parent == null ? "#" + ParentAffiliationEngine.ParentId : parent.GetName();
            AddSectionTitle(string.Format(T("{0} 的全资子公司"), name));
            AddInfoCard(string.Format(T("周净盈利分红 {0}% · 上周分红 {1} · 首发热度 +{2} · 六周渠道销量 +{3}%"),
                ParentAffiliationEngine.DividendRate, Money(main, ParentAffiliationEngine.LastDividend),
                ParentAffiliationEngine.LaunchHype, ParentAffiliationEngine.ChannelRate), ColGoodBg, ColGoodText);
            AddInfoCard(string.Format(T("剩余无息信用额度 {0} · 赎身时归还已借款 {1}"),
                Money(main, ParentAffiliationEngine.CreditLimit - ParentAffiliationEngine.CreditUsed),
                Money(main, ParentAffiliationEngine.CreditUsed)), ColCard, ColDark);
            if (!ParentAffiliationEngine.Active(main, parent))
                AddInfoCard(T("母公司已停止运营支持。你仍可通过管理层收购结束协议。"), ColWarnBg, ColWarnText);
            if (ParentAffiliationEngine.Misses >= 2)
                AddInfoCard(T("连续未达标，董事会已暂停宣发与渠道补贴。完成下次考核可恢复。"), ColWarnBg, ColWarnText);

            int platformId = ParentAffiliationEngine.KpiPlatform;
            string goal = T("发售一部评分至少 78% 的新作");
            if (platformId >= 0 && main.arrayPlatformsScripts != null)
                foreach (var platform in main.arrayPlatformsScripts)
                    if (platform != null && platform.myID == platformId)
                    {
                        goal = string.Format(T("首发同步登陆 {0}"), platform.GetName());
                        break;
                    }
            if (ParentAffiliationEngine.KpiCompleted)
                AddInfoCard(string.Format(T("本轮考核已达标，下一轮将在 {0} 周后开始。"),
                    Math.Max(0, ParentAffiliationEngine.KpiDue - now)), ColGoodBg, ColGoodText);
            else AddInfoCard(string.Format(T("董事会考核 · {0} · 剩余 {1} 周 · 研发补贴 {2}"),
                goal, Math.Max(0, ParentAffiliationEngine.KpiDue - now), Money(main, ParentAffiliationEngine.KpiReward)), ColCard, ColDark);

            var flagship = CrowdfundingEngine.FindGameById(main, ParentAffiliationEngine.LicenseIp) ?? ParentAffiliationEngine.Flagship(main);
            if (flagship != null)
            {
                var assigned = CrowdfundingEngine.FindGameById(main, ParentAffiliationEngine.LicenseGame);
                if (assigned != null)
                    AddInfoCard(string.Format(T("《{0}》已获《{1}》联动授权，首发额外热度 +12。"),
                        assigned.GetNameSimple(), flagship.GetNameSimple()), ColGoodBg, ColGoodText);
                else if (now < ParentAffiliationEngine.NextLicense)
                    AddInfoCard(string.Format(T("《{0}》联动授权还有 {1} 周刷新。"), flagship.GetNameSimple(),
                        ParentAffiliationEngine.NextLicense - now), ColCard, ColDark);
                else if (main.games_ != null && main.games_.arrayGamesScripts != null)
                    foreach (var project in main.games_.arrayGamesScripts)
                    {
                        if (!ParentAffiliationEngine.OwnRelease(project) || !project.inDevelopment) continue;
                        var selected = project;
                        string details = string.Format(T("《{0}》与《{1}》联合开发 · 首发额外热度 +12"),
                            selected.GetNameSimple(), flagship.GetNameSimple());
                        ParentActionCard(details, "申请 IP 联动", "license:" + selected.myID, 0L,
                            editable && ParentAffiliationEngine.Active(main, parent), delegate { return ParentAffiliationEngine.License(main, selected); });
                    }
            }

            AddInfoCard(string.Format(T("赎身估值按当前估值的 1.50 倍计算，最低为签约注资总额 {0}。"),
                Money(main, ParentAffiliationEngine.BuyoutFloor)), ColCard, ColDark);
            long price = ParentAffiliationEngine.MboQuote(main);
            ParentActionCard(string.Format(T("含信用借款的赎身对价 {0}"), Money(main, price)),
                "管理层收购", "mbo", price, editable && main.money >= price, delegate { return ParentAffiliationEngine.BuyOut(main); });
        }

        private static void ParentActionCard(string details, string label, string key, long quote, bool enabled, Func<string> execute)
        {
            bool confirmed = _parentAction == key && _parentActionQuote == quote;
            var card = CreateLayoutCard(ColCard, 48f);
            CreateText(card.transform, details, 13, FontStyle.Normal, ColDark, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.one, new Vector2(12f, 4f), new Vector2(confirmed ? -252f : -154f, -4f));
            var button = CreateButton(card.transform, T(confirmed ? "确认操作" : label), confirmed ? ColBtnWarn : ColBtn, ColDark, 12,
                new Vector2(1f, .5f), new Vector2(1f, .5f), new Vector2(-146f, -16f), new Vector2(-12f, 16f),
                delegate
                {
                    if (confirmed)
                    {
                        ResetConfirmation();
                        string message = execute();
                        _noticeText = T(string.IsNullOrEmpty(message) ? "协议操作已完成。" : message);
                    }
                    else
                    {
                        _parentAction = key;
                        _parentActionQuote = quote;
                    }
                    RefreshUi();
                });
            button.interactable = enabled;
            if (confirmed) AddCancelButton(card.transform);
        }
    }
}
