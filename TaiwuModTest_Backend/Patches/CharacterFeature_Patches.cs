using Config;
using GameData.Common;
using GameData.Domains;
using GameData.Domains.Character;
using GameData.Domains.Combat;
using GameData.Domains.CombatSkill;
using GameData.Domains.Map;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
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
            //update this whenever number of protagfeatures change!
            if (protagonistFeatureId <= 47) return true;
            if (protagonistFeatureId == 48)
            {
                InitializeModFeatures(__instance);
            }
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

    }
}
