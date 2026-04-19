using GameData.Common;
using GameData.DomainEvents;
using GameData.Domains;
using GameData.Domains.Combat;
using GameData.Domains.Combat.Ai;
using GameData.Domains.CombatSkill;
using GameData.Domains.Taiwu.Profession;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using TaiwuModTest_Backend.Utils;

namespace TaiwuModTest_Backend.Patches
{
    [HarmonyPatch]
    [HarmonyPriority(0)]
    public class Misc_Patches
    {
        [HarmonyPatch(typeof(GameData.Domains.Character.Character), "HasVirginity")]
        [HarmonyPostfix]
        public static void VirginityPatch(GameData.Domains.Character.Character __instance, ref bool __result)
        {
            if (__instance.GetId() != BossPlugin.TaiwuID) return;
            __result = true;

        }

        [HarmonyPatch(typeof(GameData.Domains.Character.Character), "GetInteractionGrade")]
        [HarmonyPostfix]
        public static void InteractionGrade(GameData.Domains.Character.Character __instance, ref sbyte __result)
        {
            if (!Helpers.HasCustomFeature()) return;
            if (__instance.GetId() != BossPlugin.TaiwuID) return;
            __result = 8;

        }

        [HarmonyPatch(typeof(ProfessionSkillHandle), "UnpackCrossArchiveProfession")]
        [HarmonyPostfix]
        public static void Immortality(DataContext context)
        {
            if (!Helpers.HasCustomFeature()) return;
            GameData.Domains.Character.Character taiwu = DomainManager.Taiwu.GetTaiwu();
            if (taiwu.GetCurrAge() > 16)
            {
                taiwu.SetCurrAge(16, context);
            }

        }
        [HarmonyPatch(typeof(GameData.Domains.CombatSkill.CombatSkill), "CalcCurrInnerRatio")]
        [HarmonyPostfix]
        public static void ModifyInnerRatio(GameData.Domains.CombatSkill.CombatSkill __instance, ref sbyte __result)
        {
            if (__instance.GetId().CharId != BossPlugin.TaiwuID) return;
            if (!BossPlugin.ModifyRatio) return;
            if (!Helpers.HasCustomFeature()) return;
            __result = (sbyte)BossPlugin.InnerRatio;

        }

        [HarmonyPatch(typeof(GameData.Domains.CombatSkill.CombatSkill), "PowerMatchAffectRequire")]
        [HarmonyPrefix]
        public static bool PowerMatchAffectRequire_Patch(GameData.Domains.CombatSkill.CombatSkill __instance, ref bool __result, int power, int index)
        {
            int i = 0;
            foreach (int requirePower in __instance.GetAffectRequirePower())
            {
                bool flag = i++ == index;
                if (flag)
                {
                    return true;
                }
            }
            __result = true;
            return false;
        }

        [HarmonyPatch(typeof(GameData.Domains.Character.Character), "CalcCurrInventoryLoad")]
        [HarmonyPostfix]
        public static void CharInventory(GameData.Domains.Character.Character __instance, ref int __result)
        {
            if (!Helpers.HasCustomFeature(__instance)) return;
            if (!BossPlugin.NoWeight) return;
            __result = 0;
        }

        [HarmonyPatch(typeof(CombatDomain), "GetDamageStepCollection")]
        [HarmonyPostfix]
        public static void BodyPartHealth(CombatDomain __instance, int charId, ref DamageStepCollection __result)
        {
            if (DomainManager.Taiwu.GetTaiwu == null) return;
            if (!BossPlugin.HealthBuff) return;
            if (charId != BossPlugin.TaiwuID) return;
            if (!Helpers.HasCustomFeature()) return;
            for (int i = 0; __result.OuterDamageSteps.Length > i; i++)
            {
                __result.OuterDamageSteps[i] = (int)(__result.OuterDamageSteps[i] * 1.5);
            }
            for (int i = 0; __result.InnerDamageSteps.Length > i; i++)
            {
                __result.InnerDamageSteps[i] = (int)(__result.InnerDamageSteps[i] * 1.5);
            }
            __result.FatalDamageStep = 9999;
            __result.MindDamageStep = (int)(__result.MindDamageStep * 1.5);
        }

        // patch needed for mirror battle
        [HarmonyPatch(typeof(AiController), "Init")]
        [HarmonyPrefix]
        public static bool AI_Init(AiController __instance)
        {
            Helpers.Call(__instance, "InitHazard");
            __instance.Environment.RegisterCallbacks();
            __instance.Memory.RegisterCallbacks();

            CombatCharacter combatCharacter = Helpers.GetPrivateField<CombatCharacter>(__instance, "_combatCharacter");

            if (combatCharacter != null && __instance.IsCombatDifficultyLevel2)
            {
                List<short> selfLearnedSkills = combatCharacter.GetCharacter().GetLearnedCombatSkills();
                int[] enemyTeam = combatCharacter.IsAlly
                    ? DomainManager.Combat.GetEnemyTeam()
                    : DomainManager.Combat.GetSelfTeam();

                foreach (int enemyId in enemyTeam)
                {
                    if (enemyId < 0)
                        continue;

                    List<short> attackSkillList = DomainManager.Combat
                        .GetElement_CombatCharacterDict(enemyId)
                        .GetAttackSkillList();

                    foreach (short skillId in attackSkillList)
                    {
                        if (!selfLearnedSkills.Contains(skillId))
                            continue;

                        var skillRecord = __instance.Memory.EnemyRecordDict[enemyId].SkillRecord;

                        if (!skillRecord.ContainsKey(skillId))
                        {
                            skillRecord.Add(skillId, new ValueTuple<int, int>(400, 0));
                        }
                    }
                }
            }

            return false;


        }
    }


}
