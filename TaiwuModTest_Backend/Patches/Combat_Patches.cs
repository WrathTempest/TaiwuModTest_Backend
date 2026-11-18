using Config;
using Config.ConfigCells.Character;
using GameData;
using GameData.Combat.Math;
using GameData.Common;
using GameData.DomainEvents;
using GameData.Domains;
using GameData.Domains.Character;
using GameData.Domains.Combat;
using GameData.Domains.Combat.Ai;
using GameData.Domains.CombatSkill;
using GameData.Domains.Item;
using GameData.Domains.SpecialEffect.CombatSkill.XiangShu.Neigong.Boss;
using GameData.Utilities;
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
    public class Combat_Patches
    {
        private static List<int> activeSecondPhase = new List<int>();
        private static bool isFirstFall = true;

        [HarmonyPostfix]
        [HarmonyPatch(typeof(CombatDomain), nameof(CombatDomain.WeaponHasNeedTrick))]
        [HarmonyPriority(0)]
        public static void AllowDivineTricks(CombatCharacter character, ref bool __result)
        {
            if (character.GetId() != BossPlugin.TaiwuID) return;
            if (BossPlugin.FreeSkills) return;
            __result = true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(CombatDomain), nameof(CombatDomain.RemoveCostTrickByJiTrick))]
        public static bool RemoveCostTrickByJiTrick_Prefix(
        DataContext context,
        CombatCharacter character,
        short skillId,
        List<NeedTrick> costTricks,
        bool trulyCost)
        {
            if (character.GetId() != BossPlugin.TaiwuID)
                return true;

            if (BossPlugin.FreeSkills)
                return true;

            // No longer dependent on Special Effect 311.
            const int maxInsteadCount = 999;

            Dictionary<sbyte, byte> costTrickDict =
                ObjectPool<Dictionary<sbyte, byte>>.Instance.Get();

            Dictionary<sbyte, byte> lackTrickDict =
                ObjectPool<Dictionary<sbyte, byte>>.Instance.Get();

            Dictionary<sbyte, byte> extraDict =
                ObjectPool<Dictionary<sbyte, byte>>.Instance.Get();

            try
            {
                character.CalcCostTrickStatus(
                    costTricks,
                    costTrickDict,
                    lackTrickDict);

                costTricks.Clear();

                // Do not substitute if Trick 12 or 21 is itself required.
                bool canInstead = costTrickDict.Keys.All(
                    x => x != 12 && x != 21);

                if (canInstead)
                {
                    character.CalcInsteadTricks(
                        extraDict,
                        x => x == 12 || x == 21,
                        costTrickDict,
                        lackTrickDict,
                        maxInsteadCount,
                        false);
                }

                if (trulyCost)
                {
                    Events.RaiseJiTrickInsteadCostTricks(
                        context,
                        character,
                        extraDict.Values.Sum(x => (int)x));
                }

                costTricks.AddRange(
                    costTrickDict.Select(
                        tup => new NeedTrick(tup.Key, tup.Value)));

                costTricks.AddRange(
                    extraDict.Select(
                        tup => new NeedTrick(tup.Key, tup.Value)));
            }
            finally
            {
                ObjectPool<Dictionary<sbyte, byte>>.Instance.Return(costTrickDict);
                ObjectPool<Dictionary<sbyte, byte>>.Instance.Return(lackTrickDict);
                ObjectPool<Dictionary<sbyte, byte>>.Instance.Return(extraDict);
            }

            // Original method has been handled by this prefix.
            return false;
        }

        [HarmonyPatch(typeof(CFormulaHelper), "CalcConsummateChangeDamagePercent", new Type[] { typeof(CombatCharacter), typeof(CombatCharacter) })]
        [HarmonyPostfix]
        public static void CustomPurityBonus(CombatCharacter attacker, CombatCharacter defender, ref CValuePercentBonus __result)
        {
            //FileLogger.Info($"In Purity Bonus Method.");
            if (!Helpers.HasCustomFeature()) return;
            if (attacker.GetId() == BossPlugin.TaiwuID)
            {
                if (__result < 33) __result = 33;

            }
            if (defender.GetId() == BossPlugin.TaiwuID)
            {
                if (__result > 0) __result = 0;
            }
        }

        [HarmonyPatch(typeof(BossNeigongBase), "OnDisable")]
        [HarmonyPostfix]
        public static void PlayerBossPhase(BossNeigongBase __instance)
        {
            if (__instance.CharObj == null) return;
            if (__instance.CharObj.GetId() != BossPlugin.TaiwuID) return;
            if (activeSecondPhase.Contains(__instance.Type))
            {
                activeSecondPhase.Remove(__instance.Type);
                isFirstFall = true;
            }
        }

        [HarmonyPatch(typeof(CombatDomain), "StartCombat")]
        [HarmonyPostfix]
        public static void InitSkillList_Patch(CombatDomain __instance, DataContext context)
        {
            CombatCharacter _selfChar = Helpers.GetPrivateField<CombatCharacter>(__instance, "_selfChar");
            if (_selfChar.GetId() != BossPlugin.TaiwuID) return;
            if (!BossPlugin.SecondPhase) return;
            CombatDomain.RaiseCombatCharAboutToFall(context, _selfChar, ECombatCharAboutToFallType.AddPhase);
        }

        [HarmonyPatch(typeof(BossNeigongBase), "OnCharAboutToFall")]
        [HarmonyPrefix]
        public static bool PlayerBossPhase(BossNeigongBase __instance, DataContext context, CombatCharacter combatChar)
        {
            GameData.Domains.Character.Character taiwu = DomainManager.Taiwu.GetTaiwu();
            FileLogger.Info($"Trying to second phase trigger skill: {__instance.SkillTemplateId}");
            bool result;
            if (taiwu.GetId() == combatChar.GetId() && __instance.CharacterId == taiwu.GetId())
            {
                if (!activeSecondPhase.Contains(__instance.Type) && isFirstFall)
                {
                    DomainManager.Combat.Reset(context, combatChar);
                    combatChar.ChangeBossPhaseEffectId = __instance.EffectId;
                    DomainManager.Combat.ShowSpecialEffectTips(combatChar.GetId(), __instance.EffectId, 0);
                    combatChar.SetXiangshuEffectId((short)__instance.EffectId, context);
                    combatChar.ClearAllDoingOrReserveCommand(context);
                    combatChar.ClearMindRhythmAndUpheaval(context);
                    combatChar.SetHazardValue(0, context);
                    combatChar.GetCharacter().SetHealth(combatChar.GetCharacter().GetLeftMaxHealth(), context);
                    combatChar.GetCharacter().SetDisorderOfQi(combatChar.GetOldDisorderOfQi(), context);
                    combatChar.SetMixPoisonAffectedCount(combatChar.GetMixPoisonAffectedCount().Clear(), context);
                    combatChar.SetBossPhase((sbyte)(combatChar.GetBossPhase() + 1), context);
                    Events.RaiseChangeBossPhase(context);

                    Helpers.Call(__instance, "ActivePhase2Effect", context);
                    FileLogger.Info($"Boss Phase Triggered! Skill ID: {__instance.SkillTemplateId}");
                    activeSecondPhase.Add(__instance.Type);
                    isFirstFall = false;
                    result = false;
                }
                else if (!activeSecondPhase.Contains(__instance.Type))
                {
                    DomainManager.Combat.ShowSpecialEffectTips(combatChar.GetId(), __instance.EffectId, 0);
                    Helpers.Call(__instance, "ActivePhase2Effect", context);
                    FileLogger.Info($"Additional Second Phase Effect Triggered! Skill ID: {__instance.SkillTemplateId}");
                    activeSecondPhase.Add(__instance.Type);
                    result = false;
                }
                else
                {
                    result = false;
                }
            }
            else
            {
                result = true;
            }
            return result;
        }

        private static bool isTaiwuInit = false;

        [HarmonyPatch(typeof(CombatCharacter), "InitSkillList")]
        [HarmonyPrefix]
        public static void InitSkillList_Patch(CombatCharacter __instance, ref BossItem bossConfig)
        {
            if (__instance.GetId() != BossPlugin.TaiwuID) return;
            if (!BossPlugin.IsBossEnabled()) return;
            if (!IsBoss(__instance, __instance.GetId())) return;
            bossConfig = null;
        }

        [HarmonyPatch(typeof(CombatCharacter), "Init")]
        [HarmonyPrefix]
        public static void InitCombatCharacter(CombatCharacter __instance, CombatDomain combatDomain, int characterId, DataContext context)
        {
            BossPlugin.UpdatePlayerChar();
            BossPlugin.MergeModData();
            activeSecondPhase.Clear();
            isFirstFall = true;
            GameData.Domains.Character.Character _character = DomainManager.Character.GetElement_Objects(characterId);
            if (_character.GetTemplateId() != BossPlugin.Taiwu_Template) return;
            if (characterId != BossPlugin.TaiwuID &&_character.GetFullName().SurnameId == DomainManager.Taiwu.GetTaiwu().GetFullName().SurnameId)
            {
                List<short> equippedSkills = Helpers.GetEquippedCombatSkills(_character);
                
                Helpers.RemoveEquippedSkills(_character, context, equippedSkills);
                Helpers.RemoveAllEquippedWeapons(_character, context);
                Helpers.EquipDefaultWeapon(_character, context);
                return;
            }
            if (characterId != BossPlugin.TaiwuID) return;
            if (BossPlugin.IsBossEnabled())
            {

                AppendTemplateId2BossID(_character.GetTemplateId());
                BossItem bossConfig = Boss.Instance[BossPlugin.BossID];
                CharacterItem charConfig = Config.Character.Instance[bossConfig.CharacterIdList[bossConfig.CharacterIdList.Length - 1]];
                if (IsBoss(__instance, characterId))
                {
                    InitializeBoss(characterId, context);
                }
            }
            else
            {
                RefreshCharId2BossId();
                if (BossPlugin.CustomWeapon)
                {
                    Helpers.RefreshModWeapons(_character, context);
                }

            }
            if (IsBoss(__instance, characterId) && BossPlugin.IsBossEnabled())
            {
                ReplaceBossSkills(__instance, characterId, context);
            }
            isTaiwuInit = true;
        }

        //also handles boss skills!
        [HarmonyPatch(typeof(CombatCharacter), "EnableEnterCombatSkillEffect")]
        [HarmonyPrefix]
        public static void SetupTaiwu(CombatCharacter __instance, DataContext context, ref IEnumerable<short> skillListInCombat)
        {
            GameData.Domains.Character.Character taiwu = DomainManager.Taiwu.GetTaiwu();
            //mirror match
            /*
            if (__instance.GetId() != BossPlugin.TaiwuID && __instance.GetCharacter().GetTemplateId() == BossPlugin.Taiwu_Template && __instance.GetCharacter().GetFullName().SurnameId == DomainManager.Taiwu.GetTaiwu().GetFullName().SurnameId)
            {
                Helpers.RemoveEquippedSkills(__instance.GetCharacter(), context, __instance.GetCharacter().GetEquippedCombatSkills().ToList());
                List<short> clearSkills = new List<short>();
                __instance.SetAttackSkillList(clearSkills, context);
                __instance.SetNeigongList(clearSkills, context);
                __instance.SetAgileSkillList(clearSkills, context);
                __instance.SetDefenceSkillList(clearSkills, context);
                __instance.SetAssistSkillList(clearSkills, context);
                skillListInCombat = clearSkills;
               
                return;
            }*/
            if (taiwu == null || __instance.GetId() != taiwu.GetId()) return;
            //if (!Helpers.HasCustomFeature()) return;
            if (!isTaiwuInit) return;
            isTaiwuInit = false;

            var featureIds = taiwu.GetFeatureIds();
            if (BossPlugin.RemoveNegFeatures)
            {
                // Remove invalid features (Level < 0)
                foreach (var featureId in featureIds.ToList())
                {
                    var feature = CharacterFeature.Instance[featureId];
                    if (feature.Level < 0)
                    {
                        DomainManager.Character.GmCmd_RemoveFeature(context, taiwu.GetId(), featureId);
                    }
                }
            }

            // =========================
            // Teach mod skills
            // =========================

            Helpers.LearnSkillList(__instance, __instance.GetId(), context, BossPlugin.NewSkillList);
            List<short> attackSkills = new List<short>();
            foreach (short skill in BossPlugin.NewSkillList)
            {
                FileLogger.Info($"Adding Mod Skill with ID: {skill}");
                CombatSkillItem SkillConfig = Config.CombatSkill.Instance[skill];
                if (SkillConfig.EquipType == 1)
                {
                    attackSkills.Add(skill);
                }

            }
            if (BossPlugin.LearnBossSkills)
            {
                SetBossSkills(__instance, context);
            }

            LearnSectSkills(__instance, context);
            LearnSkillOfType(__instance, context, BossPlugin.SkillLearnType);

            

            //redistribute so that the elements are in harmony
            if (BossPlugin.SetHarmony)
            {
                taiwu.SetBaseNeiliProportionOfFiveElements(new NeiliProportionOfFiveElements(20, 20, 20, 20, 20), context);
            }

            if (BossPlugin.MaxExp)
            {
                taiwu.ChangeExp(context, 999999999);
            }
            if (BossPlugin.CustomName != "" && DomainManager.Character.GetNameRelatedData(BossPlugin.TaiwuID).GetDisplayName(false).givenName != BossPlugin.CustomName)
            {
                int customSurnameId = DomainManager.World.RegisterCustomText(context, "");
                int customGivenNameId = DomainManager.World.RegisterCustomText(context, BossPlugin.CustomName);
                FullName fullName = new FullName(customSurnameId, customGivenNameId, -1, -1, -1, 0);
                taiwu.SetFullName(fullName, context);
            }
            if (BossPlugin.LearnLifeSkills)
            {
                foreach (Config.LifeSkillItem item in LifeSkill.Instance)
                {
                    short lifeskill = item.TemplateId;
                    if (taiwu.FindLearnedLifeSkillIndex(lifeskill) < 0)
                    {
                        DomainManager.Character.LearnLifeSkill(context, taiwu.GetId(), lifeskill, 31);
                    }
                }
            }
            
            if (BossPlugin.SetImmortal)
            {
                taiwu.SetActualAge(21, context);
                taiwu.SetCurrAge(21, context);
            }
            
            if (BossPlugin.BuildingCore && BossPlugin.BuildingCoreAmount > 0)
            {
                Helpers.AddBuildingCoreItems(taiwu, context, BossPlugin.BuildingCoreAmount);
            }

            if (BossPlugin.DoubleNeili)
            {
                taiwu.SetExtraNeiliAllocation(taiwu.GetBaseNeiliAllocation(), context);
            }
            
            if (Helpers.HasCustomFeature(taiwu))
            {
                //repair all equipment
                Helpers.RepairAllEquipment(taiwu, context);
            }
            

        }

        public static bool IsBoss(short id)
        {
            if (CombatDomain.CharId2BossId.ContainsKey(id)) return true;
            return false;
        }

        public static bool IsBoss(CombatCharacter combatCharacter, int characterId)
        {
            short templateId = DomainManager.Character.GetElement_Objects(characterId).GetTemplateId();
            if (CombatDomain.CharId2BossId.ContainsKey(templateId)) return true;
            return false;
        }

        public static void InitializeBoss(int characterId, DataContext context)
        {

            GameData.Domains.Character.Character _character = DomainManager.Character.GetElement_Objects(characterId);
            short templateId = _character.GetTemplateId();
            BossItem bossConfig = Boss.Instance[BossPlugin.BossID];
            CharacterItem charConfig = Config.Character.Instance[bossConfig.CharacterIdList[bossConfig.CharacterIdList.Length - 1]];
            InitializeBossWeapons(_character, context, charConfig);
        }
        public static void ReplaceBossSkills(CombatCharacter combatCharacter, int characterId, DataContext context)
        {

            GameData.Domains.Character.Character _character = DomainManager.Character.GetElement_Objects(characterId);
            BossItem bossConfig = Boss.Instance[BossPlugin.BossID];
            CharacterItem charConfig = Config.Character.Instance[bossConfig.CharacterIdList[bossConfig.CharacterIdList.Length - 1]];
            List<short> attackSkills = bossConfig.PhaseAttackSkills[0].ToList();
            attackSkills.AddRange(bossConfig.PhaseAttackSkills[1].ToList());
            List<short> neigongSkills = new List<short>();
            List<short> agileSkills = new List<short>();
            List<short> defenseSkills = new List<short>();
            foreach (PresetCombatSkill skill in charConfig.PresetCombatSkills)
            {
                short skillId = skill.SkillTemplateId;
                CombatSkillItem skillConfig = Config.CombatSkill.Instance[skillId];
                switch (skillConfig.EquipType)
                {
                    case 0: neigongSkills.Add(skillId); break;
                    case 2: agileSkills.Add(skillId); break;
                    case 3: defenseSkills.Add(skillId); break;
                    default: break;
                }
            }
            FileLogger.Info($"[ReplaceBossSkills] attempting to set boss skills...");
            FileLogger.Info($"Setting Attack Skills...");
            Helpers.ReplaceAttackSkillList(combatCharacter, characterId, context, attackSkills);
            FileLogger.Info($"Successfully Set Attack Skills!");
            FileLogger.Info($"Setting Movement Skills...");
            Helpers.ReplaceAgileSkillList(combatCharacter, characterId, context, agileSkills);
            FileLogger.Info($"Successfully Set Movement Skills!");
            FileLogger.Info($"Setting Defense Skills...");
            Helpers.ReplaceDefenseSkillList(combatCharacter, characterId, context, defenseSkills);
            FileLogger.Info($"Successfully Set Defense Skills!");
            FileLogger.Info($"Setting Neigong Skills...");
            Helpers.AppendNeigongSkills(combatCharacter, characterId,context, neigongSkills);
            FileLogger.Info($"Successfully Set Neigong Skills!");
        }

        public static void InitializeBossWeapons(GameData.Domains.Character.Character character, DataContext context, CharacterItem charConfig)
        {
            var equipment = character.GetEquipment();
            var inventory = character.GetInventory();
            sbyte[] weaponSlots = EquipmentSlot.EquipmentType2Slots[0];
            List<short> weaponIds = new List<short>();
            foreach (PresetEquipmentItem presetEquipment in charConfig.PresetEquipment)
            {
                if (presetEquipment.Type == 0)
                {
                    weaponIds.Add(presetEquipment.TemplateId);
                }
            }
            int weaponCount = weaponIds.Count() > 3 ? 3 : weaponIds.Count();
            if (weaponIds.Count > 0)
            {
                int id = weaponIds[0];

                for (int i = 0; i < weaponSlots.Length; i++)
                {
                    if (equipment[(int)weaponSlots[i]].IsValid())
                    {
                        //remove currently equipped equipment
                        ItemKey weapon = equipment[(int)weaponSlots[i]];
                        character.ChangeEquipment(context, weaponSlots[i], -1, ItemKey.Invalid);
                        character.RemoveInventoryItem(context, weapon, 1, true);
                    }
                }
                for (int i = 0; i < weaponCount; i++)
                {
                    ItemKey weapon = DomainManager.Item.CreateWeapon(context, weaponIds[i], 1);
                    character.AddInventoryItem(context, weapon, 1);
                    character.ChangeEquipment(context, -1, weaponSlots[i], weapon);
                }

            }
        }

        public static void RefreshCharId2BossId()
        {
            //reset
            CombatDomain.CharId2BossId.Clear();
            sbyte bossId = 0;
            while ((int)bossId < Boss.Instance.Count)
            {
                short[] charIdList = Boss.Instance[bossId].CharacterIdList;
                foreach (short charId in charIdList)
                {
                    CombatDomain.CharId2BossId[charId] = bossId;
                }
                bossId += 1;
            }
        }

        public static void AppendTemplateId2BossID(short templateId)
        {
            //reset
            CombatDomain.CharId2BossId.Clear();
            sbyte bossId = 0;
            while ((int)bossId < Boss.Instance.Count)
            {
                short[] charIdList = Boss.Instance[bossId].CharacterIdList;
                foreach (short charId in charIdList)
                {
                    CombatDomain.CharId2BossId[charId] = bossId;
                }
                bossId += 1;
            }
            CombatDomain.CharId2BossId[templateId] = (sbyte)BossPlugin.BossID;
        }

        public static void AppendCharId2BossId()
        {
            sbyte bossId = 0;
            while ((int)bossId < Boss.Instance.Count)
            {
                short[] charIdList = Boss.Instance[bossId].CharacterIdList;
                foreach (short charId in charIdList)
                {
                    CombatDomain.CharId2BossId[charId] = bossId;
                }
                bossId += 1;
            }
        }

        public static void LearnSkillOfType(CombatCharacter character, DataContext context, int type)
        {
            if (type == -1) return;
            GameData.Domains.Character.Character taiwu = DomainManager.Taiwu.GetTaiwu();
            if (taiwu == null) return;
            if (character.GetId() != BossPlugin.TaiwuID) return;
            List<short> typeSkills = new List<short>();
            foreach (CombatSkillItem skill in Config.CombatSkill.Instance)
            {
                if (skill.EquipType == type)
                {
                    typeSkills.Add(skill.TemplateId);
                }
            }
            Helpers.LearnSkillList(character, character.GetId(), context, typeSkills);
        }

        public static void LearnSectSkills(CombatCharacter character, DataContext context)
        {
            if (BossPlugin.SectRef == 0) return;
            GameData.Domains.Character.Character taiwu = DomainManager.Taiwu.GetTaiwu();
            if (taiwu == null) return;
            if (character.GetId() != BossPlugin.TaiwuID) return;
            List<short> sectSkills = new List<short>();
            foreach (CombatSkillItem skill in Config.CombatSkill.Instance)
            {
                if (skill.SectId == BossPlugin.SectRef)
                {
                    sectSkills.Add(skill.TemplateId);
                }
            }
            Helpers.LearnSkillList(character, character.GetId(), context, sectSkills);
        }

        public static void SetBossSkills(CombatCharacter character, DataContext context)
        {
            GameData.Domains.Character.Character taiwu = DomainManager.Taiwu.GetTaiwu();
            if (taiwu == null) return;
            if (character.GetId() != BossPlugin.TaiwuID) return;
            List<short> bossSkills = new List<short>();
            for (int i = 0; i < Boss.Instance.Count; i++)
            {
                BossItem bossConfig = Boss.Instance[i];
                foreach (short[] phaseSkills in bossConfig.PhaseAttackSkills)
                {
                    for (int j = 0; j < phaseSkills.Length; j++)
                    {
                        bossSkills.Add(phaseSkills[j]);
                    }
                }
            }
            Helpers.LearnSkillList(character, character.GetId(), context, bossSkills);
        }

    }
}
