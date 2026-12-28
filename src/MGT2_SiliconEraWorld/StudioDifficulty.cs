using System;
using System.Text;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Mgt2SiliconEraWorld
{
    public enum StudioDifficultyMode
    {
        Standard,
        Hardcore,
        Tycoon
    }

    public static class StudioDifficulty
    {
        private const int Legendary = 5;
        private const int HardcoreOption = 6;
        private const string LastHardcore = "SiliconEra_LastDiffHardcore";
        private static StudioDifficultyMode? _mode;
        private static int _vanillaDifficulty = -1;

        private static StudioDifficultyMode ConfiguredMode
        {
            get
            {
                var config = SiliconEraWorldPlugin.CfgStudioDifficulty;
                return config == null ? StudioDifficultyMode.Standard : (StudioDifficultyMode)config.Value;
            }
        }

        public static int Mode { get { return (int)(_mode ?? ConfiguredMode); } }
        public static bool IsHardcore { get { return Mode == (int)StudioDifficultyMode.Hardcore; } }

        internal static string Label
        {
            get
            {
                return NativeOptimizationWindow.TranslateForBridge(
                    IsHardcore ? "硅谷硬核" : Mode == (int)StudioDifficultyMode.Tycoon ? "硅谷爽游" : "标准均衡");
            }
        }

        internal static void Reset()
        {
            _mode = null;
            _vanillaDifficulty = -1;
            NextGenResearch.ResetCooldown();
        }

        internal static void Append(StringBuilder builder)
        {
            builder.Append("V2DIFF\t").Append(Mode).Append('\t').Append(_vanillaDifficulty).AppendLine();
            NextGenResearch.AppendCooldown(builder);
        }

        internal static bool Read(string[] columns)
        {
            if (columns[0] != "V2DIFF") return NextGenResearch.ReadCooldown(columns);
            int mode;
            if (columns.Length >= 2 && int.TryParse(columns[1], out mode) && mode >= 0 && mode <= 2)
            {
                _mode = (StudioDifficultyMode)mode;
                int vanilla;
                if (columns.Length == 3 && int.TryParse(columns[2], out vanilla) && vanilla >= 0 && vanilla <= Legendary)
                    _vanillaDifficulty = vanilla;
            }
            return true;
        }

        internal static void Restore(mainScript main)
        {
            if (!OpinionEngine.CanWrite(main)) return;
            if (_vanillaDifficulty < 0)
                _vanillaDifficulty = Mathf.Clamp(main.difficulty, 0, Legendary);
            main.difficulty = IsHardcore ? Legendary : _vanillaDifficulty;
        }

        internal static bool TrySetMode(mainScript main, int mode)
        {
            if (!OpinionEngine.CanWrite(main) || mode < 0 || mode > 2) return false;
            if (_vanillaDifficulty < 0) _vanillaDifficulty = Mathf.Clamp(main.difficulty, 0, Legendary);
            _mode = (StudioDifficultyMode)mode;
            Restore(main);
            return true;
        }

        internal static void Install(Harmony harmony)
        {
            Patch(harmony, typeof(Menu_NewGame), "InitDropdowns", null, "AfterDropdowns");
            Patch(harmony, typeof(Menu_NewGame_Sandbox), "InitDropdowns", null, "AfterDropdowns");
            Patch(harmony, typeof(Menu_NewGameSettings), "BUTTON_OK", "BeforeConfirm", "AfterConfirm");
            Patch(harmony, typeof(Menu_ShowGameSettings), "Init", null, "AfterShowSettings");
            Patch(harmony, typeof(Menu_InGameOptions), "Init", null, "AfterInGameOptions");
        }

        private static void Patch(Harmony harmony, Type type, string name, string prefix, string postfix)
        {
            var method = AccessTools.Method(type, name, Type.EmptyTypes);
            if (method == null)
            {
                if (SiliconEraWorldPlugin.Log != null)
                    SiliconEraWorldPlugin.Log.LogWarning("Difficulty menu unavailable: " + type.Name + "." + name);
                return;
            }
            harmony.Patch(method, prefix == null ? null : new HarmonyMethod(typeof(StudioDifficulty), prefix),
                new HarmonyMethod(typeof(StudioDifficulty), postfix));
        }

        private static GameObject ObjectAt(GameObject[] objects, int index)
        {
            return objects != null && index >= 0 && index < objects.Length ? objects[index] : null;
        }

        private static Dropdown DifficultyDropdown(GameObject[] objects)
        {
            GameObject option = ObjectAt(objects, 1);
            return option ? option.GetComponent<Dropdown>() : null;
        }

        private static void AfterDropdowns(GameObject[] ___uiObjects)
        {
            Dropdown dropdown = DifficultyDropdown(___uiObjects);
            if (dropdown == null || dropdown.options.Count < HardcoreOption || dropdown.options.Count > HardcoreOption + 1) return;
            string label = NativeOptimizationWindow.TranslateForBridge("硅谷硬核");
            if (dropdown.options.Count == HardcoreOption) dropdown.options.Add(new Dropdown.OptionData(label));
            else dropdown.options[HardcoreOption].text = label;
            if (PlayerPrefs.GetInt(LastHardcore, 0) == 1 || PlayerPrefs.GetInt("optDifficulty", 0) == HardcoreOption)
                dropdown.SetValueWithoutNotify(HardcoreOption);
            dropdown.RefreshShownValue();
        }

        private struct Selection
        {
            internal bool Valid;
            internal int Option;
        }

        private static void BeforeConfirm(mainScript ___mS_, GUI_Main ___guiMain_, out Selection __state)
        {
            __state = default(Selection);
            if (___mS_ == null || ___guiMain_ == null) return;

            // Final confirmation reads the menu selected by settings_sandbox even when the source panel is hidden.
            GameObject menu = ObjectAt(___guiMain_.uiObjects, ___mS_.settings_sandbox ? 425 : 159);
            if (menu == null) return;
            var sandbox = ___mS_.settings_sandbox ? menu.GetComponent<Menu_NewGame_Sandbox>() : null;
            var normal = ___mS_.settings_sandbox ? null : menu.GetComponent<Menu_NewGame>();
            Dropdown dropdown = DifficultyDropdown(sandbox != null ? sandbox.uiObjects : normal != null ? normal.uiObjects : null);
            if (dropdown == null) return;
            __state.Option = dropdown.value;
            __state.Valid = OpinionEngine.CanWrite(___mS_);

            // The vanilla button initializes the world and reads the dropdown inside its own method.
            if (__state.Option > Legendary)
            {
                dropdown.SetValueWithoutNotify(Legendary);
                if (__state.Valid) ___mS_.difficulty = Legendary;
            }
        }

        private static void AfterConfirm(mainScript ___mS_, Selection __state)
        {
            if (!__state.Valid || !OpinionEngine.CanWrite(___mS_)) return;
            bool hardcore = __state.Option == HardcoreOption;
            _vanillaDifficulty = Mathf.Clamp(__state.Option, 0, Legendary);
            _mode = hardcore ? StudioDifficultyMode.Hardcore :
                ConfiguredMode == StudioDifficultyMode.Tycoon ? StudioDifficultyMode.Tycoon : StudioDifficultyMode.Standard;
            Restore(___mS_);
            PlayerPrefs.SetInt(LastHardcore, hardcore ? 1 : 0);
            PlayerPrefs.SetInt("optDifficulty", _vanillaDifficulty);
        }

        private static void AfterShowSettings(GameObject[] ___uiObjects, mainScript ___mS_)
        {
            if (!IsHardcore || !OpinionEngine.CanWrite(___mS_)) return;
            GameObject target = ObjectAt(___uiObjects, 1);
            Text text = target ? target.GetComponent<Text>() : null;
            if (text != null) text.text = Label;
        }

        private static void AfterInGameOptions(GameObject[] ___uiObjects, mainScript ___mS_, textScript ___tS_)
        {
            if (!IsHardcore || !OpinionEngine.CanWrite(___mS_) || ___tS_ == null) return;
            GameObject target = ObjectAt(___uiObjects, 0);
            Text text = target ? target.GetComponent<Text>() : null;
            if (text == null || string.IsNullOrEmpty(text.text)) return;
            string heading = "\n" + ___tS_.GetText(798) + ": ";
            string current = heading + ___tS_.GetText(806);
            text.text = text.text.Replace(current, heading + Label);
        }
    }
}
