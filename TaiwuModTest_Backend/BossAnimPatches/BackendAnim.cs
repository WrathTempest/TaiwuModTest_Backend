using GameData.Domains.Combat;
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace TaiwuModTest_Backend.BossAnimPatches
{
    public static class Util
    {
        public static void Set(object o, string name, object v)
        {
            const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type t = o.GetType();
            FieldInfo f = t.GetField(name, F);
            if (f != null) { f.SetValue(o, v); return; }
            PropertyInfo p = t.GetProperty(name, F);
            if (p != null) p.SetValue(o, v, null);
        }

        public static object Get(object o, string name)
        {
            const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type t = o.GetType();
            FieldInfo f = t.GetField(name, F);
            if (f != null) return f.GetValue(o);
            PropertyInfo p = t.GetProperty(name, F);
            return p != null ? p.GetValue(o, null) : null;
        }

        public static List<string> ExtractPrefixes(object item)
        {
            List<string> result = new List<string>();
            object raw = Get(item, "AniPrefix");
            if (raw is string single)
            {
                if (!string.IsNullOrEmpty(single)) result.Add(single);
            }
            else if (raw is IEnumerable list)
            {
                foreach (object entry in list)
                {
                    string s = entry as string;
                    if (!string.IsNullOrEmpty(s)) result.Add(s);
                }
            }
            return result;
        }

        public static List<short> ExtractSkillIds(object item)
        {
            List<short> result = new List<short>();
            const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type t = item.GetType();

            foreach (FieldInfo f in t.GetFields(F))
                AppendShorts(f.GetValue(item), result);
            foreach (PropertyInfo p in t.GetProperties(F))
            {
                if (p.GetIndexParameters().Length == 0 && p.CanRead)
                    AppendShorts(p.GetValue(item, null), result);
            }
            return result;
        }

        static void AppendShorts(object val, List<short> dst)
        {
            if (val is short[] arr)
            {
                for (int i = 0; i < arr.Length; i++)
                    if (arr[i] > 0 && !dst.Contains(arr[i])) dst.Add(arr[i]);
            }
            else if (val is IList<short> list)
            {
                for (int i = 0; i < list.Count; i++)
                    if (list[i] > 0 && !dst.Contains(list[i])) dst.Add(list[i]);
            }
        }
    }

    public static class BossCastBackend
    {
        const string FallbackPrepareAni = "S_boss6_C_007";

        // Suffixes the game inserts for music weapons ("musicWeaponFix").
        // "_flute" is confirmed from your error log. Add others once you find them.
        static readonly string[] WeaponFixes = { "_flute" };

        static bool _applied;

        class PrefixEntry
        {
            public string Prefix;
            public string SourceLabel;
        }

        // Make AnimDataCollection.Data[dst] point at the same AnimData as [src].
        // Written without naming the AnimData type so no extra using is needed.
        static void Alias(string dst, string src)
        {
            if (AnimDataCollection.Data.ContainsKey(dst)) return;
            if (!AnimDataCollection.Data.ContainsKey(src)) return;
            AnimDataCollection.Data[dst] = AnimDataCollection.Data[src];
        }

        // For one skill, register the weapon-suffixed keys the game will look up.
        static void AddWeaponFixAliases(object cfg)
        {
            string prep = Util.Get(cfg, "PlayerCastBossSkillPrepareAni") as string;
            string cast = Util.Get(cfg, "PlayerCastBossSkillAni") as string;

            for (int i = 0; i < WeaponFixes.Length; i++)
            {
                string fix = WeaponFixes[i];
                if (!string.IsNullOrEmpty(prep))
                {
                    Alias(prep + fix + "_1_1", prep + "_1_1");
                    Alias(prep + fix + "_1", prep + "_1");
                }
                if (!string.IsNullOrEmpty(cast))
                    Alias(cast + fix, cast);
            }
        }

        static void Ensure()
        {
            if (_applied) return;
            _applied = true;

            HashSet<short> handled = new HashSet<short>();
            List<PrefixEntry> allPrefixes = new List<PrefixEntry>();

            // 1. Bosses (phase-exact mapping first)
            for (sbyte bossId = 0; bossId < Config.Boss.Instance.Count; bossId++)
            {
                var boss = Config.Boss.Instance[bossId];
                if (boss == null || boss.AniPrefix == null) continue;

                for (int p = 0; p < boss.AniPrefix.Count; p++)
                {
                    string prefix = boss.AniPrefix[p];
                    if (!string.IsNullOrEmpty(prefix))
                        allPrefixes.Add(new PrefixEntry { Prefix = prefix, SourceLabel = "boss:" + boss.AssetFileName });
                }

                if (boss.PhaseAttackSkills == null) continue;
                for (int p = 0; p < boss.PhaseAttackSkills.Count; p++)
                {
                    short[] phaseSkills = boss.PhaseAttackSkills[p];
                    if (phaseSkills == null || p >= boss.AniPrefix.Count) continue;
                    string prefix = boss.AniPrefix[p];

                    for (int i = 0; i < phaseSkills.Length; i++)
                    {
                        if (ConfigureSkill(phaseSkills[i], prefix))
                            handled.Add(phaseSkills[i]);
                    }
                }
            }

            // 2. Animals (explicit skill lists + prefix registration)
            for (short animalId = 0; animalId < Config.Animal.Instance.Count; animalId++)
            {
                var animal = Config.Animal.Instance[animalId];
                if (animal == null) continue;

                List<string> prefixes = Util.ExtractPrefixes(animal);
                for (int i = 0; i < prefixes.Count; i++)
                    allPrefixes.Add(new PrefixEntry { Prefix = prefixes[i], SourceLabel = "animal:" + animal.AssetFileName });

                if (prefixes.Count == 0) continue;
                List<short> animalSkills = Util.ExtractSkillIds(animal);
                for (int i = 0; i < animalSkills.Count; i++)
                {
                    short skillId = animalSkills[i];
                    if (handled.Contains(skillId)) continue;
                    for (int p = 0; p < prefixes.Count; p++)
                    {
                        if (ConfigureSkill(skillId, prefixes[p]))
                        {
                            handled.Add(skillId);
                            break;
                        }
                    }
                }
            }

            // 3. Fallback prefix scan across all CombatSkills (longest prefix first)
            allPrefixes.Sort(delegate (PrefixEntry a, PrefixEntry b)
            {
                return b.Prefix.Length.CompareTo(a.Prefix.Length);
            });

            for (short skillId = 0; skillId < Config.CombatSkill.Instance.Count; skillId++)
            {
                if (handled.Contains(skillId)) continue;
                var cfg = Config.CombatSkill.Instance[skillId];
                if (cfg == null) continue;

                string existingCast = Util.Get(cfg, "PlayerCastBossSkillAni") as string;
                if (!string.IsNullOrEmpty(existingCast)) continue;

                string rawCast = Util.Get(cfg, "CastAnimation") as string;
                if (string.IsNullOrEmpty(rawCast)) continue;

                string particle = Util.Get(cfg, "CastParticle") as string ?? string.Empty;
                string sound = Util.Get(cfg, "CastSoundEffect") as string ?? string.Empty;

                for (int i = 0; i < allPrefixes.Count; i++)
                {
                    string prefix = allPrefixes[i].Prefix;
                    if (particle.IndexOf(prefix, StringComparison.Ordinal) < 0 &&
                        sound.IndexOf(prefix, StringComparison.Ordinal) < 0)
                        continue;

                    if (ConfigureSkill(skillId, prefix))
                    {
                        handled.Add(skillId);
                        break;
                    }
                }
            }

            // 4. Final pass: weapon-suffix aliases for EVERY skill that now has
            //    a player-cast animation (ours and the devs' own, e.g. 834/838).
            for (short skillId = 0; skillId < Config.CombatSkill.Instance.Count; skillId++)
            {
                var cfg = Config.CombatSkill.Instance[skillId];
                if (cfg == null) continue;
                AddWeaponFixAliases(cfg);
            }
        }

        static bool ConfigureSkill(short skillId, string prefix)
        {
            var cfg = Config.CombatSkill.Instance[skillId];
            if (cfg == null) return false;

            // Leave dev-retargeted skills untouched (e.g. 834, 835, 837, 838)
            string existingCast = Util.Get(cfg, "PlayerCastBossSkillAni") as string;
            if (!string.IsNullOrEmpty(existingCast)) return true;

            string rawCast = Util.Get(cfg, "CastAnimation") as string;
            if (string.IsNullOrEmpty(rawCast)) return false;

            string fullCast = prefix + rawCast;
            if (!AnimDataCollection.Data.ContainsKey(fullCast))
                return false;

            Util.Set(cfg, "PlayerCastBossSkillAni", fullCast);

            string rawPrep = Util.Get(cfg, "PrepareAnimation") as string;
            string existingPrep = Util.Get(cfg, "PlayerCastBossSkillPrepareAni") as string;
            if (string.IsNullOrEmpty(existingPrep))
            {
                string ownPrep = !string.IsNullOrEmpty(rawPrep) ? (prefix + rawPrep) : null;
                if (!string.IsNullOrEmpty(ownPrep) && AnimDataCollection.Data.ContainsKey(ownPrep + "_1_1"))
                    Util.Set(cfg, "PlayerCastBossSkillPrepareAni", ownPrep);
                else if (AnimDataCollection.Data.ContainsKey(FallbackPrepareAni + "_1_1"))
                    Util.Set(cfg, "PlayerCastBossSkillPrepareAni", FallbackPrepareAni);
            }

            short[] existingDist = Util.Get(cfg, "PlayerCastBossSkillDistance") as short[];
            if (existingDist == null || existingDist.Length == 0)
            {
                object rawDist = Util.Get(cfg, "DistanceWhenFourStepAnimation");
                short[] distArr = rawDist as short[];
                if (distArr != null && distArr.Length > 0)
                {
                    short[] copy = new short[distArr.Length];
                    Array.Copy(distArr, copy, distArr.Length);
                    Util.Set(cfg, "PlayerCastBossSkillDistance", copy);
                }
                else if (rawDist is IConvertible)
                {
                    short d = Convert.ToInt16(rawDist);
                    if (d > 0)
                        Util.Set(cfg, "PlayerCastBossSkillDistance", new short[] { d, d, d, d, d });
                }
            }

            return true;
        }

        // Runs earlier than CastSkill.OnEnter, so the config is patched before the
        // prepare-loop animation name is built on the first cast.
        [HarmonyPatch(typeof(CombatDomain), nameof(CombatDomain.OnUpdate))]
        [HarmonyPrefix]
        static void CombatDomain_OnUpdate_Prefix()
        {
            Ensure();
        }

        // Backup in case OnUpdate is patched elsewhere or runs differently.
        [HarmonyPatch(typeof(CombatCharacterStateCastSkill), nameof(CombatCharacterStateCastSkill.OnEnter))]
        [HarmonyPrefix]
        static void OnEnter_Prefix()
        {
            Ensure();
        }
    }
}