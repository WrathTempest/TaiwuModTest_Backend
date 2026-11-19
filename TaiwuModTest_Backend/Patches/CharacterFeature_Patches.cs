using Config;
using GameData.Common;
using GameData.Domains;
using GameData.Domains.Character;
using GameData.Domains.Combat;
using GameData.Domains.CombatSkill;
using GameData.Domains.Map;
using GameData.Utilities;
using HarmonyLib;
using Redzen.Random;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using TaiwuModTest_Backend.Logging;
using TaiwuModTest_Backend.Utils;

namespace TaiwuModTest_Backend.Patches
{
    [HarmonyPatch]
    [HarmonyPriority(0)]
    public class CharacterFeature_Patches
    {
        public static int featureConfigCount;

        [HarmonyPatch(typeof(GameData.Domains.Character.Character), "get_CanAffectedByCombatDifficulty")]
        [HarmonyPostfix]
        public static void ModifyExtraNeili(GameData.Domains.Character.Character __instance, ref bool __result)
        {
            if (__instance.GetTemplateId() != BossPlugin.Taiwu_Template) return;
            __result = false;
        }

        [HarmonyPatch(typeof(GameData.Domains.Character.Character), "GetFame")]
        [HarmonyPostfix]
        public static void ModifyFame(GameData.Domains.Character.Character __instance, ref sbyte __result)
        {
            if (__instance.GetId() != BossPlugin.TaiwuID) return;
            if (!BossPlugin.MaxFame) return;
            __result = 100;
        }

        [HarmonyPatch(typeof(GameData.Domains.Character.Character), "SetBaseNeiliAllocation")]
        [HarmonyPostfix]
        public static void ModifyExtraNeili(GameData.Domains.Character.Character __instance, NeiliAllocation baseNeiliAllocation, DataContext context)
        {
            if (__instance.GetId() != BossPlugin.TaiwuID) return;
            if (!BossPlugin.DoubleNeili) return;
            __instance.SetExtraNeiliAllocation(baseNeiliAllocation, context);
        }

        [HarmonyPatch(typeof(GameData.Domains.Character.Character), "OfflineApplyProtagonistFeature")]
        [HarmonyPrefix]
        public static bool GiveFeatures(GameData.Domains.Character.Character __instance, short protagonistFeatureId)
        {
            int modId;
            if (!ModIdResolver.TryGetId("ProtagonistFeatureItem", "HeavenlyDemon", out modId))
                return true;                       // loader not ready: let vanilla run
            if (protagonistFeatureId != modId)
                return true;                       // a vanilla feature
            InitializeModFeatures(__instance);
            return false;
        }

        [HarmonyPatch(typeof(GameData.Domains.Character.Character), "OfflineCreateProtagonist")]
        [HarmonyPrefix]
        public static void CustomTaiwuTemplate(GameData.Domains.Character.Character __instance, ref short templateId)
        {
            BossPlugin.MergeModData();
            BossPlugin.InitializeModData();
            //if (DomainManager.Taiwu.GetTaiwu() != null) return;
            //if (!Helpers.HasCustomFeature()) return;
            if (!BossPlugin.CustomCharTemplate) return;

            List<CharacterItem> characters = ModConfigData.GetModConfigData<CharacterItem>("CharacterItem");
            if (characters[0] == null) return;
            FileLogger.Info($"In OfflineCreateProtag Patch!");
            Helpers.SetPrivateField<short>(__instance, "_templateId", characters[0].TemplateId);
            templateId = characters[0].TemplateId; //the first entry in the .Json will be the protagonist template ID.
        }

        [HarmonyPatch(typeof(GameData.Domains.Character.Character), "GetTitles")]
        [HarmonyPrefix]
        public static void TemplateID(GameData.Domains.Character.Character __instance, ref List<short> titleIds)
        {
            if (DomainManager.Taiwu.GetTaiwu() == null) return;
            BossPlugin.UpdatePlayerChar();
            if (BossPlugin.TaiwuID != __instance.GetId()) return;
            List<CharacterTitleItem> modTitles = ModConfigData.GetModConfigData<CharacterTitleItem>("CharacterTitleItem");
            if (modTitles[0] != null && __instance.GetXiangshuType() == 4)
            {
                //FileLogger.Info($"Adding Title ID: {modTitles[0].Name}");
                titleIds.Add(modTitles[0].TemplateId);
            }

        }

