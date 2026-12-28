using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mgt2SiliconEraBalance
{
    public sealed partial class SiliconEraBalancePlugin
    {
        private static readonly Dictionary<int, long> CompanyIpValues = new Dictionary<int, long>();
        private static readonly Dictionary<int, gameScript> ValuationGames = new Dictionary<int, gameScript>();
        private static mainScript _valuationMain;
        private static gameScript[] _valuationGames;
        private static int _valuationYear, _valuationMonth, _valuationWeek;

        public static void InvalidateCompanyValuations()
        {
            // Writes can occur many times in one sale batch. Rebuild only on the next read.
            _valuationGames = null;
        }

        private static void ResetCompanyValuationCache()
        {
            _valuationMain = null;
            _valuationGames = null;
            ValuationGames.Clear();
            CompanyIpValues.Clear();
        }

        public static long GetVanillaFirmenwert(publisherScript publisher)
        {
            if (!publisher) return 0L;
            mainScript main = publisher.mS_;
            if (!main)
            {
                GameObject root = publisher.main_ ? publisher.main_ : GameObject.FindWithTag("Main");
                if (root) main = root.GetComponent<mainScript>();
            }
            if (!main) return publisher.firmenwert;

            // The vanilla getter clamps the stored base in place. Clamp the local copy.
            long value = Math.Min(50L, unchecked(main.year - 1975)) * Math.Min(30000000L, publisher.firmenwert);
            if (publisher.ownPlatform) value = unchecked(value * 3);
            switch (main.difficulty)
            {
                case 0: value /= 5; break;
                case 1: value /= 4; break;
                case 2: value /= 3; break;
                case 3: value /= 2; break;
                case 5: value = unchecked(value * 2); break;
            }

            games source = publisher.games_ ? publisher.games_ : main.games_;
            if (!source || source.arrayGamesScripts == null) return value;
            RefreshCompanyValuations(main, source.arrayGamesScripts);
            long ip;
            CompanyIpValues.TryGetValue(publisher.myID, out ip);
            return unchecked(value + ip);
        }

        private static void RefreshCompanyValuations(mainScript main, gameScript[] titles)
        {
            if (ReferenceEquals(_valuationMain, main) && ReferenceEquals(_valuationGames, titles) &&
                _valuationYear == main.year && _valuationMonth == main.month && _valuationWeek == main.week)
                return;

            ResetCompanyValuationCache();
            foreach (gameScript title in titles)
            {
                if (!title) continue;
                // FindGameScriptWithID uses the first live match, including unsold titles.
                if (!ValuationGames.ContainsKey(title.myID)) ValuationGames.Add(title.myID, title);
                if (title.sellsTotal <= 0 || title.inDevelopment || title.schublade ||
                    title.pubAngebot || title.auftragsspiel || title.mainIP != title.myID) continue;

                // The fallback IP ID equals this title's ID, so its first match is already indexed.
                gameScript root = FindValuationIpRoot(title);
                if (!root) continue;
                long total;
                CompanyIpValues.TryGetValue(title.ownerID, out total);
                CompanyIpValues[title.ownerID] = unchecked(total + VanillaIpValueFromRoot(title, root, main));
            }
            _valuationMain = main;
            _valuationGames = titles;
            _valuationYear = main.year;
            _valuationMonth = main.month;
            _valuationWeek = main.week;
        }

        private static gameScript FindValuationIpRoot(gameScript title)
        {
            if (title.script_mainIP) return title.script_mainIP;
            gameScript root;
            return title.mainIP != -1 && ValuationGames.TryGetValue(title.mainIP, out root) ? root : null;
        }

        private static long VanillaIpValueFromRoot(gameScript title, gameScript root, mainScript main)
        {
            // Mirror GetIpWert's single-precision operations and native RoundToInt.
            float points = root.ipPunkte;
            if (points > 1000f) points = 1000f;
            if (!(points > 0f)) return 0L;
            int rate;
            if (points <= 50f) rate = 250;
            else if (points <= 100f) rate = 500;
            else if (points <= 150f) rate = 1000;
            else if (points <= 200f) rate = 2000;
            else if (points <= 250f) rate = 3000;
            else if (points <= 300f) rate = 4000;
            else if (points <= 350f) rate = 6000;
            else if (points <= 400f) rate = 10000;
            else if (points <= 450f) rate = 15000;
            else if (points <= 500f) rate = 20000;
            else if (points <= 600f) rate = 30000;
            else if (points <= 700f) rate = 40000;
            else if (points <= 800f) rate = 55000;
            else if (points <= 900f) rate = 70000;
            else rate = 100000;

            float amount = (int)points * rate;
            float months = (title.mS_ ? title.mS_ : main).PassedMonth();
            if (months > 600f) months = 600f;
            amount = amount * 0.1f * (months * 0.035f);
            if (amount > 200000000f) amount = 200000000f;
            return Mathf.RoundToInt(amount);
        }

        public static long GetRankedIpWert(gameScript title)
        {
            if (!title) return 0L;
            mainScript main = title.mS_;
            games source = title.games_ ? title.games_ : main ? main.games_ : null;
            if (!main || !source || source.arrayGamesScripts == null) return GetEffectiveIpWert(title);

            RefreshCompanyValuations(main, source.arrayGamesScripts);
            gameScript root = FindValuationIpRoot(title);
            long vanilla = root ? VanillaIpValueFromRoot(title, root, main) : 0L;
            return ApplyFranchiseIpValue(root ? root : title, main, vanilla);
        }
    }
}
