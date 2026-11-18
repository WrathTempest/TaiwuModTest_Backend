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
    
    public class SpecialEffect_Patches
    {
        private static Type ResolveSpecialEffectType(string fullTypeName)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type = assembly.GetType(fullTypeName, false);

                if (type != null)
                    return type;
            }

            return null;
        }

        [HarmonyPatch(typeof(SpecialEffectDomain), "Add", new Type[]
        {
        typeof(DataContext),
        typeof(int),
        typeof(short),
        typeof(sbyte),
        typeof(sbyte)
        })]
        [HarmonyPrefix]
        [HarmonyPriority(0)]
        public static bool CustomEffectPatch(
            SpecialEffectDomain __instance,
            DataContext context,
            int charId,
            short skillTemplateId,
            sbyte effectActiveType,
            sbyte direction)
        {
            CombatSkillKey skillKey = new CombatSkillKey(charId, skillTemplateId);

            var skill = DomainManager.CombatSkill
                .GetElement_CombatSkills(skillKey);

            CombatSkillItem skillConfig =
                Config.CombatSkill.Instance[skillTemplateId];

            if (direction < 0)
                direction = skill.GetDirection();

            short effectTemplateId =
                direction == 0 ? skillConfig.DirectEffectID :
                direction == 1 ? skillConfig.ReverseEffectID :
                (short)-1;

            if (effectTemplateId < 0)
                return false;

            SpecialEffectItem effectConfig =
                SpecialEffect.Instance[effectTemplateId];

            if (effectConfig == null ||
                effectConfig.EffectActiveType != effectActiveType ||
                string.IsNullOrEmpty(effectConfig.ClassName))
            {
                return false;
            }

            // Custom effects: Taiwu only
            if (charId == BossPlugin.TaiwuID)
            {
                FileLogger.Info($"Taiwu Special Effect Trying to add with ID: {effectTemplateId}, from skill: {skillTemplateId}");
                foreach (CustomEffect customEffect in BossPlugin.CustomEffectDict)
                {
                    if (effectConfig.ClassName != customEffect.ClassName)
                        continue;

                    foreach (var kv in customEffect.Effects)
                    {
                        if (SpecialEffect.Instance[kv.Key].EffectActiveType
                            != effectActiveType)
                            continue;

                        FileLogger.Info(
                            $"Adding Custom Effect: {customEffect.ClassName}, " +
                            $"Effect ID: {kv.Key}");

                        Helpers.ApplySpecialEffect(
                            __instance,
                            context,
                            skillKey,
                            kv.Value,
                            effectActiveType);
                    }

                    return false;
                }
            }

            // Normal game effects: all characters
            string fullTypeName =
                "GameData.Domains.SpecialEffect." + effectConfig.ClassName;

            Type specialEffectType =
                ResolveSpecialEffectType(fullTypeName);

            if (specialEffectType == null)
            {
                FileLogger.Error(
                    $"Cannot resolve Special Effect: {fullTypeName}");

                throw new Exception(
                    $"Cannot find type '{fullTypeName}'.");
            }

            SpecialEffectBase effect;

            if (effectActiveType == 3)
            {
                effect = (SpecialEffectBase)Activator.CreateInstance(
                    specialEffectType,
                    new object[] { skillKey, direction });
            }
            else
            {
                effect = (SpecialEffectBase)Activator.CreateInstance(
                    specialEffectType,
                    new object[] { skillKey });
            }

            __instance.Add(context, effect);

            if (effectActiveType == 3 ||
                effectActiveType == 2 ||
                effectActiveType == 1)
            {
                skill.SetSpecialEffectId(effect.Id, context);
            }

            return false;
        }
    }
}