        //patch children spawned with illegal templates, important!
        [HarmonyPatch(typeof(CharacterDomain), "GenerateTemplateId")]
        [HarmonyPostfix]
        public static void patchIllegalChild(CharacterDomain __instance, short charBaseTemplateId, sbyte gender, ref short __result)
        {
            if (Config.Character.Instance[__result].CreatingType == 1) return; //valid type
            Random rng = new Random();
            int random_template = rng.Next(0, 31);
            __result = (short)(random_template + gender);
        }
        public static void InitializeModFeatures(GameData.Domains.Character.Character hero)
        {
            CharacterFeature instance = CharacterFeature.Instance;
            List<short> _featureIds = Helpers.GetPrivateField<List<short>>(hero, "_featureIds");
            featureConfigCount = instance.Count;
            BossPlugin.MergeModData();
            List<CharacterFeatureItem> features = ModConfigData.GetModConfigData<CharacterFeatureItem>("CharacterFeatureItem");
            if (featureConfigCount <= features[0].TemplateId)
            {
                return;
            }
            BossPlugin.UpdatePlayerChar();
            foreach (CharacterFeatureItem item in features)
            {
                _featureIds.Add(item.TemplateId);
            }
        }

        //Functions below to address errors in names?
        private static int _logged;

        [HarmonyPatch(typeof(FullName), nameof(FullName.GetName))]
        [HarmonyFinalizer]
        public static Exception GetName_Finalizer(
        Exception __exception,
        ref FullName __instance,
        sbyte gender,
        IReadOnlyDictionary<int, string> customTexts,
        ref ValueTuple<string, string> __result)
        {
            if (__exception == null) return null;

            if (_logged++ < 20)
            {
                var n = __instance;
                FileLogger.Info(
                    $"[GetName] {__exception.GetType().Name} | Gender={gender}, Type={n.Type}, " +
                    $"CustomSurname={n.CustomSurnameId}, CustomGiven={n.CustomGivenNameId}, " +
                    $"SurnameId={n.SurnameId}, Group={n.GivenNameGroupId}, " +
                    $"Suffix={n.GivenNameSuffixId}, GivenType={n.GivenNameType}, " +
                    $"CustomTextsNull={customTexts == null}, " +
                    $"LocalNamesNull={LocalNames.Instance?.AllNamesCore == null}, " +
                    $"LocalSurnamesNull={LocalSurnames.Instance?.SurnameCore == null}");
                var surnames = LocalSurnames.Instance?.SurnameCore;
                var groups = LocalNames.Instance?.AllNamesCore;
                var s = (surnames != null && n.SurnameId >= 0 && n.SurnameId < surnames.Length)
                    ? surnames[n.SurnameId] : null;
                var g = (groups != null && n.GivenNameGroupId >= 0 && n.GivenNameGroupId < groups.Length)
                    ? groups[n.GivenNameGroupId] : null;

                FileLogger.Info(
                    $"[GetName-diag] surnameEntryNull={s == null}, surnameTextNull={s?.Surname == null}, " +
                    $"groupNull={g == null}, apartMan={g?.ApartMan?.Length}, apartWoman={g?.ApartWoman?.Length}, " +
                    $"apartNeutral={g?.ApartNeutral?.Length}, serialMan={g?.SerialMan?.Length}, " +
                    $"serialWoman={g?.SerialWoman?.Length}, serialNeutral={g?.SerialNeutral?.Length}");
            }

            __result = new ValueTuple<string, string>("", "");
            return null;
        }

        private static int _hanFallbackLogged;
        private static readonly Dictionary<int, string> EmptyTexts = new Dictionary<int, string>();

        [HarmonyPatch(typeof(CharacterDomain), "GenerateRandomHanName",
            new Type[] { typeof(IRandomSource), typeof(int), typeof(short), typeof(sbyte), typeof(int) })]
        [HarmonyFinalizer]
        public static Exception GenerateRandomHanName_Finalizer(
            Exception __exception,
            IRandomSource random,
            int customSurnameId,
            short surnameId,
            sbyte gender,
            int elderBrothersCount,
            ref FullName __result)
        {
            try
            {
                // Vanilla succeeded and the name actually resolves: leave it alone.
                if (__exception == null && NameResolves(__result, gender, customSurnameId))
                    return null;

                if (_hanFallbackLogged++ < 20)
                    FileLogger.Info($"[GenerateRandomHanName] Using fallback. " +
                        $"Reason={(__exception != null ? __exception.GetType().Name : "unresolvable result")}, " +
                        $"Gender={gender}, Elder={elderBrothersCount}, Surname={surnameId}, Custom={customSurnameId}");

                __result = BuildFallbackName(random, customSurnameId, surnameId, gender, elderBrothersCount);
            }
            catch (Exception ex)
            {
                FileLogger.Info($"[GenerateRandomHanName] Fallback failed: {ex}");
                __result = default(FullName);
            }
            return null; // swallow any exception from vanilla
        }

