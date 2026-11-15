using GameData.Domains.Character;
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
    public class VisualAge_Patches
    {
        [HarmonyPatch(typeof(Character), nameof(Character.IsAbleToGrowBeards))]
        [HarmonyPostfix]
        public static void Beards(ref ValueTuple<bool, bool> __result)
        {
            if (!BossPlugin.RemoveAgeMarkers) return;
            __result = new ValueTuple<bool, bool>(false, false);
        }

        [HarmonyPatch(typeof(Character), nameof(Character.IsAbleToGrowBeard1))]
        [HarmonyPostfix]
        public static void Beard1(ref bool __result)
        {
            if (!BossPlugin.RemoveAgeMarkers) return;
            __result = false;
        }

        [HarmonyPatch(typeof(Character), nameof(Character.IsAbleToGrowBeard2))]
        [HarmonyPostfix]
        public static void Beard2(ref bool __result)
        {
            if (!BossPlugin.RemoveAgeMarkers) return;
            __result = false;
        }

        [HarmonyPatch(typeof(Character), nameof(Character.IsAbleToGrowWrinkle1))]
        [HarmonyPostfix]
        public static void Wrinkle1(ref bool __result)
        {
            if (!BossPlugin.RemoveAgeMarkers) return;
            __result = false;
        }

        [HarmonyPatch(typeof(Character), nameof(Character.IsAbleToGrowWrinkle2))]
        [HarmonyPostfix]
        public static void Wrinkle2(ref bool __result)
        {
            if (!BossPlugin.RemoveAgeMarkers) return;
            __result = false;
        }
        [HarmonyPatch(typeof(Character), nameof(Character.IsAbleToGrowWrinkle3))]
        [HarmonyPostfix]
        public static void Wrinkle3(ref bool __result)
        {
            if (!BossPlugin.RemoveAgeMarkers) return;
            __result = false;
        }

    }
}
