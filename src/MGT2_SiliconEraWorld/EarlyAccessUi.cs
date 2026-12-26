using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Mgt2SiliconEraWorld
{
    internal static partial class NativeWorldHubWindow
    {
        private const int EaHistoryCount = 12;
        private static int _eaAbandonId = -1, _eaAbandonSession = -1;
        private static int _eaProjectFrame = -1, _eaProjectSession = -1;
        private static mainScript _eaProjectMain;
        private static List<taskGame> _eaProjects;

        internal static void ResetEarlyAccessUi()
        {
            _eaAbandonId = _eaAbandonSession = -1;
            _eaProjectFrame = _eaProjectSession = -1;
            _eaProjectMain = null;
            _eaProjects = null;
        }

        private static List<taskGame> EarlyAccessUiProjects(mainScript main)
        {
            if (_eaProjectFrame != Time.frameCount || _eaProjectSession != WorldState.SessionGeneration ||
                _eaProjectMain != main || _eaProjects == null)
            {
                _eaProjectFrame = Time.frameCount;
                _eaProjectSession = WorldState.SessionGeneration;
                _eaProjectMain = main;
                _eaProjects = EarlyAccessEngine.FindProjects(main);
            }
            return _eaProjects;
        }

        private static string EaText(string zh, string en)
        {
            return OpinionEngine.CommunityCopy(zh, en);
        }

        private static int EaConfirmation
        {
            get { return _eaAbandonSession == WorldState.SessionGeneration ? _eaAbandonId : -1; }
        }

        private static long EarlyAccessStructureKey(mainScript main)
        {
            unchecked
            {
                long key = EarlyAccessEngine.Enabled ? 1 : 0;
                key = key * 31 + EaConfirmation;
                key = key * 31 + (Commerce.CanAct(main) ? 1 : 0);
                key = key * 31 + (EarlyAccessEngine.SalesAvailable ? 1 : 0);
                key = key * 31 + (main != null && main.year >= EarlyAccessEngine.UnlockYear ? 1 : 0);
                foreach (var task in EarlyAccessUiProjects(main))
                    if (EarlyAccessEngine.IsCandidate(main, task)) key = key * 61 + task.gS_.myID + 1;
                int history = 0;
                foreach (var record in EarlyAccessEngine.RecentRecords())
                {
                    if (record.Status != EarlyAccessStatus.Active && ++history > EaHistoryCount) break;
                    key = key * 61 + record.GameId;
                    key = key * 31 + (int)record.Status;
                }
                return key;
            }
        }

        private static long EarlyAccessDisplayKey(mainScript main)
        {
            unchecked
            {
                long key = EarlyAccessEngine.Revision;
                key = key * 31 + EarlyAccessEngine.UnlockYear;
                key = key * 31 + EarlyAccessEngine.CreditWeeksRemaining(main);
                foreach (var task in EarlyAccessUiProjects(main))
                    if (EarlyAccessEngine.IsCandidate(main, task))
                    {
                        key = key * 31 + Mathf.RoundToInt(task.GetProzent());
                        key = key * 31 + EarlyAccessEngine.Quote(task.gS_, EarlyAccessPrice.Full);
                    }
                return key;
            }
        }

        private static void BuildEarlyAccessTab(mainScript main)
        {
            AddSectionTitle(EaText("抢先体验（EA）", "Early Access"));
            AddInfoCard(EaText(
                "35%–85% 的付费自研项目可提前发行。继续在研发室开发，数字收入每周结算，正式版首月折抵部分重复购买。",
                "Paid in-house games at 35%–85% can launch Early Access. Development continues in the dev room, digital revenue arrives weekly, and 1.0 sales account for some Early Access copies in the first four weeks."),
                ColInfoBg, ColDark, 58f);

            int penalty = EarlyAccessEngine.CreditWeeksRemaining(main);
            if (penalty > 0)
                AddInfoCard(string.Format(CultureInfo.CurrentCulture,
                    EaText("跑路前科还有 {0} 周。期间抢先体验和众筹转化率降低 50%。",
                        "Abandonment penalty lasts another {0} weeks. Early Access and crowdfunding conversions are halved."), penalty),
                    ColWarnBg, ColWarnText, 48f);

            string unavailable = EaUnavailable(main);
            if (unavailable != null)
                AddInfoCard(unavailable, ColWarnBg, ColWarnText, 50f);

            bool foundCandidate = false;
            foreach (var task in EarlyAccessUiProjects(main))
                if (EarlyAccessEngine.IsCandidate(main, task))
                {
                    foundCandidate = true;
                    BuildEaCandidate(main, task, unavailable == null);
                }
            if (!foundCandidate && unavailable == null)
                AddInfoCard(EaText("目前没有进度在 35%–85% 的可参与自研项目。", "There are no eligible projects between 35% and 85% complete."),
                    ColCard, ColMuted, 45f);

            int history = 0;
            bool addHistoryTitle = true;
            foreach (var record in EarlyAccessEngine.RecentRecords())
            {
                if (record.Status != EarlyAccessStatus.Active)
                {
                    if (++history > EaHistoryCount) break;
                    if (addHistoryTitle)
                    {
                        AddSectionTitle(EaText("近期结案", "Recent campaigns"));
                        addHistoryTitle = false;
                    }
                }
                BuildEaRecord(main, record);
            }
        }

        private static string EaUnavailable(mainScript main)
        {
            if (!EarlyAccessEngine.Enabled)
                return EaText("F1 设置已暂停开启新的抢先体验，现有发行照常结算。", "New Early Access campaigns are paused in F1 settings. Existing campaigns still settle.");
            if (!Commerce.CanAct(main))
                return EaText("抢先体验操作仅在单机有限资金存档中开放。", "Early Access actions require a single-player game with limited funds.");
            if (!EarlyAccessEngine.SalesAvailable || !EarlyAccessEngine.CanAbandon(main))
                return EaText("原版结算接口未能加载，暂时无法开启抢先体验。", "The game's sales or cancellation hook is unavailable. New campaigns are paused.");
            if (main.year < EarlyAccessEngine.UnlockYear)
                return string.Format(CultureInfo.CurrentCulture, EaText("抢先体验将在 {0} 年开放。", "Early Access unlocks in {0}."), EarlyAccessEngine.UnlockYear);
            return null;
        }

        private static void BuildEaCandidate(mainScript main, taskGame task, bool available)
        {
            gameScript game = task.gS_;
            var card = CreateLayoutCard(ColCard, 98f);
            EaCardText(card.transform, game.GetNameSimple() + " · " + Mathf.RoundToInt(task.GetProzent()) + "%", 14, FontStyle.Bold, 8f, 33f);
            EaCardText(card.transform, EaText("折价最易获客；未完成就收原价，停更更易引发退款。",
                "Discounts appeal to more buyers. Full-price campaigns face more refund pressure when updates stall."), 12, FontStyle.Normal, 33f, 56f);
            for (int i = 0; i < 3; i++)
            {
                EarlyAccessPrice price = (EarlyAccessPrice)i;
                string label = EarlyAccessEngine.PriceLabel(price) + " · " + main.GetMoney(EarlyAccessEngine.Quote(game, price), true);
                var button = CreateButton(card.transform, label, i == 2 ? ColBtn : ColBtnGreen, i == 2 ? ColDark : Color.white, 12,
                    new Vector2(i / 3f, 0f), new Vector2((i + 1) / 3f, 0f), new Vector2(i == 0 ? 12f : 5f, 8f),
                    new Vector2(i == 2 ? -12f : -5f, 38f), delegate
                    {
                        _noticeText = EarlyAccessEngine.Start(main, task, price)
                            ? EaText("抢先体验已开启，研发继续。", "Early Access is live. Development continues.")
                            : EaText("项目已不满足抢先体验条件。", "This project is no longer eligible for Early Access.");
                        RefreshUi();
                    });
                button.interactable = available;
            }
        }

        private static void BuildEaRecord(mainScript main, EarlyAccessRecord record)
        {
            bool active = record.Status == EarlyAccessStatus.Active;
            bool confirm = active && EaConfirmation == record.GameId;
            gameScript game = active ? EarlyAccessEngine.FindGame(main, record.GameId) : null;
            var card = CreateLayoutCard(ColCard, confirm ? 153f : active ? 127f : 85f);
            EaCardText(card.transform, record.Name + " · " + EaStatus(record.Status), 14, FontStyle.Bold, 6f, 31f);
            string totals = string.Format(CultureInfo.CurrentCulture,
                EaText("{0} · {1} 周 · {2:N0} 份 · 回款 {3} · 退款 {4}",
                    "{0} · {1} weeks · {2:N0} copies · Revenue {3} · Refunds {4}"),
                EarlyAccessEngine.PriceLabel(record.Price), record.Weeks, record.Units, main.GetMoney(record.Revenue, true),
                main.GetMoney(record.Refunds, true));
            EaCardText(card.transform, totals, 12, FontStyle.Normal, 30f, 55f);
            if (!active)
            {
                if (record.BonusPercent > 0)
                    EaCardText(card.transform, string.Format(CultureInfo.CurrentCulture,
                        EaText("1.0 发售前六周周销量加成 +{0}%", "1.0 sales bonus for the first six weeks: +{0}%"),
                        record.BonusPercent), 12, FontStyle.Normal, 53f, 78f);
                return;
            }
            string current = string.Format(CultureInfo.CurrentCulture,
                EaText("上周进度 {0:0}% · 本周已售 {1:N0} 份 · 连续停滞 {2} 周 / 48",
                    "Progress at settlement {0:0}% · Latest weekly sales {1:N0} · Consecutive stalled weeks {2} / 48"),
                record.LastProgress, record.LastUnits, record.Stalled);
            EaCardText(card.transform, current, 12, FontStyle.Normal, 54f, 77f);
            if (confirm)
                EaCardText(card.transform, EaText("停止更新将扣除平台退款、造成掉粉，并留下 96 周信用惩罚。",
                    "Abandoning triggers refunds, costs fans and carries a 96-week credibility penalty."), 12, FontStyle.Normal, 80f, 106f);
            string action = confirm ? EaText("确认终止更新", "Confirm abandonment") :
                EaText("终止更新并跑路", "Abandon Early Access");
            var abandon = CreateButton(card.transform, action, confirm ? ColBtnActive : ColBtn, confirm ? Color.white : ColDark, 12,
                Vector2.zero, Vector2.zero, new Vector2(12f, 8f), new Vector2(226f, 38f), delegate
                {
                    if (confirm)
                    {
                        try
                        {
                            _noticeText = EarlyAccessEngine.Abandon(main, record.GameId)
                                ? EaText("抢先体验已终止，平台退款已结算。", "Early Access ended and storefront refunds were settled.")
                                : EaText("当前无法终止该项目的抢先体验。", "This campaign cannot be ended right now.");
                        }
                        catch (Exception ex)
                        {
                            if (SiliconEraWorldPlugin.Log != null) SiliconEraWorldPlugin.Log.LogWarning("Early Access UI cancellation: " + ex.Message);
                            _noticeText = EaText("原版取消项目时出现错误。", "The game reported an error while cancelling the project.");
                        }
                        _eaAbandonId = -1;
                    }
                    else
                    {
                        _eaAbandonId = record.GameId;
                        _eaAbandonSession = WorldState.SessionGeneration;
                    }
                    RefreshUi();
                });
            abandon.interactable = EarlyAccessEngine.CanAbandon(main) && (game == null || !game.isOnMarket);
            if (confirm)
                CreateButton(card.transform, EaText("返回", "Go back"), ColBtn, ColDark, 12, Vector2.zero, Vector2.zero,
                    new Vector2(236f, 8f), new Vector2(386f, 38f), delegate { _eaAbandonId = -1; RefreshUi(); });
        }

        private static string EaStatus(EarlyAccessStatus status)
        {
            switch (status)
            {
                case EarlyAccessStatus.Active: return EaText("抢先体验中", "In Early Access");
                case EarlyAccessStatus.Hit: return EaText("神级转正", "Acclaimed 1.0 launch");
                case EarlyAccessStatus.Flop: return EaText("画饼翻车", "Disappointing 1.0 launch");
                case EarlyAccessStatus.Abandoned: return EaText("已放弃更新", "Abandoned");
                default: return EaText("已发布 1.0", "Released 1.0");
            }
        }

        private static void EaCardText(Transform parent, string text, int size, FontStyle style, float top, float bottom)
        {
            CreateText(parent, text, size, style, ColDark, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(12f, -bottom), new Vector2(-12f, -top));
        }
    }
}