        private static bool NameResolves(FullName n, sbyte gender, int customSurnameId)
        {
            try
            {
                var r = n.GetName(gender, EmptyTexts);
                if (string.IsNullOrEmpty(r.Item2)) return false;
                // A custom surname lives in customTexts, so only check normal surnames.
                if (customSurnameId < 0 && string.IsNullOrEmpty(r.Item1)) return false;
                return true;
            }
            catch { return false; }
        }

        private static bool SurnameValid(int id)
        {
            var core = LocalSurnames.Instance?.SurnameCore;
            return core != null && id >= 0 && id < core.Length && id <= short.MaxValue
                && core[id] != null && !string.IsNullOrEmpty(core[id].Surname);
        }

        private static bool GroupEligible(int i, int elder)
        {
            if (elder < 0) return i >= 100;
            if (elder == 0) return i == 0 || i >= 100;
            return i == elder;
        }

        // Returns the number of usable names for this group/type, or 0 if any needed array is null.
        private static int NameCount(HanNameItem g, bool unattached, sbyte gender)
        {
            if (g == null) return 0;
            string[] byGender = unattached
                ? (gender == 1 ? g.ApartMan : g.ApartWoman)
                : (gender == 1 ? g.SerialMan : g.SerialWoman);
            string[] neutral = unattached ? g.ApartNeutral : g.SerialNeutral;
            if (byGender == null || neutral == null) return 0;
            int total = byGender.Length + neutral.Length;
            return total <= short.MaxValue ? total : 0;
        }

        private static FullName BuildFallbackName(
            IRandomSource random, int customSurnameId, short surnameId, sbyte gender, int elderBrothersCount)
        {
            if (gender != 0 && gender != 1) gender = 0;

            var groups = LocalNames.Instance?.AllNamesCore;
            if (groups == null || groups.Length == 0)
                return default(FullName);

            // Surname: keep the supplied one if valid, otherwise pick a valid one.
            short finalSurname = surnameId;
            if (customSurnameId < 0 && !SurnameValid(surnameId))
            {
                var surnames = LocalSurnames.Instance?.SurnameCore;
                var valid = new List<short>();
                if (surnames != null)
                    for (int i = 0; i < surnames.Length && i <= short.MaxValue; i++)
                        if (SurnameValid(i)) valid.Add((short)i);

                if (valid.Count == 0) return default(FullName);
                finalSurname = valid[random.Next(valid.Count)];
            }

            // Try the requested group rules first; if nothing is usable, fall back to the general pool.
            int[] elderPasses = elderBrothersCount < 0 ? new[] { -1 } : new[] { elderBrothersCount, -1 };

            foreach (int elder in elderPasses)
            {
                var gIds = new List<int>();
                var gUnattached = new List<bool>();
                var gCounts = new List<int>();
                int total = 0;

                for (int i = 0; i < groups.Length && i <= short.MaxValue; i++)
                {
                    if (!GroupEligible(i, elder)) continue;

                    int apart = NameCount(groups[i], true, gender);
                    if (apart > 0) { gIds.Add(i); gUnattached.Add(true); gCounts.Add(apart); total += apart; }

                    int serial = NameCount(groups[i], false, gender);
                    if (serial > 0) { gIds.Add(i); gUnattached.Add(false); gCounts.Add(serial); total += serial; }
                }

                if (total <= 0) continue;

                for (int attempt = 0; attempt < 30; attempt++)
                {
                    // Weighted pick, same idea as vanilla.
                    int roll = random.Next(total);
                    int k = 0;
                    while (k < gCounts.Count - 1 && roll >= gCounts[k]) { roll -= gCounts[k]; k++; }

                    int elementId = random.Next(gCounts[k]);
                    int givenType = gUnattached[k] ? (random.CheckPercentProb(35) ? 0 : 1) : 2;

                    var candidate = new FullName(customSurnameId, -1, finalSurname,
                        (short)gIds[k], (short)elementId, (sbyte)givenType);

                    if (NameResolves(candidate, gender, customSurnameId))
                        return candidate;
                }
            }

            return default(FullName);
        }



    }
}
