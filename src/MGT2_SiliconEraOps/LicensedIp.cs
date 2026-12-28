using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Mgt2SiliconEraOps
{
    public static class LicensedIp
    {
        private const int DevelopmentExpense = 0;
        private const int DevelopmentAccount = 0;
        private const int SubsidiaryIncome = 13;
        private const int SubsidiaryAccount = 61;
        private const int CompletionMenu = 397;
        private const int DevelopmentMenu = 56;
        private static readonly MethodInfo ReleaseProject = AccessTools.Method(typeof(publisherScript), "ReleaseGameInDevelopment");
        private static readonly MethodInfo ChoosePlatforms = AccessTools.Method(typeof(publisherScript), "FindPlatformsForGameNew");
        private static readonly string[] SetupMethods =
        {
            "SetCopyProtect", "SetAntiCheat", "SetDesignSlider", "SetLanguages", "SetStudioAufwertungen",
            "FindEngineForGameNew", "SetGameplayFeatures", "SetPoints"
        };
        private static readonly MethodInfo[] Setup = Array.ConvertAll(SetupMethods,
            name => AccessTools.Method(typeof(publisherScript), name, new[] { typeof(gameScript) }));
        private static readonly Dictionary<int, License> Projects = new Dictionary<int, License>();
        private static publisherScript _preparing;
        private static bool _ready;

        private sealed class License
        {
            internal int GameId;
            internal int RootId;
            internal int StudioId;
            internal int StartYear;
            internal int StartMonth;
            internal long Fee;
            internal bool Released;
            internal int ShareRemainder;
        }

        public static event Action<gameScript> ProjectAuthorized;
        public static event Action<gameScript> ProjectReleased;

        internal static int Install(Harmony harmony)
        {
            if (ReleaseProject == null || ChoosePlatforms == null || Array.Exists(Setup, method => method == null))
                return 0;
            try
            {
                Patch(harmony, typeof(gameScript), "AddTochterfirmaUmsatz", "Prefix_Sales", null);
                Patch(harmony, typeof(Menu_Dev_TochterfirmaGameComplete), "Init", null, "Postfix_CompletionMenu");
                Patch(harmony, typeof(Menu_Dev_TochterfirmaGameComplete), "BUTTON_SelfPublish", "Prefix_SelfPublish", null);
                Patch(harmony, typeof(Menu_TochterfirmaAbrechnung), "Init", null, "Postfix_SettlementMenu");
                Patch(harmony, typeof(engineScript), "SellPlayerEngine", "Prefix_SetupPurchase", null);
                Patch(harmony, typeof(platformScript), "SellPlayerKonsoleToNPC", "Prefix_SetupPurchase", null);
                _ready = true;
                return 6;
            }
            catch (Exception ex)
            {
                Warn("Hook installation", ex);
                return 0;
            }
        }

        private static void Patch(Harmony harmony, Type type, string name, string prefix, string postfix)
        {
            harmony.Patch(AccessTools.Method(type, name),
                prefix == null ? null : new HarmonyMethod(AccessTools.Method(typeof(LicensedIp), prefix)),
                postfix == null ? null : new HarmonyMethod(AccessTools.Method(typeof(LicensedIp), postfix)));
        }

        internal static List<gameScript> GetRoots(mainScript main)
        {
            var result = new List<gameScript>();
            var games = GetGames(main);
            if (games != null)
                foreach (gameScript game in games)
                    if (IsRoot(main, game)) result.Add(game);
            return result;
        }

        internal static bool TryPreview(mainScript main, publisherScript subsidiary, gameScript root,
            out long fee, out string statusMsg)
        {
            Menu_DevGame menu;
            int size;
            return Validate(main, subsidiary, root, out menu, out size, out fee, out statusMsg);
        }

        private static bool Validate(mainScript main, publisherScript subsidiary, gameScript root,
            out Menu_DevGame menu, out int size, out long fee, out string statusMsg)
        {
            menu = null;
            size = 0;
            fee = 0;
            if (!CoDevSupportEngine.Enabled(main))
                statusMsg = "当前会话无法发起 IP 授权。";
            else if (!_ready || _preparing != null)
                statusMsg = "当前无法初始化授权项目，请稍后重试。";
            else if (!subsidiary || subsidiary.mS_ != main || !subsidiary.IsMyTochterfirma() ||
                subsidiary.tf_geschlossen || !subsidiary.isUnlocked || !subsidiary.developer || subsidiary.onlyMobile)
                statusMsg = "该子公司不能承接主机或电脑外传。";
            else if (!IsRoot(main, root) || FindGame(main, root.myID) != root)
                statusMsg = "请选择母公司已发售的根 IP。";
            else if (CoDevSupportEngine.IsAssigned(subsidiary))
                statusMsg = "联合开发期间暂缓子公司独立立项。";
            else if (subsidiary.FindGameInDevelopment() || HasPendingLicense(main, -1, subsidiary.myID))
                statusMsg = "该子公司正在研发或等待发行。";
            else if (HasPendingLicense(main, root.myID, -1))
                statusMsg = "该 IP 已有一个子公司授权项目尚未上市。";
            else if (!HasPlatform(main, subsidiary))
                statusMsg = "该子公司当前没有可用的发行平台。";
            else if (main.settings_sandbox && main.sandbox_unlimitedMoney)
                statusMsg = "无限资金模式下无法结算授权研发费。";
            else
            {
                menu = GetMenu(main);
                if (menu && menu.costs_gameSize != null && menu.maxFeatures_gameSize != null &&
                    menu.costs_gameSize.Length > 0 && menu.maxFeatures_gameSize.Length > 0)
                {
                    size = Mathf.Clamp(subsidiary.tf_gameSize > 0 ? subsidiary.tf_gameSize - 1 : root.gameSize,
                        0, Math.Min(menu.costs_gameSize.Length, menu.maxFeatures_gameSize.Length) - 1);
                    long baseCost = Math.Max(45000L, menu.costs_gameSize[size] * (size == 0 ? 1L : main.difficulty + 1L));
                    fee = baseCost * (2L + Mathf.Clamp(subsidiary.tf_entwicklungsdauer, 0, 2)) / 2;
                    if (main.money >= fee &&
                        HasRoom(main.finanzenMonat, DevelopmentAccount, fee) &&
                        HasRoom(main.finanzenJahr, DevelopmentAccount, fee))
                    {
                        statusMsg = "";
                        return true;
                    }
                    statusMsg = "资金不足或当前无法结算授权研发费。";
                }
                else statusMsg = "当前无法初始化授权项目，请稍后重试。";
            }
            return false;
        }

        internal static bool TryStart(mainScript main, publisherScript subsidiary, gameScript root, out string statusMsg)
        {
            Menu_DevGame menu;
            int size;
            long fee;
            if (!Validate(main, subsidiary, root, out menu, out size, out fee, out statusMsg)) return false;

            gameScript game = null;
            bool committed = false;
            bool registered = false;
            bool paying = false;
            long cash = main.money;
            long monthExpense = main.finanzenMonat[DevelopmentAccount];
            long yearExpense = main.finanzenJahr[DevelopmentAccount];
            int weeks = subsidiary.newGameInWeeks;
            int originalWeeks = subsidiary.newGameInWeeksORG;
            UnityEngine.Random.State randomState = UnityEngine.Random.state;
            _preparing = subsidiary;
            try
            {
                game = main.games_.CreateNewGame(false, true);
                if (!game || Projects.ContainsKey(game.myID))
                {
                    statusMsg = "当前无法初始化授权项目，请稍后重试。";
                    return false;
                }
                SetupProject(main, subsidiary, root, game, size);
                ChoosePlatforms.Invoke(subsidiary, new object[] { game, false });
                game.FindMyPlatforms();
                if (!Array.Exists(game.gamePlatformScript, platform => IsAvailablePlatform(main, subsidiary, platform)))
                {
                    statusMsg = "该子公司当前没有可用的发行平台。";
                    return false;
                }
                var args = new object[] { game };
                for (int i = 0; i < Setup.Length; i++)
                {
                    if (i == 5) menu.SetMGSR_Result(game, game.Designausrichtung[1]);
                    Setup[i].Invoke(subsidiary, args);
                }
                subsidiary.SetNewGameInWeeks(0);
                subsidiary.ReleaseTheGame(game, false, false);
                if (!game.inDevelopment || game.isOnMarket)
                    throw new InvalidOperationException("Native subsidiary project did not enter development.");

                Projects.Add(game.myID, new License
                {
                    GameId = game.myID,
                    RootId = root.myID,
                    StudioId = subsidiary.myID,
                    StartYear = game.date_start_year,
                    StartMonth = game.date_start_month,
                    Fee = fee
                });
                registered = true;
                game.costs_entwicklung = fee;
                paying = true;
                main.Pay(fee, DevelopmentExpense);
                committed = true;
            }
            catch (Exception ex)
            {
                Warn("Authorization", ex);
                statusMsg = "授权项目立项失败，请稍后重试。";
                return false;
            }
            finally
            {
                _preparing = null;
                if (!committed)
                {
                    if (registered) Projects.Remove(game.myID);
                    if (paying)
                    {
                        main.money = cash;
                        main.finanzenMonat[DevelopmentAccount] = monthExpense;
                        main.finanzenJahr[DevelopmentAccount] = yearExpense;
                    }
                    subsidiary.newGameInWeeks = weeks;
                    subsidiary.newGameInWeeksORG = originalWeeks;
                    if (game)
                    {
                        game.gameObject.tag = "GameRemoved";
                        UnityEngine.Object.Destroy(game.gameObject);
                        main.games_.FindGames();
                    }
                    UnityEngine.Random.state = randomState;
                }
            }

            SubsidiaryPolicy policy = OpsState.GetOrCreatePolicy(subsidiary.myID);
            policy.ProjectsGreenlit++;
            statusMsg = "已批准子公司 IP 授权外传立项。";
            OpsState.AddLog(NativeOpsHubWindow.T(statusMsg) + " " + subsidiary.GetName() + " / " + game.GetNameSimple());
            Notify(ProjectAuthorized, game);
            return true;
        }

        private static void SetupProject(mainScript main, publisherScript studio, gameScript root, gameScript game, int size)
        {
            game.developerID = studio.myID;
            game.ownerID = studio.myID;
            game.mainIP = root.myID;
            game.script_mainIP = root;
            game.ipName = root.GetIpName();
            game.originalGameID = root.myID;
            game.typ_standard = false;
            game.typ_spinoff = true;
            game.teile = 1;
            game.gameTyp = 0;
            game.maingenre = root.maingenre;
            game.subgenre = root.subgenre;
            game.gameMainTheme = root.gameMainTheme;
            game.gameSubTheme = root.gameSubTheme;
            game.gameZielgruppe = root.gameZielgruppe;
            game.gameSize = size;
            game.gameLicence = -1;
            game.finanzierung_Grundkosten = 100;
            game.finanzierung_Technology = 100;
            game.finanzierung_Kontent = 100;
            game.gameAP_Gameplay = 5;
            game.gameAP_Grafik = 5;
            game.gameAP_Sound = 5;
            game.gameAP_Technik = 5;
            game.hype = UnityEngine.Random.Range(studio.stars * 0.5f, studio.stars);
            string title = main.tS_.GetRandomNpcSpinoffName(root.maingenre);
            game.SetMyName(string.IsNullOrEmpty(title) ? root.GetNameSimple() + " " + NativeOpsHubWindow.T("外传") :
                title.Replace("<NAME>", root.GetNameSimple()));
        }

        private static Menu_DevGame GetMenu(mainScript main)
        {
            var objects = main.guiMain_ ? main.guiMain_.uiObjects : null;
            return objects == null || objects.Length <= DevelopmentMenu || !objects[DevelopmentMenu] ?
                null : objects[DevelopmentMenu].GetComponent<Menu_DevGame>();
        }

        private static bool HasPlatform(mainScript main, publisherScript subsidiary)
        {
            var platforms = main.arrayPlatformsScripts;
            return platforms != null &&
                Array.Exists(platforms, platform => IsAvailablePlatform(main, subsidiary, platform));
        }

        private static bool IsAvailablePlatform(mainScript main, publisherScript studio, platformScript platform)
        {
            return platform && platform.typ >= 0 && platform.typ <= 2 && platform.isUnlocked &&
                !platform.vomMarktGenommen && !platform.IsProConsoleInDev() &&
                (platform.ownerID == main.myID || (!studio.tf_onlyPlayerConsole && platform.OwnerIsNPC()));
        }

        private static bool IsRoot(mainScript main, gameScript game)
        {
            return game && game.mS_ == main && game.ownerID == main.myID && game.myID == game.mainIP &&
                !game.archiv_ip && !game.inDevelopment && !game.schublade && !game.pubAngebot && !game.auftragsspiel &&
                !game.typ_nachfolger && !game.typ_remaster && !game.typ_spinoff && IsFullGame(game) &&
                game.reviewTotal > 0 && game.releaseDate <= 0 && (game.isOnMarket || game.weeksOnMarket > 0);
        }

        private static bool IsFullGame(gameScript game)
        {
            return game.portID == -1 && !game.typ_contractGame && !game.typ_addon && !game.typ_addonStandalone &&
                !game.typ_mmoaddon && !game.typ_bundle && !game.typ_bundleAddon && !game.typ_goty && !game.typ_budget &&
                !game.f2pConverted;
        }

        private static gameScript[] GetGames(mainScript main)
        {
            return main && main.games_ ? main.games_.arrayGamesScripts : null;
        }

        private static gameScript FindGame(mainScript main, int id)
        {
            gameScript first = CrowdfundingEngine.FindGameById(main, id);
            if (!first || first.CompareTag("Game")) return first;
            foreach (gameScript game in GetGames(main))
                if (game && game.myID == id && game.CompareTag("Game")) return game;
            return null;
        }

        private static bool GetLicense(gameScript game, out License license)
        {
            license = null;
            return game && game.CompareTag("Game") && Projects.TryGetValue(game.myID, out license) &&
                game.developerID == license.StudioId && game.mainIP == license.RootId &&
                game.originalGameID == license.RootId && game.typ_spinoff && IsFullGame(game) &&
                game.date_start_year == license.StartYear && game.date_start_month == license.StartMonth;
        }

        public static bool TryGet(gameScript game, out int rootId, out int subsidiaryId, out long fee)
        {
            rootId = subsidiaryId = -1;
            fee = 0;
            License license;
            if (!GetLicense(game, out license)) return false;
            rootId = license.RootId;
            subsidiaryId = license.StudioId;
            fee = license.Fee;
            return true;
        }

        internal static void CollectActivePartners(mainScript main, HashSet<int> ids)
        {
            if (!main) return;
            foreach (License license in Projects.Values)
            {
                gameScript game = FindGame(main, license.GameId);
                License valid;
                if (license.StudioId >= 0 && GetLicense(game, out valid) && !game.schublade &&
                    (game.inDevelopment || game.isOnMarket)) ids.Add(license.StudioId);
            }
        }

        private static bool HasPendingLicense(mainScript main, int rootId, int studioId)
        {
            foreach (License license in Projects.Values)
            {
                if (license.Released || (rootId >= 0 && license.RootId != rootId) ||
                    (studioId >= 0 && license.StudioId != studioId)) continue;
                gameScript game = FindGame(main, license.GameId);
                License found;
                if (GetLicense(game, out found) && !game.schublade && (game.inDevelopment || game.isOnMarket))
                    return true;
            }
            return false;
        }

        internal static bool HandleStudioSchedule(publisherScript studio, bool contract, bool retry)
        {
            if (!studio || Projects.Count == 0 || !SiliconEraOpsPlugin.CanMutate(studio.mS_) ||
                !studio.IsMyTochterfirma() || !HasPendingLicense(studio.mS_, -1, studio.myID)) return false;
            gameScript project = studio.FindGameInDevelopment();
            License license;
            if (!GetLicense(project, out license)) return false;
            if (!contract && !retry && !studio.tf_geschlossen)
            {
                studio.newGameInWeeks = Math.Max(0, studio.newGameInWeeks - 1);
                var objects = studio.guiMain_ ? studio.guiMain_.uiObjects : null;
                if (studio.newGameInWeeks == 0 && !project.HasUnreleasedPlattform() && objects != null &&
                    objects.Length > CompletionMenu && objects[CompletionMenu] && !objects[CompletionMenu].activeSelf)
                {
                    studio.newGameInWeeks = 4;
                    try { ReleaseProject.Invoke(studio, null); }
                    catch (Exception ex) { Warn("Native subsidiary release", ex); }
                }
            }
            return true;
        }

        internal static bool StudioHasProject(publisherScript studio)
        {
            License license;
            return studio && GetLicense(studio.FindGameInDevelopment(), out license);
        }

        internal static void OnRelease(gameScript game)
        {
            License license;
            if (!game || !SiliconEraOpsPlugin.CanMutate(game.mS_) || !IsReleased(game) ||
                !GetLicense(game, out license) || license.Released)
                return;
            license.Released = true;
            Notify(ProjectReleased, game);
        }

        private static bool IsReleased(gameScript game)
        {
            return game.isOnMarket && !game.inDevelopment && game.reviewTotal > 0 && game.releaseDate <= 0;
        }

        internal static void TickWeekly(mainScript main)
        {
            if (!SiliconEraOpsPlugin.CanMutate(main)) return;
            var games = GetGames(main);
            if (games == null || Projects.Count == 0) return;
            foreach (gameScript game in games)
                if (game && IsReleased(game)) OnRelease(game);
        }

        internal static void ReconcileLoad(mainScript main)
        {
            var games = GetGames(main);
            if (games == null || Projects.Count == 0) return;
            foreach (gameScript game in games)
            {
                License license;
                if (game && IsReleased(game) && GetLicense(game, out license))
                    license.Released = true;
            }
        }

        private static bool HasRoom(long[] balances, int account, long change)
        {
            return balances != null && balances.Length > account && balances[account] <= long.MaxValue - change;
        }

        private static bool Prefix_Sales(gameScript __instance, long i)
        {
            License license;
            if (!_ready || !GetLicense(__instance, out license) || !SiliconEraOpsPlugin.CanMutate(__instance.mS_) ||
                !IsReleased(__instance) || __instance.IsMyGame()) return true;
            if (i <= 0) return false;

            mainScript main = __instance.mS_;
            publisherScript studio = __instance.devS_;
            if (!studio || studio.myID != license.StudioId)
            {
                __instance.FindMyDeveloper();
                studio = __instance.devS_;
            }
            if (!studio || !studio.IsMyTochterfirma()) return true;
            int remainder = license.ShareRemainder;
            long parentShare = ParentShare(i, ref remainder);
            long studioShare = i - parentShare;
            if (!HasRoom(main.finanzenMonat, SubsidiaryAccount, parentShare) ||
                !HasRoom(main.finanzenJahr, SubsidiaryAccount, parentShare) ||
                main.money > long.MaxValue - parentShare || __instance.tw_gewinnanteil > long.MaxValue - parentShare ||
                !HasRoom(studio.tf_umsatz, 0, studioShare) || studio.tf_umsatz_allTime > long.MaxValue - studioShare)
                return false;

            main.Earn(parentShare, SubsidiaryIncome);
            __instance.tw_gewinnanteil += parentShare;
            studio.AddTochterfirmaUmsatz(studioShare);
            license.ShareRemainder = remainder;
            return false;
        }

        private static long ParentShare(long proceeds, ref int remainder)
        {
            // Carry a tenth of a cash unit across sales and reloads so total parent receipts equal floor(70%).
            long fractional = (proceeds % 10) * 7 + remainder;
            remainder = (int)(fractional % 10);
            return (proceeds / 10) * 7 + fractional / 10;
        }

        private static bool Prefix_SetupPurchase(publisherScript pS_)
        {
            return _preparing == null || pS_ != _preparing;
        }

        private static bool Prefix_SelfPublish(Menu_Dev_TochterfirmaGameComplete __instance)
        {
            License license;
            return !GetLicense(__instance.gS_, out license) ||
                !SiliconEraOpsPlugin.CanMutate(__instance.gS_.mS_);
        }

        private static void Postfix_CompletionMenu(Menu_Dev_TochterfirmaGameComplete __instance)
        {
            if (Prefix_SelfPublish(__instance)) return;
            var objects = __instance.uiObjects;
            if (objects == null || objects.Length <= 17) return;
            // The vanilla menu reuses this button and restores interactability on its next Init.
            Button selfPublish = objects[16] ? objects[16].GetComponent<Button>() : null;
            if (selfPublish) selfPublish.interactable = false;
            tooltip details = objects[17] ? objects[17].GetComponent<tooltip>() : null;
            if (details)
                details.c = NativeOpsHubWindow.T("授权收入分成：母公司 70%，子公司 30%。");
        }

        private static void Postfix_SettlementMenu(Menu_TochterfirmaAbrechnung __instance, gameScript game_)
        {
            License license;
            if (!GetLicense(game_, out license) || !SiliconEraOpsPlugin.CanMutate(game_.mS_) ||
                !__instance.gameObject.activeSelf)
                return;
            var objects = __instance.uiObjects;
            Text amounts = objects != null && objects.Length > 4 && objects[4] ? objects[4].GetComponent<Text>() : null;
            if (!amounts) return;
            mainScript main = game_.mS_;
            long studioShare = Math.Max(0L, game_.umsatzTotal - game_.tw_gewinnanteil);
            amounts.text = game_.weeksOnMarket + "\n" +
                main.GetMoney(game_.sellsTotal, false) + "\n\n" +
                main.GetMoney(game_.umsatzTotal, true) + "\n<color=red>" +
                main.GetMoney(studioShare, true) + "</color>\n70%\n";
        }

        private static void Notify(Action<gameScript> callbacks, gameScript game)
        {
            if (callbacks == null) return;
            foreach (Action<gameScript> callback in callbacks.GetInvocationList())
            {
                try { callback(game); }
                catch (Exception ex) { Warn("License event", ex); }
            }
        }

        private static void Warn(string operation, Exception ex)
        {
            if (SiliconEraOpsPlugin.Log != null)
                SiliconEraOpsPlugin.Log.LogWarning("Licensed IP " + operation + ": " + ex.GetBaseException().Message);
        }

        internal static void Reset()
        {
            Projects.Clear();
            _preparing = null;
        }

        internal static void Write(StringBuilder buffer)
        {
            foreach (License license in Projects.Values)
            {
                buffer.Append("LICENSEDIP\t").Append(license.GameId).Append('\t')
                    .Append(license.RootId).Append('\t').Append(license.StudioId).Append('\t')
                    .Append(license.StartYear).Append('\t').Append(license.StartMonth).Append('\t')
                    .Append(license.Fee).Append('\t').Append(license.Released ? 1 : 0).Append('\t')
                    .Append(license.ShareRemainder).AppendLine();
            }
        }

        internal static void Read(string[] columns)
        {
            var entry = new License();
            if (columns.Length != 9 ||
                !int.TryParse(columns[1], out entry.GameId) || entry.GameId < 0 ||
                !int.TryParse(columns[2], out entry.RootId) || entry.RootId < 0 || entry.RootId == entry.GameId ||
                !int.TryParse(columns[3], out entry.StudioId) || entry.StudioId < 0 ||
                !int.TryParse(columns[4], out entry.StartYear) || entry.StartYear <= 0 ||
                !int.TryParse(columns[5], out entry.StartMonth) || entry.StartMonth < 1 || entry.StartMonth > 12 ||
                !long.TryParse(columns[6], out entry.Fee) || entry.Fee <= 0 ||
                (columns[7] != "0" && columns[7] != "1") ||
                !int.TryParse(columns[8], out entry.ShareRemainder) || entry.ShareRemainder < 0 || entry.ShareRemainder > 9 ||
                Projects.ContainsKey(entry.GameId))
                return;
            entry.Released = columns[7] == "1";
            Projects.Add(entry.GameId, entry);
        }
    }
}
