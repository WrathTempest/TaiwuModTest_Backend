using Config;
using GameData.Common;
using GameData.Domains;
using GameData.Domains.Combat;
using GameData.Domains.CombatSkill;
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
    public class WeaponAnim_Patches
    {
        private static sbyte _currentTrick;
        private static readonly List<sbyte> tricks = new List<sbyte>() { 3, 4, 5, 9, 10, 13, 14 };

        [HarmonyPatch(typeof(CombatCharacterStateAttack), "StartAttack")]
        [HarmonyPrefix]
        public static void AttackPrepareAniPatch3(CombatCharacterStateAttack __instance)
        {
            if (BossPlugin.IsBossEnabled()) return;
            CombatCharacter CombatChar = Helpers.GetPrivateField<CombatCharacter>(__instance, "CombatChar");
            if (CombatChar.GetId() != BossPlugin.TaiwuID && CombatChar.GetCharacter().GetTemplateId() != BossPlugin.Taiwu_Template) return;
            sbyte _trickType = Helpers.GetPrivateField<sbyte>(__instance, "_trickType");
            if (_trickType == 21)
            {
                TrickTypeItem trick = Config.TrickType.Instance[_trickType];
                Helpers.SetPrivateField<sbyte[]>(trick, "AttackDistance", Config.TrickType.Instance[_currentTrick].AttackDistance);
            }
        }

        [HarmonyPatch(typeof(CombatDomain), "GetFailAnimationAndSound")]
        [HarmonyPrefix]
        public static bool AttackPrepareAniPatch(CombatDomain __instance, CombatCharacter attacker, DataContext context, ref ValueTuple<string, string, string> __result, bool kill)
        {
            if (BossPlugin.IsBossEnabled()) return true;
            if (attacker.GetId() != BossPlugin.TaiwuID && attacker.GetCharacter().GetTemplateId() != BossPlugin.Taiwu_Template) return true;
            if (!kill) return true;
            GameData.Domains.Item.Weapon weapon = DomainManager.Item.GetElement_Weapons(__instance.GetUsingWeaponKey(attacker).Id);
            TrickTypeItem trickConfig = Config.TrickType.Instance[_currentTrick];
            int weaponAction = (int)weapon.GetWeaponAction();
            List<string> aniRandomPool = trickConfig.ExecuteAni[weaponAction];
            List<string> particleRandomPool = trickConfig.ExecuteParticle[weaponAction];
            List<string> soundRandomPool = trickConfig.ExecuteSound[weaponAction];
            int index = context.Random.Next(aniRandomPool.Count);
            __result = new ValueTuple<string, string, string>(aniRandomPool[index], particleRandomPool[index], soundRandomPool[index]);
            return false;
        }

        [HarmonyPatch(typeof(CombatCharacter), nameof(CombatCharacter.GetPrepareAttackAni))]
        [HarmonyPrefix]
        public static void AttackPrepareAniPatch(CombatCharacter __instance, ref sbyte trickType)
        {
            if (BossPlugin.IsBossEnabled()) return;
            if (__instance.GetId() == BossPlugin.TaiwuID || __instance.GetCharacter().GetTemplateId() == BossPlugin.Taiwu_Template)
            {
                
                if (trickType == 21)
                {
                    Random rng = new Random();
                    int idx = rng.Next(0, tricks.Count);
                    trickType = tricks[idx];
                    _currentTrick = trickType;
                }
            }

        }

        

        [HarmonyPatch(typeof(CombatCharacter), nameof(CombatCharacter.GetAttackEffect))]
        [HarmonyPrefix]
        public static void AttackPrepareAniPatch2(CombatCharacter __instance, ref sbyte trickType)
        {
            if (BossPlugin.IsBossEnabled()) return;
            if (__instance.GetId() == BossPlugin.TaiwuID || __instance.GetCharacter().GetTemplateId() == BossPlugin.Taiwu_Template)
            {
                trickType = _currentTrick;
            }
        }

    }
}
