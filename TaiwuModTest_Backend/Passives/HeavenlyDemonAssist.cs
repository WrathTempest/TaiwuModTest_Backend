using GameData.Combat.Math;
using GameData.Common;
using GameData.DomainEvents;
using GameData.Domains;
using GameData.Domains.Character;
using GameData.Domains.Combat;
using GameData.Domains.CombatSkill;
using GameData.Domains.Item;
using GameData.Domains.SpecialEffect;
using GameData.Domains.SpecialEffect.CombatSkill.Common.Assist;
using GameData.GameDataBridge;
using GameData.Utilities;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using TaiwuModTest_Backend.Logging;
using TaiwuModTest_Backend.Utils;
using static UnityEngine.UI.CanvasScaler;


namespace TaiwuModTest_Backend.Passives
{
    public class HeavenlyDemonAssist : AssistSkillBase
    {
        // Token: 0x06000023 RID: 35 RVA: 0x00003252 File Offset: 0x00001452
        public HeavenlyDemonAssist()
        {
        }

        // Token: 0x06000024 RID: 36 RVA: 0x0000325C File Offset: 0x0000145C
        public HeavenlyDemonAssist(CombatSkillKey skillKey) : base(skillKey, 69420)
        {
            this.SetConstAffectingOnCombatBegin = true;
        }

        // Token: 0x06000025 RID: 37 RVA: 0x00003273 File Offset: 0x00001473
        public HeavenlyDemonAssist(int charId)
        {
            this.SetConstAffectingOnCombatBegin = true;
        }
        private void OnCombatBegin(DataContext context)
        {
            this._addingCostCharId = -1;
            this._addingCostSkillId = -1;
        }

        // Token: 0x06000026 RID: 38 RVA: 0x00003284 File Offset: 0x00001484
        public override void OnEnable(DataContext context)
        {
            base.OnEnable(context);
            this._addPower = 0;
            this._neiliAllocationTypeRandomPool = ObjectPool<List<byte>>.Instance.Get();
            this._affected = false;
            this._defeatMarkUid = base.ParseCombatCharacterDataUid(50);
            GameDataBridge.AddPostDataModificationHandler(this._defeatMarkUid, base.DataHandlerKey, new DataModificationHandler(this.OnMarkChanged));
            Events.RegisterHandler_NormalAttackEnd(new Events.OnNormalAttackEnd(this.OnNormalAttackEnd));
            Events.RegisterHandler_AttackSkillAttackHit(new Events.OnAttackSkillAttackHit(this.OnAttackSkillAttackHit));
            Events.RegisterHandler_AttackSkillAttackEnd(new Events.OnAttackSkillAttackEnd(this.OnAttackSkillAttackEnd));
            base.CreateAffectedData(131, EDataModifyType.Custom, -1);
            base.CreateAffectedData(126, EDataModifyType.Custom, -1);
            base.CreateAffectedData(199, EDataModifyType.AddPercent, -1);
            FileLogger.Info($"Enabled HeavenlyDemonAssist! Current Power: {this._addPower}");
            //immune to certain stuff
            this.AffectDatas.Add(new AffectedDataKey(base.CharacterId, 148, -1, -1, -1, -1), EDataModifyType.Custom);
            this.AffectDatas.Add(new AffectedDataKey(base.CharacterId, 217, -1, -1, -1, -1), EDataModifyType.Custom);
            this.AffectDatas.Add(new AffectedDataKey(base.CharacterId, 215, -1, -1, -1, -1), EDataModifyType.Custom);
            this.AffectDatas.Add(new AffectedDataKey(base.CharacterId, 85, -1, -1, -1, -1), EDataModifyType.Custom);
            this.AffectDatas.Add(new AffectedDataKey(base.CharacterId, 77, -1, -1, -1, -1), EDataModifyType.Custom);
            this.AffectDatas.Add(new AffectedDataKey(base.CharacterId, 78, -1, -1, -1, -1), EDataModifyType.Custom);
            this.AffectDatas.Add(new AffectedDataKey(base.CharacterId, 219, -1, -1, -1, -1), EDataModifyType.Custom);
            this.AffectDatas.Add(new AffectedDataKey(base.CharacterId, 145, -1, -1, -1, -1), EDataModifyType.Add);
            this.AffectDatas.Add(new AffectedDataKey(base.CharacterId, 146, -1, -1, -1, -1), EDataModifyType.Add);
            Events.RegisterHandler_CombatBegin(new Events.OnCombatBegin(this.OnCombatBegin));
            Events.RegisterHandler_PrepareSkillBegin(new Events.OnPrepareSkillBegin(this.OnPrepareSkillBegin));
        }

