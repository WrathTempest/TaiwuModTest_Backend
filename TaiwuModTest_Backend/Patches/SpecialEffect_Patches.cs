using Config;
using GameData.Common;
using GameData.Domains;
using GameData.Domains.Combat;
using GameData.Domains.CombatSkill;
using GameData.Domains.SpecialEffect;
using GameData.Domains.SpecialEffect.CombatSkill;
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
                        sbyte extraType = SpecialEffect.Instance[kv.Key].EffectActiveType;

                        // Type 0 = boss-only template, always allowed to ride along with the skill's own effect.
                        // Otherwise only add effects whose template type matches the requested type.
                        if (extraType != 0 && extraType != effectActiveType)
                            continue;

                        FileLogger.Info($"Adding Custom Effect: {customEffect.ClassName}, Effect ID: {kv.Key}, Type: {kv.Value.Name}");

                        Helpers.ApplySpecialEffect(__instance, context, skillKey, kv.Value, effectActiveType, direction);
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

        // Allow extra custom effects on a skill to survive loading
        private static Func<SpecialEffectDomain, SpecialEffectBase, bool> _isErrorEffect;

        private static bool IsCustomEffectType(Type t)
        {
            foreach (CustomEffect ce in BossPlugin.CustomEffectDict)
                if (ce.Effects.ContainsValue(t)) return true;
            return false;
        }

        [HarmonyPatch(typeof(SpecialEffectDomain), "IsErrorEffectOnLoad")]
        [HarmonyPostfix]
        public static void KeepExtraCustomEffectsOnLoad(
            SpecialEffectDomain __instance, SpecialEffectBase effect, ref bool __result)
        {
            if (!__result) return;

            CombatSkillEffectBase skillEffect = effect as CombatSkillEffectBase;
            if (skillEffect == null || skillEffect.IsLegendaryBookEffect) return;
            if (!IsCustomEffectType(effect.GetType())) return;

            // The only reason it was flagged may be the "SpecialEffectId != effect.Id" check.
            // Re-run just the real validity check and keep the effect if it passes.
            if (_isErrorEffect == null)
            {
                _isErrorEffect = AccessTools.MethodDelegate<Func<SpecialEffectDomain, SpecialEffectBase, bool>>(
                    AccessTools.Method(typeof(SpecialEffectDomain), "IsErrorEffect"));
            }

            if (!_isErrorEffect(__instance, effect))
                __result = false;
        }

        // Remove ALL effects of a skill, not only the one stored in skill.SpecialEffectId
        [HarmonyPatch(typeof(SpecialEffectDomain), "Remove",
            new Type[] { typeof(DataContext), typeof(int), typeof(short), typeof(sbyte) })]
        [HarmonyPostfix]
        public static void RemoveExtraCustomEffects(
            SpecialEffectDomain __instance, DataContext context,
            int charId, short skillTemplateId, sbyte effectActiveType)
        {
            if (effectActiveType != 2 && effectActiveType != 3) return;

            var effectDict = Helpers.GetPrivateField<Dictionary<long, SpecialEffectWrapper>>(__instance, "_effectDict");
            List<long> toRemove = null;

            foreach (var kv in effectDict)
            {
                CombatSkillEffectBase e = kv.Value.Effect as CombatSkillEffectBase;
                if (e == null || e.IsLegendaryBookEffect) continue;
                if (e.SkillKey.CharId != charId || e.SkillKey.SkillTemplateId != skillTemplateId) continue;
                if (!IsCustomEffectType(e.GetType())) continue;
                if (SpecialEffect.Instance[e.EffectId].EffectActiveType != effectActiveType) continue;

                (toRemove ??= new List<long>()).Add(kv.Key);
            }

            if (toRemove == null) return;
            foreach (long id in toRemove)
                __instance.Remove(context, id);   // public Remove(DataContext, long)
        }
    }


}
