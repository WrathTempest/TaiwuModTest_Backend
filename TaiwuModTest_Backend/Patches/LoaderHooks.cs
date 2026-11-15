using GameData.Domains.Combat;
using GameData.Domains.CombatSkill;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TaiwuModTest_Backend.Patches
{
    [HarmonyPatch]
    [HarmonyPriority(0)]
    public class LoaderHooks
    {
        [HarmonyPatch(typeof(CombatSkillDomain), "InitializeOnInitializeGameDataModule")]
        [HarmonyPrefix]
        public static void InitializeEquipSkills()
        {
            BossPlugin.MergeModData();
            BossPlugin.InitializeModData();
            BossPlugin.UpdatePlayerChar();
        }

        [HarmonyPatch(typeof(CombatDomain), "InitializeOnInitializeGameDataModule")]
        [HarmonyPrefix]
        public static void InitializeBossData()
        {
            BossPlugin.MergeModData();
            BossPlugin.InitializeModData();
            BossPlugin.UpdatePlayerChar();
        }

    }
}