        // Token: 0x06000027 RID: 39 RVA: 0x000033BD File Offset: 0x000015BD
        public override void OnDisable(DataContext context)
        {
            Events.UnRegisterHandler_NormalAttackEnd(new Events.OnNormalAttackEnd(this.OnNormalAttackEnd));
            Events.UnRegisterHandler_AttackSkillAttackHit(new Events.OnAttackSkillAttackHit(this.OnAttackSkillAttackHit));
            Events.UnRegisterHandler_AttackSkillAttackEnd(new Events.OnAttackSkillAttackEnd(this.OnAttackSkillAttackEnd));
            Events.UnRegisterHandler_CombatBegin(new Events.OnCombatBegin(this.OnCombatBegin));
            Events.UnRegisterHandler_PrepareSkillBegin(new Events.OnPrepareSkillBegin(this.OnPrepareSkillBegin));
            GameDataBridge.RemovePostDataModificationHandler(this._defeatMarkUid, base.DataHandlerKey);
            base.OnDisable(context);
        }
        private void OnPrepareSkillBegin(DataContext context, int charId, bool isAlly, short skillId)
        {
            bool flag = charId != base.CharacterId || !base.CanAffect || !IsAttack(skillId) || !DomainManager.Combat.InAttackRange(base.CombatChar) || base.CombatChar.GetAutoCastingSkill();
            if (!flag)
            {
                this._addingCostCharId = base.EnemyChar.GetId();
                this._addingCostSkillId = skillId;
                this.DoClearSkill(context);
                this.DoMakeAttack();
                //base.ShowSpecialEffectTips(1);
                //base.ShowSpecialEffectTips(2);
            }
        }

        private static bool IsAttack(short skillId)
        {
            return global::Config.CombatSkill.Instance[skillId].EquipType == 1;
        }

        private void DoClearSkill(DataContext context)
        {
            bool flag = (base.EnemyChar.GetAffectingDefendSkillId() < 0);
            if (!flag)
            {
                DomainManager.Combat.ClearAffectingDefenseSkill(context, base.EnemyChar);
                //base.ShowSpecialEffectTips(0);
            }
        }

        private void DoMakeAttack()
        {
            Weapon weapon = DomainManager.Combat.GetUsingWeapon(base.CombatChar);
            bool flag = weapon.GetTemplateId() != 884;
            if (!flag)
            {
                CombatContext context = CombatContext.Create(base.CombatChar, null, -1, -1, -1, null);
                int hitOdds = context.CalcProperty(3).HitOdds;
                int damageValue = CFormula.FormulaCalcDamageValue((long)context.BaseDamage, (long)hitOdds, 100L, (long)context.AttackOdds);
                damageValue *= (int)base.SkillInstance.GetPower();
                context.Defender.AddMindDamage(context, damageValue, context.SkillTemplateId);
                base.ShowSpecialEffectTips(3);
            }
        }

        private void OnAttackSkillAttackEnd(CombatContext context, sbyte hitType, bool hit, int index)
        {
            bool flag = index > 2 || hitType < 0;
            if (!flag)
            {
                bool flag2 = base.CombatChar == context.Attacker && !hit;
                if (flag2)
                {
                    //this.AddCombatState(context, true, hitType);
                }
                else
                {
                    bool flag3 = base.CombatChar == context.Defender && hit;
                    if (flag3)
                    {
                        //this.AddCombatState(context, false, hitType);
                    }
                }
            }
        }

