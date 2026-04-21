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
        public static void UnlockAllBonuses(ExtraDomain __instance, DataContext context, sbyte skillType, bool isYin)
        {
            if (!BossPlugin.LegendaryBookMax) return;
            SByteList _legendaryBookBonusCountYin = Helpers.GetPrivateField<SByteList>(__instance, "_legendaryBookBonusCountYin");
            SByteList _legendaryBookBonusCountYang = Helpers.GetPrivateField<SByteList>(__instance, "_legendaryBookBonusCountYang");
            _legendaryBookBonusCountYin.Items[(int)skillType] = 12;
            _legendaryBookBonusCountYang.Items[(int)skillType] = 12;
            Helpers.Call(__instance, "SetLegendaryBookBonusCountYin", _legendaryBookBonusCountYin, context);
            Helpers.Call(__instance, "SetLegendaryBookBonusCountYang", _legendaryBookBonusCountYang, context);
        }

    }
}
