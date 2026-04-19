using Config;
using GameData.Common;
using GameData.Domains;
using GameData.Domains.Building;
using GameData.Domains.Character;
using GameData.Domains.Combat;
using GameData.Domains.CombatSkill;
using GameData.Domains.Item;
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
    public class Building_Patches
    {
        [HarmonyPatch(typeof(GameData.Domains.Building.SharedMethods), "HasBuildingCore")]
        [HarmonyPrefix]
        public static void AddCoreItem(BuildingBlockItem config)
        {
        }

    }
}