        private void AddCombatState(DataContext context, bool addHit, sbyte hitType)
        {
            DomainManager.Combat.AddCombatState(context, base.CombatChar, 1, (short)((addHit ? 75 : 79) + hitType), (int)this.AddStatePowerUnit);
            //base.ShowSpecialEffectTips(addHit, 2, 3);
        }

        private void OnAttackSkillAttackHit(DataContext context, CombatCharacter attacker, CombatCharacter defender, short skillId, int index, bool critical)
        {
            bool flag = attacker.GetId() != base.CharacterId;
            if (!flag)
            {
                ChangeNeiliAllocation(context);
            }
        }
        private void OnNormalAttackEnd(DataContext context, CombatCharacter attacker, CombatCharacter defender, sbyte trickType, int pursueIndex, bool hit, bool isFightBack)
        {
            bool flag = attacker.GetId() != base.CharacterId || !hit;
            if (!flag)
            {
                ChangeNeiliAllocation(context);
            }
            if (pursueIndex != 0)
            {
                sbyte hitType = DomainManager.Combat.GetDamageCompareData().HitType[0];
                if (base.CombatChar == attacker && !hit)
                {
                    //this.AddCombatState(context, true, hitType);
                }
                else if (base.CombatChar == defender && hit)
                {
                    //this.AddCombatState(context, false, hitType);
                }
            }
        }

        private void OnMarkChanged(DataContext context, DataUid dataUid)
        {
            this._addPower = AddPowerUnit * (base.CombatChar.GetDefeatMarkCollection().GetTotalCount());
            DomainManager.SpecialEffect.InvalidateCache(context, base.CharacterId, 199);
            base.ShowSpecialEffectTips(1);
            //FileLogger.Info($"Mark Changed! Current Power: {this._addPower}");
        }

        protected override void OnCanUseChanged(DataContext context, DataUid dataUid)
        {
            base.SetConstAffecting(context, base.CanAffect);
            DomainManager.SpecialEffect.InvalidateCache(context, base.CharacterId, 199);
        }
        public override bool GetModifiedValue(AffectedDataKey dataKey, bool dataValue)
        {
            bool flag = dataKey.CharId != this.CharacterId || !base.CanAffect;
            bool flag2 = flag;
            bool result;
            if (flag2)
            {
                result = dataValue;
            }
            //force values you want to be true
            else if (dataKey.FieldId == 77 || dataKey.FieldId == 78 || dataKey.FieldId == 219)
            {
                result = true;
            }
            //force it to be false
            else if (dataKey.FieldId == 215 || dataKey.FieldId == 131 || dataKey.FieldId == 126 || dataKey.FieldId == 148 || dataKey.FieldId == 217 || dataKey.FieldId == 85)
            {
                result = false;
            }
            else
            {
                result = dataValue;
            }
            return result;
        }
        private void OnStateMachineUpdateEnd(DataContext context, CombatCharacter combatChar)
        {
            this._affected = false;
            Events.UnRegisterHandler_CombatStateMachineUpdateEnd(new Events.OnCombatStateMachineUpdateEnd(this.OnStateMachineUpdateEnd));
        }

        public override int GetModifyValue(AffectedDataKey dataKey, int currModifyValue)
        {
            // Only affect the target character while the effect is active
            if (dataKey.CharId != base.CharacterId || !base.CanAffect)
                return 0;

            switch (dataKey.FieldId)
            {
                // Apply +10000 to field IDs 156 and 157
                case 145:
                case 146:
                    return 10000;

                // Apply custom power bonus to field ID 211
                case 199:
                    return this._addPower;

                // No change for all other fields
                default:
                    return 0;
            }
        }

