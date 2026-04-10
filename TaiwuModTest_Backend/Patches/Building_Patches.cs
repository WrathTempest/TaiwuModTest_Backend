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
        [HarmonyPatch(typeof(BuildingDomain), "CostBuildingCore")]
        [HarmonyPrefix]
        public static void AddCoreItem(BuildingDomain __instance, DataContext context, BuildingBlockItem configData)
        {
            GameData.Domains.Character.Character taiwu = DomainManager.Taiwu.GetTaiwu();
            if (configData.BuildingCoreItem == -1) return;
            if (!BossPlugin.BuildingCore) return;
            Inventory inventory = taiwu.GetInventory();
            bool exist = false;
            foreach (var kv in inventory.Items)
            {
                if (kv.Key.TemplateId == configData.BuildingCoreItem)
                {
                    exist = true;
                    if (kv.Value < 20)
                    {
                        taiwu.AddInventoryItem(context, kv.Key, 20);
                    }
                    
                }
               
            }
            if (!exist)
            {
                taiwu.CreateInventoryItem(context, 12, configData.BuildingCoreItem, 20);
            }
        }

    }
}
