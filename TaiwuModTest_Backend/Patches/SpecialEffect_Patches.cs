using Config;
using GameData.Common;
using GameData.Domains;
using GameData.Domains.Combat;
using GameData.Domains.CombatSkill;
using GameData.Domains.SpecialEffect;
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
    public class SpecialEffect_Patches
    {
        [HarmonyPatch(typeof(SpecialEffectDomain), "Add", new Type[]
        {
            typeof(DataContext),
            typeof(int),
            typeof(short),
            typeof(sbyte),
            typeof(sbyte)
        })]
        [HarmonyPrefix]
        public static bool CustomEffectPatch(SpecialEffectDomain __instance, int charId, short skillTemplateId, sbyte effectActiveType, sbyte direction, DataContext context)
        {

            CombatSkillItem combatSkillItem = Config.CombatSkill.Instance[skillTemplateId];
            SpecialEffectItem specialEffectItem = SpecialEffect.Instance[(short)combatSkillItem.ReverseEffectID];
            foreach (CustomEffect effect in BossPlugin.CustomEffectDict)
            {
                if (specialEffectItem.ClassName == effect.ClassName)
                {
                    return false;
                }
            }
            return true;
        }

        //patch for defense skills
        [HarmonyPatch(typeof(CombatDomain), "ApplyAgileOrDefenseSkill")]
        [HarmonyPrefix]
        [HarmonyPriority(0)]
        public static void ApplyDefenseEffect(CombatDomain __instance, CombatCharacter character, CombatSkillItem skillConfig)
        {
            if (character.GetId() != BossPlugin.TaiwuID) return;
            if (!character.IsAlly) return;
            if (skillConfig.EquipType != 3) return;
            short skillTemplateId = skillConfig.TemplateId;
            DataContext context = __instance.Context;
            short charId = (short)BossPlugin.TaiwuID;
            CombatSkillKey skillKey = new CombatSkillKey(charId, skillTemplateId);
            if (!__instance.CombatSkillDataExist(skillKey) && skillTemplateId > 0)
            {
                CombatSkillData skillData = new CombatSkillData(skillKey);
                Helpers.Call(__instance, "AddElement_SkillDataDict", skillKey, skillData);
                skillData.SetLeftCdFrame(0, context);
            }
            if (DomainManager.SpecialEffect != null)
            {
                CombatSkillItem combatSkillItem = Config.CombatSkill.Instance[skillTemplateId];
                SpecialEffectItem specialEffectItem = SpecialEffect.Instance[(short)combatSkillItem.ReverseEffectID];
                foreach (CustomEffect effect in BossPlugin.CustomEffectDict)
                {
                    if (specialEffectItem.ClassName == effect.ClassName)
                    {
                        foreach (var kv in effect.Effects)
                        {
                            if (SpecialEffect.Instance[kv.Key].EffectActiveType == 0)
                            {
                                Helpers.ApplySpecialEffect(DomainManager.SpecialEffect, context, skillKey, kv.Value, 0);
                            }
                        }
                        break;
                    }
                }
            }

        }

        //need patch for agile skills
        [HarmonyPatch(typeof(CombatCharacter), "OnFrameBegin")]
        [HarmonyPrefix]
        public static void AddSpecialEffect(CombatCharacter __instance)
        {
            //this is a custom function for agile skills with custom class to work!
            if (__instance.GetId() != BossPlugin.TaiwuID) return;
            if (!__instance.IsAlly) return;
            if (__instance.NeedAddEffectAgileSkillId <= 0) return; //currently for agile skills only!
            short skillTemplateId = __instance.NeedAddEffectAgileSkillId;
            if (Config.CombatSkill.Instance[skillTemplateId] != null)
            {
                CombatDomain combatDomain = DomainManager.Combat;
                DataContext context = __instance.GetDataContext();
                short charId = (short)BossPlugin.TaiwuID;
                CombatSkillKey skillKey = new CombatSkillKey(charId, skillTemplateId);
                if (!combatDomain.CombatSkillDataExist(skillKey) && skillTemplateId > 0)
                {
                    CombatSkillData skillData = new CombatSkillData(skillKey);
                    Helpers.Call(combatDomain, "AddElement_SkillDataDict", skillKey, skillData);
                    skillData.SetLeftCdFrame(0, context);
                }
                if (DomainManager.SpecialEffect != null)
                {
                    CombatSkillItem combatSkillItem = Config.CombatSkill.Instance[skillTemplateId];
                    SpecialEffectItem specialEffectItem = SpecialEffect.Instance[(short)combatSkillItem.ReverseEffectID];
                    foreach (CustomEffect effect in BossPlugin.CustomEffectDict)
                    {
                        if (specialEffectItem.ClassName == effect.ClassName)
                        {
                            foreach (var kv in effect.Effects)
                            {
                                if (combatSkillItem.EquipType == 2)
                                {
                                    Helpers.ApplySpecialEffect(DomainManager.SpecialEffect, context, skillKey, kv.Value, SpecialEffect.Instance[kv.Key].EffectActiveType);
                                }
                            }
                            __instance.NeedAddEffectAgileSkillId = -1;
                            break;
                        }
                    }

                }

            }


        }

        [HarmonyPatch(typeof(CombatCharacterStatePrepareSkill), "OnEnter")]
        [HarmonyPrefix]
        public static void AddSpecialEffect(CombatCharacterStatePrepareSkill __instance)
        {
            CombatCharacter combatChar = Helpers.GetPrivateField<CombatCharacter>(__instance, "CombatChar");
            if (!combatChar.IsAlly) return;
            if (combatChar == null) return;
            short charId = (short)combatChar.GetId();
            DataContext context = combatChar.GetDataContext();
            if (charId != BossPlugin.TaiwuID) return;
            short skillTemplateId = (combatChar.NeedUseSkillFreeId >= 0 ? combatChar.NeedUseSkillFreeId : combatChar.NeedUseSkillId);
            if (skillTemplateId >= 0)
            {
                CombatSkillKey skillKey = new CombatSkillKey(charId, skillTemplateId);
                if (!DomainManager.Combat.CombatSkillDataExist(skillKey) && skillTemplateId > 0)
                {
                    CombatSkillData skillData = new CombatSkillData(skillKey);
                    Helpers.Call(DomainManager.Combat, "AddElement_SkillDataDict", skillKey, skillData);
                    skillData.SetLeftCdFrame(0, context);
                }
                if (DomainManager.SpecialEffect != null)
                {
                    if (Config.CombatSkill.Instance[skillTemplateId] != null)
                    {
                        CombatSkillItem combatSkillItem = Config.CombatSkill.Instance[skillTemplateId];
                        SpecialEffectItem specialEffectItem = SpecialEffect.Instance[(short)combatSkillItem.ReverseEffectID];
                        foreach (CustomEffect effect in BossPlugin.CustomEffectDict)
                        {
                            if (specialEffectItem.ClassName == effect.ClassName)
                            {
                                foreach (var kv in effect.Effects)
                                {
                                    if (SpecialEffect.Instance[kv.Key].EffectActiveType == 0 && combatSkillItem.EquipType != 2)
                                    {
                                        FileLogger.Info($"Adding Effect of skill: {combatSkillItem.Name}, type: {kv.Value.Name}, SkillKey: {skillKey.CharId}, {skillKey.SkillTemplateId}");
                                        Helpers.ApplySpecialEffect(DomainManager.SpecialEffect, context, skillKey, kv.Value, 0);
                                    }
                                }
                                break;
                            }
                        }

                    }

                }

            }
        }

        [HarmonyPatch(typeof(CombatCharacter), "Init")]
        [HarmonyPostfix]
        public static void InitSkill(CombatCharacter __instance, CombatDomain combatDomain, int characterId, DataContext context)
        {
            if (__instance.GetId() != BossPlugin.TaiwuID) return;
            if (!__instance.IsAlly) return;
            //this emulates the EnableEnterCombatSkill() function of adding special effects
            GameData.Domains.Character.Character taiwu = __instance.GetCharacter();
            short charId = (short)BossPlugin.TaiwuID;
            foreach (short skillTemplateId in taiwu.GetEquippedCombatSkills().ToList())
            {
                CombatSkillKey skillKey = new CombatSkillKey(charId, skillTemplateId);
                if (!combatDomain.CombatSkillDataExist(skillKey) && skillTemplateId > 0)
                {
                    CombatSkillData skillData = new CombatSkillData(skillKey);
                    Helpers.Call(combatDomain, "AddElement_SkillDataDict", skillKey, skillData);
                    skillData.SetLeftCdFrame(0, context);
                }
                if (DomainManager.SpecialEffect != null)
                {
                    if (Config.CombatSkill.Instance[skillTemplateId] != null)
                    {
                        CombatSkillItem combatSkillItem = Config.CombatSkill.Instance[skillTemplateId];
                        SpecialEffectItem specialEffectItem = SpecialEffect.Instance[(short)combatSkillItem.ReverseEffectID];
                        foreach (CustomEffect effect in BossPlugin.CustomEffectDict)
                        {
                            if (specialEffectItem.ClassName == effect.ClassName)
                            {
                                foreach (var kv in effect.Effects)
                                {
                                    if (SpecialEffect.Instance[kv.Key].EffectActiveType == 1 && combatSkillItem.EquipType != 2)
                                    {
                                        Helpers.ApplySpecialEffect(DomainManager.SpecialEffect, context, skillKey, kv.Value, 1);
                                    }
                                }
                                break;
                            }
                        }
                    }

                }


            }
        }

    }
}