        private void AddPoisons(DataContext context)
        {
            //FileLogger.Info($"In Add Poison Patch!");
            int skillPower = (int)base.SkillInstance.GetPower();
            //FileLogger.Info($"Current Skill Power: {skillPower}");
            CombatCharacter enemyChar = DomainManager.Combat.GetCombatCharacter(!base.CombatChar.IsAlly, false);

            List<sbyte> typeList = ObjectPool<List<sbyte>>.Instance.Get();
            typeList.Clear();

            for (sbyte type = 0; type < 6; type++)
            {
                typeList.Add(type);
            }

            while (typeList.Count > (int)this.PoisonTypeCount)
            {
                typeList.RemoveAt(context.Random.Next(typeList.Count));
            }

            for (int i = 0; i < typeList.Count; i++)
            {
                sbyte type2 = typeList[i];

                int finalValue = BasePoisonValue * (skillPower / 100);
                //FileLogger.Info($"Poison value: {finalValue}, type: {type2}");
                DomainManager.Combat.AddPoison(
                    context,
                    base.CombatChar,
                    enemyChar,
                    type2,
                    3,
                    finalValue,
                    base.SkillTemplateId,
                    true,
                    true,
                    default(ItemKey),
                    false,
                    false,
                    false
                );
            }

            ObjectPool<List<sbyte>>.Instance.Return(typeList);

            DomainManager.Combat.AddToCheckFallenSet(enemyChar.GetId());
            //base.ShowSpecialEffectTips(0);
        }

        private unsafe void ChangeNeiliAllocation(DataContext context)
        {
            AddPoisons(context);
            if (this._affected)
                return;

            NeiliAllocation selfNeiliAllocation = base.CombatChar.GetNeiliAllocation();
            NeiliAllocation enemyNeiliAllocation = base.CurrEnemyChar.GetNeiliAllocation();

            this._neiliAllocationTypeRandomPool.Clear();

            short* selfPtr = selfNeiliAllocation.Items;
            short* enemyPtr = enemyNeiliAllocation.Items;
            for (byte type = 0; type < 4; type++)
            {
                short enemyValue = enemyPtr[type];
                short selfValue = selfPtr[type];

                if (enemyValue > 0 &&
                    selfValue < DomainManager.Combat.GetMaxNeiliAllocation(base.CombatChar, type))
                {
                    this._neiliAllocationTypeRandomPool.Add(type);
                }
            }

            if (this._neiliAllocationTypeRandomPool.Count <= 0)
                return;

            byte affectType = this._neiliAllocationTypeRandomPool[
                context.Random.Next(0, this._neiliAllocationTypeRandomPool.Count)
            ];
            
            int changeValue = context.Random.Next(2, Math.Max(base.CombatChar.GetCharacter().GetConsummateLevel()/2, 3));

            changeValue = Math.Min(changeValue, enemyPtr[affectType]);

            changeValue = Math.Min(
                changeValue,
                DomainManager.Combat.GetMaxNeiliAllocation(base.CombatChar, affectType) - selfPtr[affectType]
            );

            base.CurrEnemyChar.ChangeNeiliAllocation(context, affectType, -changeValue, true, true);
            base.CombatChar.ChangeNeiliAllocation(context, affectType, changeValue, true, true);
            base.CurrEnemyChar.SilenceNeiliAllocationAutoRecover(context, 240);
            
            //base.ShowSpecialEffectTips(0);
            this._affected = true;

            Events.RegisterHandler_CombatStateMachineUpdateEnd(
                new Events.OnCombatStateMachineUpdateEnd(this.OnStateMachineUpdateEnd)
            );
        }

        private const int AddCostPercent = 100;

        // Token: 0x040010E1 RID: 4321
        private int _addingCostCharId;

        // Token: 0x040010E2 RID: 4322
        private short _addingCostSkillId;

        private sbyte AddStatePowerUnit = 25;
        private sbyte PoisonTypeCount = 1;
        private const int BasePoisonValue = 50;
        // Token: 0x04004EE0 RID: 20192
        private List<byte> _neiliAllocationTypeRandomPool;

        // Token: 0x04004EE1 RID: 20193
        private bool _affected;

        // Token: 0x04000011 RID: 17
        private const sbyte ChangeDamage = 50;

        // Token: 0x04000012 RID: 18
        private const sbyte AddPowerUnit = 3;

        // Token: 0x04000013 RID: 19
        private DataUid _defeatMarkUid;

        // Token: 0x04000014 RID: 20
        private int _addPower;
    }
}
