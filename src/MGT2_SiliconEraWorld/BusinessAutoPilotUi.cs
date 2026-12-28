using System.Collections.Generic;
using UnityEngine;

namespace Mgt2SiliconEraWorld
{
    internal static partial class NativeWorldHubWindow
    {
        private static readonly string[] AutoJobs = { "专利自动维护", "IP 联动与联名自动续签", "影视改编自动排片" };
        private static readonly string[] AutoButtons = { "AutoPatent", "AutoIp", "AutoFilm" };

        private static void BuildBusinessAutoPilot(mainScript main)
        {
            AddSectionTitle(FilmAdaptationEngine.T("商务与法务托管"));
            var controls = CreateLayoutCard(ColCard, 42f);
            bool writable = OpinionEngine.CanWrite(main) && PatentAndIpEngine.Enabled;
            for (int i = 0; i < AutoJobs.Length; i++)
            {
                int job = i;
                bool enabled = BusinessAutoPilot.IsEnabled(job);
                string state = FilmAdaptationEngine.T(enabled ? "托管已开启" : "托管已关闭");
                string label = FilmAdaptationEngine.T(AutoJobs[job]) + " · " + state;
                IpButton(controls.transform, AutoButtons[job], label, enabled ? ColBtnActive : ColBtn,
                    enabled ? Color.white : ColDark, new Vector2(i / 3f, 0), new Vector2((i + 1) / 3f, 1),
                    new Vector2(8, 5), new Vector2(-8, -5), delegate
                    {
                        BusinessAutoPilot.Toggle(main, job);
                        RefreshUi();
                    }).interactable = writable;
            }
            if (BusinessAutoPilot.PatentCashPaused)
                FilmTextCard(FilmAdaptationEngine.T("资金低于三倍注册费，专利托管暂停。"), ColWarnBg, ColWarnText);
            if (BusinessAutoPilot.FilmCashPaused)
                FilmTextCard(FilmAdaptationEngine.T("资金低于三倍制片费，影视托管暂停。"), ColWarnBg, ColWarnText);
            var notes = new List<string>(BusinessAutoPilot.SummariesForDisplay());
            if (notes.Count == 0) notes.Add(FilmAdaptationEngine.T("暂无托管记录。"));
            FilmTextCard(string.Join("\n", notes.ToArray()), ColSubtle, ColDark);
        }
    }
}
