using SiliconEra.UI;
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Mgt2HardwareSuite
{
    /// <summary>
    /// Integrates MGT2 Hardware Suite directly into the original mod author's native UIs:
    /// 1. NativeLaptopWindow::BuildDesignTab — pick self-developed CPU/RAM/Storage/Screen/Battery
    ///    directly while designing a laptop, with live preview & auto-binding on StartDevelopment.
    /// 2. Menu_Dev_KonsoleMain::Init — native button inside the Hardware Engineering Room menu.
    /// 3. MGT2NativeHub.HubPanel::TabBusiness — native entry row in the Hub business tab.
    /// </summary>
    public static class NativeUiIntegration
    {
        private static readonly LaptopPartLinks _draftLinks = new LaptopPartLinks { laptopId = -999999 };

        // Reflection cache for Mgt2HardwareNativeUI
        private static Type _tNativeLaptopWin;
        private static Type _tNativeThemeKit;
        private static FieldInfo _fBodyParent;
        private static MethodInfo _mLaptopRebuild;
        private static MethodInfo _mLaptopMakeRow;
        private static MethodInfo _mLaptopClose;
        private static PropertyInfo _pLaptopIsOpen;

        private static MethodInfo _mCreatePanel;
        private static MethodInfo _mCreateText;
        private static MethodInfo _mCreateButton;
        private static FieldInfo _fColCardBg;
        private static FieldInfo _fColSubtleBg;
        private static FieldInfo _fColBtnNormal;
        private static FieldInfo _fColBtnActive;
        private static FieldInfo _fColTextDark;
        private static FieldInfo _fColTextMuted;
        private static FieldInfo _fColInfoText;
        private static FieldInfo _fColGoodText;

        // Reflection cache for MGT2NativeHub
        private static MethodInfo _mHubRow;

        public static void ClearDraftLinks()
        {
            for (int i = 0; i < HardwareSuiteState.AllCategories.Length; i++)
                _draftLinks.Set(HardwareSuiteState.AllCategories[i], "");
            LaptopBridge.SetActiveDraftLinks(null, null);
        }

        public static void ApplyDynamicHooks(Harmony harmony)
        {
            if (harmony == null) return;
            const BindingFlags bf = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

            // 1. Hardware Engineering Room Menu entry (Priority.Low so it runs after LaptopBiz & HardwareNativeUI)
            try
            {
                var mKonsoleMainInit = typeof(Menu_Dev_KonsoleMain).GetMethod("Init", bf, null, new[] { typeof(roomScript) }, null);
                var mPostKm = typeof(NativeUiIntegration).GetMethod("Postfix_KonsoleMainInit", bf);
                if (mKonsoleMainInit != null && mPostKm != null)
                {
                    var hm = new HarmonyMethod(mPostKm) { priority = Priority.Low, after = new[] { "mgt2.laptopbiz", "mgt2.hardware.nativeui" } };
                    harmony.Patch(mKonsoleMainInit, null, hm);
                }
            }
            catch (Exception ex)
            {
                HardwareSuitePlugin.LogWarn("KonsoleMain hook warning: " + ex.Message);
            }

            // Discover mod assemblies
            var asms = AppDomain.CurrentDomain.GetAssemblies();
            Type tLaptopApi = null;
            Type tHubPanel = null;

            for (int i = 0; i < asms.Length; i++)
            {
                var a = asms[i];
                if (_tNativeLaptopWin == null) _tNativeLaptopWin = a.GetType("Mgt2HardwareNativeUI.NativeLaptopWindow");
                if (_tNativeThemeKit == null) _tNativeThemeKit = a.GetType("Mgt2HardwareNativeUI.NativeThemeKit");
                if (tLaptopApi == null) tLaptopApi = a.GetType("LaptopBiz.LaptopApi");
                if (tHubPanel == null) tHubPanel = a.GetType("MGT2NativeHub.HubPanel");
            }

            // 2. Hook LaptopApi::Draft and StartDevelopment for live preview & auto-binding
            if (tLaptopApi != null)
            {
                try
                {
                    var mDraft = tLaptopApi.GetMethod("Draft", bf);
                    if (mDraft != null)
                    {
                        var postDraft = typeof(NativeUiIntegration).GetMethod("Postfix_LaptopApiDraft", bf);
                        harmony.Patch(mDraft, null, new HarmonyMethod(postDraft));
                    }
                    var mStartDev = tLaptopApi.GetMethod("StartDevelopment", bf);
                    if (mStartDev != null)
                    {
                        var postStart = typeof(NativeUiIntegration).GetMethod("Postfix_LaptopApiStartDev", bf);
                        harmony.Patch(mStartDev, null, new HarmonyMethod(postStart));
                    }
                }
                catch (Exception ex)
                {
                    HardwareSuitePlugin.LogWarn("LaptopApi hook warning: " + ex.Message);
                }
            }

            // 3. Hook NativeLaptopWindow::BuildDesignTab to inject native self-developed part selector
            if (_tNativeLaptopWin != null && _tNativeThemeKit != null)
            {
                try
                {
                    _fBodyParent = _tNativeLaptopWin.GetField("_bodyParent", bf);
                    _mLaptopRebuild = _tNativeLaptopWin.GetMethod("Rebuild", bf);
                    _mLaptopMakeRow = _tNativeLaptopWin.GetMethod("MakeRow", bf);
                    _mLaptopClose = _tNativeLaptopWin.GetMethod("Close", bf);
                    _pLaptopIsOpen = _tNativeLaptopWin.GetProperty("IsOpen", bf);

                    _mCreatePanel = _tNativeThemeKit.GetMethod("CreatePanel", bf);
                    _mCreateText = _tNativeThemeKit.GetMethod("CreateText", bf);
                    _mCreateButton = _tNativeThemeKit.GetMethod("CreateButton", bf);
                    _fColCardBg = _tNativeThemeKit.GetField("ColCardBg", bf);
                    _fColSubtleBg = _tNativeThemeKit.GetField("ColSubtleBg", bf);
                    _fColBtnNormal = _tNativeThemeKit.GetField("ColBtnNormal", bf);
                    _fColBtnActive = _tNativeThemeKit.GetField("ColBtnActive", bf);
                    _fColTextDark = _tNativeThemeKit.GetField("ColTextDark", bf);
                    _fColTextMuted = _tNativeThemeKit.GetField("ColTextMuted", bf);
                    _fColInfoText = _tNativeThemeKit.GetField("ColInfoText", bf);
                    _fColGoodText = _tNativeThemeKit.GetField("ColGoodText", bf);

                    var mBuildDesign = _tNativeLaptopWin.GetMethod("BuildDesignTab", bf);
                    if (mBuildDesign != null)
                    {
                        var postBuild = typeof(NativeUiIntegration).GetMethod("Postfix_BuildDesignTab", bf);
                        harmony.Patch(mBuildDesign, null, new HarmonyMethod(postBuild));
                    }
                }
                catch (Exception ex)
                {
                    HardwareSuitePlugin.LogWarn("NativeLaptopWindow hook warning: " + ex.Message);
                }
            }

            // 4. Hook MGT2NativeHub.HubPanel::TabBusiness
            if (tHubPanel != null)
            {
                try
                {
                    _mHubRow = tHubPanel.GetMethod("Row", bf, null, new[] { typeof(string), typeof(string), typeof(string) }, null);
                    var mTabBiz = tHubPanel.GetMethod("TabBusiness", bf);
                    if (mTabBiz != null && _mHubRow != null)
                    {
                        var postBiz = typeof(NativeUiIntegration).GetMethod("Postfix_HubTabBusiness", bf);
                        harmony.Patch(mTabBiz, null, new HarmonyMethod(postBiz));
                    }
                }
                catch (Exception ex)
                {
                    HardwareSuitePlugin.LogWarn("NativeHub hook warning: " + ex.Message);
                }
            }
        }

        // ==================== LAPTOP API LIVE PREVIEW & AUTO-BIND ====================

        private static bool IsNativeLaptopWindowOpen()
        {
            if (_pLaptopIsOpen == null) return false;
            try { return Convert.ToBoolean(_pLaptopIsOpen.GetValue(null, null)); }
            catch { return false; }
        }

        private static void SanitizeDraftLinks(HardwareSuiteState state)
        {
            if (state == null) return;
            for (int i = 0; i < HardwareSuiteState.AllCategories.Length; i++)
            {
                var cat = HardwareSuiteState.AllCategories[i];
                string pid = _draftLinks.Get(cat);
                if (string.IsNullOrEmpty(pid)) continue;
                var p = state.FindProduct(cat, pid);
                if (p == null || p.researchWeeksLeft > 0 || p.discontinued || p.design == null || p.design.market != PartMarket.Consumer)
                {
                    _draftLinks.Set(cat, "");
                }
            }
        }

        private static void Postfix_LaptopApiDraft(object __result)
        {
            try
            {
                if (__result == null) return;
                var plugin = HardwareSuitePlugin.Instance;
                if (plugin == null || !plugin.IsGameReady || plugin.State == null) return;
                if (!IsNativeLaptopWindowOpen()) return;

                SanitizeDraftLinks(plugin.State);
                if (_draftLinks.AnyLinked())
                {
                    LaptopBridge.SetActiveDraftLinks(__result, _draftLinks);
                }
                else
                {
                    LaptopBridge.SetActiveDraftLinks(null, null);
                }
            }
            catch { }
        }

        private static void Postfix_LaptopApiStartDev(bool __result, ref int productId)
        {
            try
            {
                if (!__result || productId < 0 || !IsNativeLaptopWindowOpen()) return;
                var plugin = HardwareSuitePlugin.Instance;
                if (plugin == null || !plugin.IsGameReady || plugin.State == null) return;

                SanitizeDraftLinks(plugin.State);
                if (!_draftLinks.AnyLinked()) return;

                int realLaptopId = LaptopBridge.GetRealLaptopIdByListIndex(productId);
                if (realLaptopId < 0) return;

                var saved = plugin.State.GetLaptopLinks(realLaptopId, true);
                int count = 0;
                for (int i = 0; i < HardwareSuiteState.AllCategories.Length; i++)
                {
                    var cat = HardwareSuiteState.AllCategories[i];
                    string pid = _draftLinks.Get(cat);
                    saved.Set(cat, pid);
                    if (!string.IsNullOrEmpty(pid)) count++;
                }

                ClearDraftLinks();
                if (count > 0)
                {
                    HardwareSuitePlugin.Notify(HardwareText.Get("新笔记本立项成功，已自动装配 ") + count + HardwareText.Get(" 项自研全家桶配件！"));
                }
            }
            catch (Exception ex)
            {
                HardwareSuitePlugin.LogWarn("Postfix_LaptopApiStartDev error: " + ex.Message);
            }
        }

        // ==================== NATIVE LAPTOP DESIGN TAB INJECTION ====================

        private static Color GetThemeColor(FieldInfo f, Color fallback)
        {
            if (f == null) return fallback;
            try { return (Color)f.GetValue(null); }
            catch { return fallback; }
        }

        private static GameObject CallCreatePanel(Transform parent, Color col, bool border)
        {
            return _mCreatePanel != null ? (GameObject)_mCreatePanel.Invoke(null, new object[] { parent, col, border }) : null;
        }

        private static GameObject CallCreateText(Transform parent, string text, int fontSize, FontStyle style, Color col, TextAnchor anchor)
        {
            return _mCreateText != null ? (GameObject)_mCreateText.Invoke(null, new object[] { parent, text, fontSize, style, col, anchor }) : null;
        }

        private static Button CallCreateButton(Transform parent, string text, Color bg, Color fg, UnityAction onClick, float width, float height, int fontSize)
        {
            return _mCreateButton != null ? (Button)_mCreateButton.Invoke(null, new object[] { parent, text, bg, fg, onClick, width, height, fontSize }) : null;
        }

        private static GameObject CallMakeRow(Transform parent, float spacing)
        {
            return _mLaptopMakeRow != null ? (GameObject)_mLaptopMakeRow.Invoke(null, new object[] { parent, spacing }) : null;
        }

        private static void TriggerLaptopRebuild()
        {
            try
            {
                if (_mLaptopRebuild != null) _mLaptopRebuild.Invoke(null, null);
            }
            catch { }
        }

        private static List<HardwareProduct> GetEligibleConsumerParts(HardwareSuiteState state, PartCategory cat)
        {
            var list = new List<HardwareProduct>();
            var st = state.GetCategory(cat);
            for (int i = st.products.Count - 1; i >= 0; i--)
            {
                var p = st.products[i];
                if (p != null && p.design != null && p.researchWeeksLeft == 0 && !p.discontinued && p.design.market == PartMarket.Consumer)
                {
                    list.Add(p);
                }
            }
            return list;
        }

        public static long GetDraftUiKey()
        {
            unchecked
            {
                ulong h = 14695981039346656037UL;
                var plugin = HardwareSuitePlugin.Instance;
                var state = plugin != null && plugin.IsGameReady ? plugin.State : null;
                h = (h ^ (state != null ? 1UL : 0UL)) * 1099511628211UL;
                if (state == null) return (long)h;
                SanitizeDraftLinks(state);
                for (int i = 0; i < HardwareSuiteState.AllCategories.Length; i++)
                {
                    var cat = HardwareSuiteState.AllCategories[i];
                    string curId = _draftLinks.Get(cat) ?? "";
                    for (int c = 0; c < curId.Length; c++)
                        h = (h ^ curId[c]) * 1099511628211UL;
                    h = (h ^ 0xFFUL) * 1099511628211UL;
                    var eligible = GetEligibleConsumerParts(state, cat);
                    h = (h ^ (ulong)eligible.Count) * 1099511628211UL;
                    var curProd = !string.IsNullOrEmpty(curId) ? state.FindProduct(cat, curId) : null;
                    if (curProd != null)
                    {
                        h = (h ^ (ulong)curProd.stock) * 1099511628211UL;
                        string nm = curProd.design != null ? (curProd.design.name ?? "") : "";
                        for (int c = 0; c < nm.Length; c++)
                            h = (h ^ nm[c]) * 1099511628211UL;
                    }
                }
                return (long)h;
            }
        }

        public static long GetDraftStructureKey()
        {
            unchecked
            {
                ulong h = 14695981039346656037UL;
                var plugin = HardwareSuitePlugin.Instance;
                var state = plugin != null && plugin.IsGameReady ? plugin.State : null;
                h = (h ^ (state != null ? 1UL : 0UL)) * 1099511628211UL;
                if (state == null) return (long)h;
                SanitizeDraftLinks(state);
                bool anyAvail = false;
                for (int i = 0; i < HardwareSuiteState.AllCategories.Length; i++)
                {
                    var cat = HardwareSuiteState.AllCategories[i];
                    var eligible = GetEligibleConsumerParts(state, cat);
                    bool hasElig = eligible.Count > 0;
                    if (hasElig) anyAvail = true;
                    string curId = _draftLinks.Get(cat);
                    bool hasCur = !string.IsNullOrEmpty(curId) && state.FindProduct(cat, curId) != null;
                    h = (h ^ (hasElig ? 1UL : 0UL)) * 1099511628211UL;
                    h = (h ^ (hasCur ? 2UL : 0UL)) * 1099511628211UL;
                }
                h = (h ^ (anyAvail ? 4UL : 0UL)) * 1099511628211UL;
                return (long)h;
            }
        }

        private static void Postfix_BuildDesignTab()
        {
            try
            {
                var plugin = HardwareSuitePlugin.Instance;
                if (plugin == null || plugin.State == null || !plugin.IsGameReady) return;
                if (_fBodyParent == null || _mCreatePanel == null || _mCreateText == null || _mCreateButton == null) return;

                var bodyParent = _fBodyParent.GetValue(null) as RectTransform;
                if (bodyParent == null) return;

                SanitizeDraftLinks(plugin.State);

                Color colCard = GetThemeColor(_fColCardBg, new Color(0.95f, 0.96f, 0.98f, 1f));
                Color colBtnNorm = GetThemeColor(_fColBtnNormal, new Color(0.86f, 0.89f, 0.94f, 1f));
                Color colBtnAct = GetThemeColor(_fColBtnActive, new Color(0.18f, 0.45f, 0.72f, 1f));
                Color colTextDark = GetThemeColor(_fColTextDark, new Color(0.12f, 0.16f, 0.22f, 1f));
                Color colTextMuted = GetThemeColor(_fColTextMuted, new Color(0.42f, 0.47f, 0.54f, 1f));
                Color colInfo = GetThemeColor(_fColInfoText, new Color(0.10f, 0.35f, 0.65f, 1f));
                Color colGood = GetThemeColor(_fColGoodText, new Color(0.06f, 0.45f, 0.24f, 1f));

                var card = CallCreatePanel(bodyParent, colCard, true);
                if (card == null) return;
                card.name = "HardwareSuite_DirectSelectCard";

                var vlg = UiPool.Add<VerticalLayoutGroup>(card);
                if (UiPool.NeedsLayout(vlg.gameObject)) vlg.padding = new RectOffset(12, 12, 10, 10);
                vlg.spacing = 6f;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true;

                // Header row with title & quick action buttons
                var headRow = CallMakeRow(card.transform, 8f);
                var titleGo = CallCreateText(headRow.transform, HardwareText.Get("<b>★ 自研全家桶核心配件直选</b>（与上方自研显卡叠加，立项自动装配并实时预览）"), 14, FontStyle.Bold, colInfo, TextAnchor.MiddleLeft);
                if (titleGo != null)
                {
                    var le = UiPool.Add<LayoutElement>(titleGo);
                    le.flexibleWidth = 1f;
                }

                CallCreateButton(headRow.transform, HardwareText.Get("一键选最强"), colBtnAct, Color.white, () =>
                {
                    for (int i = 0; i < HardwareSuiteState.AllCategories.Length; i++)
                    {
                        var cat = HardwareSuiteState.AllCategories[i];
                        var list = GetEligibleConsumerParts(plugin.State, cat);
                        HardwareProduct best = null;
                        float bestScore = -1f;
                        for (int k = 0; k < list.Count; k++)
                        {
                            float sc = HardwareBusiness.EffectivePerformance(list[k]);
                            if (sc > bestScore) { bestScore = sc; best = list[k]; }
                        }
                        if (best != null) _draftLinks.Set(cat, best.id);
                    }
                    TriggerLaptopRebuild();
                }, 96f, 26f, 12);

                CallCreateButton(headRow.transform, HardwareText.Get("恢复全外购"), colBtnNorm, colTextDark, () =>
                {
                    ClearDraftLinks();
                    TriggerLaptopRebuild();
                }, 92f, 26f, 12);

                CallCreateButton(headRow.transform, HardwareText.Get("配件研发中心"), colBtnNorm, colInfo, () =>
                {
                    if (_mLaptopClose != null)
                    {
                        try { _mLaptopClose.Invoke(null, null); } catch { }
                    }
                    HardwareSuitePlugin.OpenPanel();
                }, 102f, 26f, 12);

                // Per-category selection rows (CPU / RAM / Storage / Screen / Battery)
                bool anyAvailable = false;
                for (int i = 0; i < HardwareSuiteState.AllCategories.Length; i++)
                {
                    PartCategory cat = HardwareSuiteState.AllCategories[i];
                    var eligible = GetEligibleConsumerParts(plugin.State, cat);
                    if (eligible.Count > 0) anyAvailable = true;

                    string curId = _draftLinks.Get(cat);
                    var curProd = !string.IsNullOrEmpty(curId) ? plugin.State.FindProduct(cat, curId) : null;

                    var row = CallMakeRow(card.transform, 8f);
                    var catLbl = CallCreateText(row.transform, "<b>" + HardwareCatalog.CategoryShort(cat) + "</b>", 13, FontStyle.Bold, colTextDark, TextAnchor.MiddleLeft);
                    if (catLbl != null)
                    {
                        var le = UiPool.Add<LayoutElement>(catLbl);
                        le.preferredWidth = 68f;
                        le.minWidth = 68f;
                    }

                    string statusTxt;
                    Color statusCol;
                    if (curProd != null)
                    {
                        statusTxt = string.Format(HardwareText.Get("★ {0}  (性能 {1:0.0} · {2}W · 库存 {3:N0} · 免外购BOM)"),
                            curProd.design.name,
                            HardwareBusiness.EffectivePerformance(curProd),
                            HardwareBusiness.EffectivePowerWatts(curProd),
                            curProd.stock);
                        statusCol = colGood;
                    }
                    else if (eligible.Count == 0)
                    {
                        statusTxt = HardwareText.Get("外购原厂件（暂无已完工消费级自研") + HardwareCatalog.CategoryShort(cat) + "）";
                        statusCol = colTextMuted;
                    }
                    else
                    {
                        statusTxt = HardwareText.Get("外购原厂件（有 ") + eligible.Count + HardwareText.Get(" 款自研") + HardwareCatalog.CategoryShort(cat) + HardwareText.Get("可选）");
                        statusCol = colTextMuted;
                    }

                    var valGo = CallCreateText(row.transform, statusTxt, 12, curProd != null ? FontStyle.Bold : FontStyle.Normal, statusCol, TextAnchor.MiddleLeft);
                    if (valGo != null)
                    {
                        var le = UiPool.Add<LayoutElement>(valGo);
                        le.flexibleWidth = 1f;
                    }

                    if (eligible.Count > 0)
                    {
                        PartCategory capturedCat = cat;
                        List<HardwareProduct> capturedList = eligible;
                        string capturedCurId = curId;

                        var btn = CallCreateButton(
                            row.transform,
                            curProd != null ? HardwareText.Get("切换自研") : HardwareText.Get("选用自研"),
                            curProd != null ? colBtnAct : colBtnNorm,
                            curProd != null ? Color.white : colTextDark,
                            () =>
                            {
                                int idx = -1;
                                for (int k = 0; k < capturedList.Count; k++)
                                {
                                    if (string.Equals(capturedList[k].id, capturedCurId, StringComparison.Ordinal))
                                    {
                                        idx = k;
                                        break;
                                    }
                                }
                                int next = idx + 1;
                                if (next >= capturedList.Count) _draftLinks.Set(capturedCat, "");
                                else _draftLinks.Set(capturedCat, capturedList[next].id);
                                TriggerLaptopRebuild();
                            },
                            88f, 24f, 12);

                        if (curProd != null)
                        {
                            CallCreateButton(row.transform, HardwareText.Get("外购"), colBtnNorm, colTextDark, () =>
                            {
                                _draftLinks.Set(capturedCat, "");
                                TriggerLaptopRebuild();
                            }, 52f, 24f, 12);
                        }
                    }
                }

                if (!anyAvailable)
                {
                    CallCreateText(card.transform, HardwareText.Get("提示：点击右上角「配件研发中心」立项并完成消费级 CPU/内存/硬盘/屏幕/电池后，即可在此处直接选用。"), 12, FontStyle.Normal, colTextMuted, TextAnchor.MiddleLeft);
                }

                // Place the card right BEFORE the final Preview & Launch button card so the user sees live metrics directly underneath!
                int curIdx = card.transform.GetSiblingIndex();
                if (curIdx >= 1)
                {
                    card.transform.SetSiblingIndex(curIdx - 1);
                }
            }
            catch (Exception ex)
            {
                HardwareSuitePlugin.LogWarn("Postfix_BuildDesignTab error: " + ex.Message);
            }
        }

        // ==================== HARDWARE ENGINEERING ROOM MENU ENTRY ====================

        private static Menu_Dev_KonsoleMain _engineeringMenu;
        private static RectTransform _engineeringFrame;
        private static Canvas _engineeringCanvas;
        private static GameObject _engineeringEntryCanvas;
        private static RectTransform _engineeringEntry;
        private static Text _engineeringEntryLabel;
        private static readonly Vector3[] _engineeringCorners = new Vector3[4];

        private static void Postfix_KonsoleMainInit(Menu_Dev_KonsoleMain __instance, roomScript __0)
        {
            try
            {
                var plugin = HardwareSuitePlugin.Instance;
                if (__instance == null || __0 == null || plugin == null || !plugin.IsGameReady) return;

                _engineeringMenu = __instance;
                _engineeringFrame = __instance.transform.Find("Menue") as RectTransform
                    ?? __instance.transform as RectTransform;
                _engineeringCanvas = __instance.GetComponentInParent<Canvas>();
                if (_engineeringFrame == null || _engineeringCanvas == null) return;

                if (_engineeringEntryCanvas == null)
                {
                    Button template = null;
                    foreach (var button in __instance.GetComponentsInChildren<Button>(true))
                    {
                        if (button.name == "LaptopBiz_GpuEntryButton") { template = button; break; }
                        if (button.name == "Button_Konsole") template = button;
                    }
                    CreateEngineeringEntry(template);
                }

                TickEngineeringEntry();
            }
            catch (Exception ex)
            {
                HardwareSuitePlugin.LogWarn("Hardware engineering entry could not be opened: " + ex.Message);
            }
        }

        private static void CreateEngineeringEntry(Button template)
        {
            // Menu_Dev_KonsoleMain lives below CanvasInGameMenu. Keep this entry
            // in a scene-owned canvas positioned next to the native window.
            _engineeringEntryCanvas = new GameObject("HardwareSuiteEngineering_OverlayCanvas", typeof(RectTransform),
                typeof(Canvas), typeof(GraphicRaycaster));
            var canvas = _engineeringEntryCanvas.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1850;

            var entry = new GameObject("HardwareSuite_EntryButton", typeof(RectTransform), typeof(Image), typeof(Button));
            _engineeringEntry = (RectTransform)entry.transform;
            _engineeringEntry.SetParent(_engineeringEntryCanvas.transform, false);
            _engineeringEntry.anchorMin = _engineeringEntry.anchorMax = Vector2.zero;
            var image = entry.GetComponent<Image>();
            var templateImage = template != null ? template.targetGraphic as Image : null;
            if (templateImage != null)
            {
                image.sprite = templateImage.sprite;
                image.type = templateImage.type;
                image.color = templateImage.color;
            }
            else image.color = new Color32(34, 118, 190, 255);

            var entryButton = entry.GetComponent<Button>();
            entryButton.targetGraphic = image;
            if (template != null) entryButton.colors = template.colors;
            VanillaSkinKit.StyleButton(entryButton);
            entryButton.onClick.AddListener(() =>
            {
                var plugin = HardwareSuitePlugin.Instance;
                if (plugin == null || !plugin.IsGameReady || _engineeringMenu == null
                    || !_engineeringMenu.gameObject.activeInHierarchy) return;
                _engineeringMenu.BUTTON_Abbrechen();
                TickEngineeringEntry();
                HardwareSuitePlugin.OpenPanel();
            });

            var label = new GameObject("Label", typeof(RectTransform), typeof(Text));
            var labelRect = (RectTransform)label.transform;
            labelRect.SetParent(_engineeringEntry, false);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(8f, 3f);
            labelRect.offsetMax = new Vector2(-8f, -3f);
            _engineeringEntryLabel = label.GetComponent<Text>();
            var templateText = template != null ? template.GetComponentInChildren<Text>(true) : null;
            _engineeringEntryLabel.font = templateText != null ? templateText.font : Resources.GetBuiltinResource<Font>("Arial.ttf");
            _engineeringEntryLabel.color = templateText != null ? templateText.color : Color.white;
            _engineeringEntryLabel.fontStyle = FontStyle.Bold;
            _engineeringEntryLabel.resizeTextForBestFit = true;
            _engineeringEntryLabel.alignment = TextAnchor.MiddleCenter;
            _engineeringEntryLabel.raycastTarget = false;
            VanillaSkinKit.Fit(_engineeringEntryLabel);
        }

        internal static void TickEngineeringEntry()
        {
            if (_engineeringEntryCanvas == null) return;
            var plugin = HardwareSuitePlugin.Instance;
            bool visible = plugin != null && plugin.IsGameReady && _engineeringMenu != null
                && _engineeringFrame != null && _engineeringCanvas != null
                && _engineeringMenu.gameObject.activeInHierarchy && !NativeHardwareSuiteWindow.IsOpen
                && !plugin.WindowOpen;
            _engineeringEntryCanvas.SetActive(visible);
            if (!visible) return;

            string label = HardwareText.Get("开发核心配件");
            if (_engineeringEntryLabel.text != label) _engineeringEntryLabel.text = label;

            var camera = _engineeringCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _engineeringCanvas.worldCamera;
            _engineeringFrame.GetWorldCorners(_engineeringCorners);
            Vector2 bottomLeft = RectTransformUtility.WorldToScreenPoint(camera, _engineeringCorners[0]);
            Vector2 topRight = RectTransformUtility.WorldToScreenPoint(camera, _engineeringCorners[2]);
            float scale = Mathf.Clamp(Screen.height / 720f, 0.75f, 1.7f);
            float width = 170f * scale;
            float height = 36f * scale;
            const float gap = 8f;
            float x = topRight.x + width * 0.5f + gap;
            float y = topRight.y - height * 0.5f;
            if (x + width * 0.5f > Screen.width - gap)
            {
                x = bottomLeft.x - width * 0.5f - gap;
                if (x - width * 0.5f < gap)
                {
                    x = (bottomLeft.x + topRight.x) * 0.5f;
                    y = bottomLeft.y - height * 0.5f - gap;
                    if (y - height * 0.5f < gap)
                        y = topRight.y + height * 0.5f + gap;
                    if (y + height * 0.5f > Screen.height - gap)
                    {
                        _engineeringEntryCanvas.SetActive(false);
                        return;
                    }
                }
            }

            _engineeringEntry.sizeDelta = new Vector2(width, height);
            _engineeringEntry.anchoredPosition = new Vector2(x, Mathf.Clamp(y, height * 0.5f + gap,
                Screen.height - height * 0.5f - gap));
            _engineeringEntryLabel.resizeTextMinSize = Mathf.RoundToInt(10f * scale);
            _engineeringEntryLabel.resizeTextMaxSize = Mathf.RoundToInt(14f * scale);
        }

        internal static void ResetEngineeringEntry()
        {
            _engineeringMenu = null;
            _engineeringFrame = null;
            _engineeringCanvas = null;
            _engineeringEntry = null;
            _engineeringEntryLabel = null;
            if (_engineeringEntryCanvas == null) return;
            _engineeringEntryCanvas.SetActive(false);
            UnityEngine.Object.Destroy(_engineeringEntryCanvas);
            _engineeringEntryCanvas = null;
        }


        // ==================== NATIVE HUB BUSINESS TAB ENTRY ====================

        private static void Postfix_HubTabBusiness()
        {
            try
            {
                if (_mHubRow != null && HardwareSuitePlugin.Instance != null && HardwareSuitePlugin.Instance.IsGameReady)
                {
                    _mHubRow.Invoke(null, new object[]
                    {
                        HardwareText.Get("硬件全家桶 · CPU/内存/硬盘/屏幕/电池"),
                        "Mgt2HardwareSuite.HardwareSuitePlugin",
                        "TogglePanel"
                    });
                }
            }
            catch { }
        }
    }
}
