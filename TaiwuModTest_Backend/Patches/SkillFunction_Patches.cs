using GameData.Combat.Math;
using GameData.Common;
using GameData.DomainEvents;
using GameData.Domains.Combat;
using GameData.Domains.CombatSkill;
using GameData.Domains.SpecialEffect;
using GameData.Domains.SpecialEffect.CombatSkill.Common.Neigong;
using GameData.Domains.SpecialEffect.CombatSkill.XiangShu.Attack.ZiWuXiao;
using GameData.Domains.SpecialEffect.CombatSkill.Xuannvpai.Neigong;
using GameData.GameDataBridge;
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
    public class SkillFunction_Patches
    {
        [HarmonyPatch(typeof(TaiYinYiMingJue))]
        [HarmonyPatch(MethodType.Constructor)]
        [HarmonyPatch(new Type[] { typeof(CombatSkillKey) })]
        [HarmonyPostfix]
        public static void EnableTaiYin(TaiYinYiMingJue __instance, CombatSkillKey skillKey)
        {
         
            if (skillKey.CharId != BossPlugin.TaiwuID) return;
            if (!Helpers.HasCustomFeature()) return;
            if (__instance.CharObj == null) return;
            Helpers.SetPrivateField<sbyte>(__instance, "RequireGender", __instance.CharObj.GetGender());
        }

    }
}
