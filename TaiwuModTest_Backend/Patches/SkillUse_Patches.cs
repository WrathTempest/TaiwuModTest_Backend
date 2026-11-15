using GameData.Common;
using GameData.Domains;
using GameData.Domains.Combat;
using GameData.Domains.CombatSkill;
using HarmonyLib;
using Redzen.Random;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TaiwuModTest_Backend.Utils;

namespace TaiwuModTest_Backend.Patches
{
    [HarmonyPatch]
    [HarmonyPriority(0)]
    public class SkillUse_Patches
    {
        [HarmonyPatch(typeof(CombatSkill), "CalcRequirementsPower")]
        [HarmonyPostfix]
        public static void ProficiencyMultiplier(CombatSkill __instance, ref short __result)
        {
            CombatSkillKey skillKey = Helpers.GetPrivateField<CombatSkillKey>(__instance, "_id");
            if (skillKey.CharId != BossPlugin.TaiwuID) return;
            if (!Helpers.HasCustomFeature()) return;
            if (!BossPlugin.MaxPower) return;
            __result = __instance.GetMaxPower();
        }


        /*
        [HarmonyPatch(typeof(CombatDomain), "CalcProficiencyDeltaTarget")]
        [HarmonyPostfix]
        public static void ProficiencyMultiplier(CombatSkillKey key, ref int __result)
        {
            if (key.CharId != BossPlugin.TaiwuID) return;
            int delta = __result;
            int currProf = DomainManager.Extra.TryGetElement_CombatSkillProficiencies(key, out int value) ? value : -1;
            if (currProf >= 0 && currProf < 300)
            {
                delta = 300 - currProf;
            }
            else
            {
                delta *= 10;
            }
            __result = delta;
        }
        */

        [HarmonyPatch(typeof(GameData.Domains.Character.Character), "GetCombatSkillGridCost")]
        [HarmonyPostfix]
        public static void SkillGridCost(GameData.Domains.Character.Character __instance, ref sbyte __result)
        {
            if (DomainManager.Taiwu.GetTaiwu() == null) return;
            if (BossPlugin.TaiwuID != __instance.GetId()) return;
            __result = 1;
        }

        [HarmonyPatch(typeof(CombatDomain), "SkillCostEnough")]
        [HarmonyPostfix]
        public static void RemoveSkillCost(CombatCharacter character, ref bool __result)
        {
            if (character.GetId() != BossPlugin.TaiwuID) return;
            if (!BossPlugin.FreeSkills) return;
            __result = true;
        }

        [HarmonyPatch(typeof(CombatDomain), "WeaponHasNeedTrick")]
        [HarmonyPostfix]
        public static void RemoveWeaponTrickCost(CombatCharacter character, ref bool __result)
        {
            if (character.GetId() != BossPlugin.TaiwuID) return;
            if (!BossPlugin.FreeSkills) return;
            __result = true;
        }

        [HarmonyPatch(typeof(CombatDomain), "HasNeedTrick")]
        [HarmonyPostfix]
        public static void RemoveTrickCost(CombatCharacter character, ref bool __result)
        {
            if (character.GetId() != BossPlugin.TaiwuID) return;
            if (!BossPlugin.FreeSkills) return;
            __result = true;
        }

        [HarmonyPatch(typeof(CombatDomain), "UpdateSkillCanUse", new Type[] { typeof(DataContext), typeof(CombatCharacter), typeof(short) })]
        [HarmonyPrefix]
        public static void PatchSkillKeys(CombatDomain __instance, DataContext context, CombatCharacter character, short skillId)
        {
            //if (character.GetId() != TaiwuID) return;
            CombatSkillKey skillKey = new CombatSkillKey(character.GetId(), skillId);
            if (__instance.CombatSkillDataExist(skillKey)) return;
            Helpers.Call(__instance, "AddCombatSkillData", context, character.GetId(), skillId);

        }
        //prevent skill bans in events and specific battles
        [HarmonyPatch(typeof(CombatDomain), "SkillCanUseInCurrCombat")]
        [HarmonyPostfix]
        public static void AttackPrepareAniPatch2(CombatDomain __instance, int charId, ref bool __result)
        {
            if (!Helpers.HasCustomFeature()) return;
            if (charId != BossPlugin.TaiwuID) return;
            __result = true;
        }

    }
}
