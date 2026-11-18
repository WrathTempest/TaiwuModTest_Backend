using GameData.Common;
using GameData.Domains.Combat;
using GameData.Domains.CombatSkill;
using GameData.Domains.Extra;
using GameData.Utilities;
using HarmonyLib;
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
    public class LegendaryBook_Patches
    {

        [HarmonyPatch(typeof(ExtraDomain), "UnlockLegendaryBookBonus")]
        [HarmonyPostfix]
        public static void UnlockAllBonuses(
            ExtraDomain __instance,
            DataContext context,
            sbyte skillType,
            bool isYin)
        {
            if (!BossPlugin.LegendaryBookMax)
                return;

            SByteList yin = Helpers.GetPrivateField<SByteList>(
                __instance, "_legendaryBookBonusCountYin");

            SByteList yang = Helpers.GetPrivateField<SByteList>(
                __instance, "_legendaryBookBonusCountYang");

            // Initialize Yin.
            if (yin.Items == null)
                yin.Items = new List<sbyte>();

            // Initialize Yang.
            if (yang.Items == null)
                yang.Items = new List<sbyte>();

            // Ensure both lists contain all 14 entries.
            while (yin.Items.Count < 14)
                yin.Items.Add(0);

            while (yang.Items.Count < 14)
                yang.Items.Add(0);

            // Unlock categories of current skill
            yin.Items[(int)skillType] = 12;
            yang.Items[(int)skillType] = 12;

            // Update the domain data.
            Helpers.Call(
                __instance,
                "SetLegendaryBookBonusCountYin",
                yin,
                context);

            Helpers.Call(
                __instance,
                "SetLegendaryBookBonusCountYang",
                yang,
                context);
        }



    }
}
