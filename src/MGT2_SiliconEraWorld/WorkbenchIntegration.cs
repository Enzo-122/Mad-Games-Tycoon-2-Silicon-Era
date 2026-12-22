using System;
using System.Globalization;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Mgt2SiliconEraWorld
{
    internal static class WorkbenchIntegration
    {
        private static Menu_DevGame_Complete _warningOwner;
        private static GameObject _warningRoot;
        private static Text _warningText;
        private static Func<string, string> _translate;
        private static bool _translationResolved;

        internal static string Localize(string key)
        {
            if (!_translationResolved)
            {
                _translationResolved = true;
                try
                {
                    var type = EscapeKeyGuard.FindType("Mgt2Localization.LocalizationEngine");
                    var method = type == null ? null : type.GetMethod("Translate",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static, null, new[] { typeof(string) }, null);
                    if (method != null)
                        _translate = (Func<string, string>)Delegate.CreateDelegate(typeof(Func<string, string>), method);
                }
                catch { }
            }
            return _translate == null ? key : _translate(key) ?? key;
        }

        internal static bool IsEditingText()
        {
            var selected = EventSystem.current == null ? null : EventSystem.current.currentSelectedGameObject;
            if (selected == null) return false;
            var input = selected.GetComponentInParent<InputField>();
            return input != null && input.isFocused;
        }

        internal static void TickResearch(mainScript main)
        {
            if (!OptimizationEngine.CanWrite(main) || !OptimizationEngine.TickWeek(main)) return;
            WorldAlertHud.ShowToast(Localize("引擎优化工艺研发完成"), Localize("所有自研引擎已继承新的优化工艺。"), 0, 1);
        }

        internal static float ReviewAdjustment(gameScript game)
        {
            if (!OptimizationEngine.CanWrite(game.mS_)) return 0f;
            var report = OptimizationEngine.Evaluate(game.mS_, game);
            return report == null ? 0f : report.QualityModifier;
        }

        internal static bool IsWarningVisible
        {
            get { return _warningRoot != null && _warningRoot.activeInHierarchy; }
        }

        internal static void TickWarning()
        {
            if (_warningRoot == null || !_warningRoot.activeSelf) return;
            if (_warningOwner == null || !_warningOwner.isActiveAndEnabled ||
                !OptimizationEngine.CanWrite(SiliconEraWorldPlugin.GetMainCached()))
                HideWarning();
        }

        internal static void HideWarning()
        {
            if (_warningRoot != null) _warningRoot.SetActive(false);
            _warningOwner = null;
        }

        internal static void ShowWarning(Menu_DevGame_Complete owner, gameScript game)
        {
            HideWarning();
            if (owner == null || game == null || !OptimizationEngine.CanWrite(game.mS_)) return;
            if (SiliconEraWorldPlugin.CfgEnableHudAlerts != null && !SiliconEraWorldPlugin.CfgEnableHudAlerts.Value) return;
            var report = OptimizationEngine.Evaluate(game.mS_, game);
            if (report == null || !report.Risk || !NativeWorldHubWindow.EnsureThemeReady()) return;
            if (_warningRoot == null)
            {
                var canvas = SiliconEraDockAndHubBridge.GetOrCreateOverlayCanvas();
                if (canvas == null) return;
                _warningRoot = new GameObject("MGT2_WorkbenchReleaseWarning", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
                _warningRoot.transform.SetParent(canvas, false);
                var bounds = _warningRoot.GetComponent<RectTransform>();
                bounds.anchorMin = bounds.anchorMax = new Vector2(0.5f, 0f);
                bounds.pivot = new Vector2(0.5f, 0f);
                bounds.anchoredPosition = new Vector2(0f, 20f);
                bounds.sizeDelta = new Vector2(950f, 72f);
                var group = _warningRoot.GetComponent<CanvasGroup>();
                group.blocksRaycasts = false;
                group.interactable = false;
                var image = _warningRoot.GetComponent<Image>();
                image.sprite = NativeWorldHubWindow.RoundedSprite;
                image.type = Image.Type.Sliced;
                image.color = new Color32(135, 31, 44, 244);
                image.raycastTarget = false;
                var content = new GameObject("Technical warning", typeof(RectTransform), typeof(Text));
                content.transform.SetParent(_warningRoot.transform, false);
                var rect = content.GetComponent<RectTransform>();
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = new Vector2(16f, 4f);
                rect.offsetMax = new Vector2(-16f, -4f);
                _warningText = content.GetComponent<Text>();
                _warningText.font = NativeWorldHubWindow.ThemeFont;
                _warningText.alignment = TextAnchor.MiddleCenter;
                _warningText.fontSize = 22;
                _warningText.resizeTextForBestFit = true;
                _warningText.resizeTextMinSize = 16;
                _warningText.resizeTextMaxSize = 22;
                _warningText.fontStyle = FontStyle.Bold;
                _warningText.color = Color.white;
                _warningText.raycastTarget = false;
                _warningText.supportRichText = false;
            }
            _warningOwner = owner;
            _warningText.text = Localize("制作警告 · 部分平台体积超限或尚未充分调校。可继续发售，但评测可能受影响。");
            _warningRoot.transform.SetAsLastSibling();
            _warningRoot.SetActive(true);
        }

        internal static void OnReleased(gameScript game)
        {
            if (game == null || !OptimizationEngine.CanWrite(game.mS_)) return;
            var main = game.mS_;
            var report = OptimizationEngine.RecordRelease(main, game);
            if (report == null) return;
            bool staggered = report.StaggerBonus > 0f;
            if (!report.Risk && !report.Good && !staggered) return;

            string headline = staggered ? "错峰移植掀起跨平台销量热潮" :
                (report.Risk ? "硬盘杀手？玩家质疑首发优化" : "优化神作：小体积也有好表现");
            string body = staggered ? string.Format(CultureInfo.CurrentCulture,
                Localize("移植版品质 +{0:0.#}%，首发热度 +{1}，接下来 8 周销量 +{2:0.#}%。"),
                report.StaggerBonus * 100f, OptimizationEngine.GetStaggerHype(report.StaggerWeeks),
                OptimizationEngine.GetStaggerSalesBonus(report.StaggerWeeks) * 100f) :
                Localize(report.Risk ? "玩家反映部分平台安装包臃肿或在首发时缺乏调校。" :
                    "经过平台深度调校，作品兼顾了安装体积和运行表现。");
            WorldState.AddPost(new CommunityPost {
                Year = main.year, Week = main.week, Kind = PostKind.ProductionOptimization,
                Author = Localize("玩家社区"), Title = Localize(headline) + " · " + game.GetNameSimple(),
                Body = body, Sentiment = report.Risk && !staggered ? -1 : 1, Upvotes = 12 + Math.Max(0, game.reviewTotal) / 3
            });
            if (staggered)
                PatentAndIpEngine.PostLeftNews(main, "<b>" + Localize(headline) + "</b> · " + game.GetNameSimple() + "\n" + body, 33);
        }

        internal static string BuildTechnicalBlock(mainScript main, gameScript game, bool chinese)
        {
            if (main == null || game == null || main.multiplayer || main.mpLobbyOpen) return "";
            var report = OptimizationEngine.Evaluate(main, game);
            if (report == null || report.Platforms.Count == 0) return "";
            var result = new StringBuilder();
            result.AppendLine(chinese ? "【技术规格与优化状况】" : "[Technical specifications and optimization]");
            result.AppendFormat(CultureInfo.InvariantCulture, chinese ? "规模 {0}，引擎科技 Lv{1:0.0}，引擎优化 Lv{2}，游戏特性 {3} 项。" :
                "Scope {0}, engine technology Lv{1:0.0}, engine optimization Lv{2}, {3} gameplay features.",
                new[] { "B", "B+", "A", "AA", "AAA", "AAAA" }[Mathf.Clamp(game.gameSize, 0, 5)],
                report.TechLevel, report.CraftLevel, report.FeatureCount).AppendLine();
            for (int i = 0; i < report.Platforms.Count; i++)
            {
                var p = report.Platforms[i];
                result.Append(p.Name).Append(": ").Append(Size(p.SizeMb)).Append(" / ").Append(Size(p.CapacityMb)).AppendLine();
            }
            result.AppendLine(ReviewReaction(report, chinese));
            return result.ToString();
        }

        internal static string ReviewReaction(mainScript main, gameScript game)
        {
            if (main == null || game == null || main.multiplayer || main.mpLobbyOpen) return "";
            var report = OptimizationEngine.Evaluate(main, game);
            if (report == null || report.Platforms.Count == 0) return "";
            return ReviewReaction(report, true, true);
        }

        private static string ReviewReaction(OptimizationReport report, bool chinese, bool localize = false)
        {
            if (report.StaggerBonus > 0f)
            {
                string template = chinese ? "错峰移植隔了 {0} 周进入新平台生态，移植品质 +{1:0.#}%，新玩家带来 8 周销量热潮（+{2:0.#}%）。" :
                        "The port reached a new platform ecosystem after {0} weeks, gaining {1:0.#}% quality and an eight-week sales surge (+{2:0.#}%).";
                string reaction = string.Format(CultureInfo.InvariantCulture,localize ? Localize(template) : template,
                    report.StaggerWeeks, report.StaggerBonus * 100f, OptimizationEngine.GetStaggerSalesBonus(report.StaggerWeeks) * 100f);
                if (report.Risk) reaction += localize ? " " + Localize("部分版本仍有体积或调校问题。") : chinese ? "部分版本仍有体积或调校问题。" : " Some versions still have size or tuning issues.";
                return reaction;
            }
            if (report.Risk) return chinese ? "部分版本体积过大或缺乏调校，首发优化受到质疑。" :
                "Some versions are oversized or insufficiently tuned, raising launch concerns.";
            if (report.Good) return chinese ? "深度调校带来了紧凑的安装包和扎实的优化表现。" :
                "Deep platform tuning delivered a compact install and solid optimization.";
            return chinese ? "体积与调校处于平台的常规区间。" : "Install size and tuning are within normal bounds.";
        }

        private static string Size(double mb)
        {
            if (mb >= 1024.0) return (mb / 1024.0).ToString("0.0", CultureInfo.InvariantCulture) + " GB";
            if (mb < 1.0) return (mb * 1024.0).ToString("0.#", CultureInfo.InvariantCulture) + " KB";
            return mb.ToString("0.#", CultureInfo.InvariantCulture) + " MB";
        }
    }
}
