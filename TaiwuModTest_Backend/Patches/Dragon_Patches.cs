using GameData.Common;
using GameData.Domains.Combat;
using GameData.Domains.CombatSkill;
using GameData.Domains.Extra;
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
    public class Dragon_Patches
    {
        [HarmonyPatch(typeof(ExtraDomain), "ChangeJiaoTamePoint")]
        [HarmonyPostfix]
        public static void ChangeTame(ExtraDomain __instance, DataContext context, GameData.DLC.FiveLoong.Jiao jiao)
        {
            if (!BossPlugin.MaxJiao) return;
            jiao.TamePoint = 100;
            __instance.SetJiao(context, jiao);
        }

        [HarmonyPatch(typeof(ExtraDomain), "AddJiaoProperty")]
        [HarmonyPrefix]
        public static void ChangeTame(ExtraDomain __instance, DataContext context, GameData.DLC.FiveLoong.Jiao jiao, short propertyTemplateId, ref int delta)
        {
            if (!BossPlugin.MaxJiao) return;
            jiao.TamePoint = 100;
            jiao.Properties = new GameData.DLC.FiveLoong.JiaoProperty(100);
            if (delta < 0) delta *= -1;
            
        }

    }
}
