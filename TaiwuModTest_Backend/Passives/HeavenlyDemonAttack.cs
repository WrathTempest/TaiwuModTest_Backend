using Config;
using GameData.Combat.Math;
using GameData.Common;
using GameData.DomainEvents;
using GameData.Domains;
using GameData.Domains.Combat;
using GameData.Domains.CombatSkill;
using GameData.Domains.SpecialEffect;
using GameData.Domains.SpecialEffect.CombatSkill;
using GameData.GameDataBridge;
using GameData.Utilities;
using System;
using System.Runtime.CompilerServices;

namespace TaiwuModTest_Backend.Passives
{
    public class HeavenlyDemonAttack : CombatSkillEffectBase
    {
        // Token: 0x0600002E RID: 46 RVA: 0x000035E7 File Offset: 0x000017E7
        public HeavenlyDemonAttack()
        {
        }

        // Token: 0x0600002F RID: 47 RVA: 0x00003603 File Offset: 0x00001803
        public HeavenlyDemonAttack(CombatSkillKey skillKey) : base(skillKey, 69422, -1)
        {
        }

        // Token: 0x06000030 RID: 48 RVA: 0x00003626 File Offset: 0x00001826
        public override void OnEnable(DataContext context)
        {

            this._registeredStateMachineUpdateEnd = false;
            Events.RegisterHandler_PrepareSkillBegin(new Events.OnPrepareSkillBegin(this.OnPrepareSkillBegin));
            Events.RegisterHandler_CombatCharChanged(new Events.OnCombatCharChanged(this.OnCombatCharChanged));
            Events.RegisterHandler_PrepareSkillEnd(new Events.OnPrepareSkillEnd(this.OnPrepareSkillEnd));
            Events.RegisterHandler_CastSkillEnd(new Events.OnCastSkillEnd(this.OnCastSkillEnd));
            Events.RegisterHandler_SkillEffectChange(new Events.OnSkillEffectChange(this.OnSkillEffectChange));
        }

        // Token: 0x06000031 RID: 49 RVA: 0x00003668 File Offset: 0x00001868
        public override void OnDisable(DataContext context)
        {
            bool isSrcSkillPerformed = this.IsSrcSkillPerformed;
            if (isSrcSkillPerformed)
            {
                GameDataBridge.RemovePostDataModificationHandler(this._enemyNeiliAllocationUid, base.DataHandlerKey);
            }
            Events.UnRegisterHandler_PrepareSkillEnd(new Events.OnPrepareSkillEnd(this.OnPrepareSkillEnd));
            Events.UnRegisterHandler_CastSkillEnd(new Events.OnCastSkillEnd(this.OnCastSkillEnd));
            Events.UnRegisterHandler_PrepareSkillBegin(new Events.OnPrepareSkillBegin(this.OnPrepareSkillBegin));
            Events.UnRegisterHandler_CombatCharChanged(new Events.OnCombatCharChanged(this.OnCombatCharChanged));
            Events.UnRegisterHandler_SkillEffectChange(new Events.OnSkillEffectChange(this.OnSkillEffectChange));
            bool registeredStateMachineUpdateEnd = this._registeredStateMachineUpdateEnd;
            bool flag = registeredStateMachineUpdateEnd;
            if (flag)
            {
                Events.UnRegisterHandler_CombatStateMachineUpdateEnd(new Events.OnCombatStateMachineUpdateEnd(this.OnStateMachineUpdateEnd));
            }
        }

        // Token: 0x06000032 RID: 50 RVA: 0x000036CC File Offset: 0x000018CC
        private void OnPrepareSkillEnd(DataContext context, int charId, bool isAlly, short skillId)
        {
            bool flag = charId != this.CharacterId || skillId != base.SkillTemplateId;
            bool flag2 = !flag;
            if (flag2)
            {
                CombatCharacter combatCharacter = DomainManager.Combat.GetCombatCharacter(!base.CombatChar.IsAlly, false);
                //DomainManager.Combat.ChangeAttackPrepareValue(context, combatCharacter, (int)(-(int)combatCharacter.GetMaxAttackPrepareValue()));
                //combatCharacter.SetNormalAttackCd(new IntPair((int)this.AffectFrameCount2, (int)this.AffectFrameCount2), context);
                DomainManager.Combat.ShowSpecialEffectTips(this.CharacterId, base.EffectId, 0);
            }
        }

        // Token: 0x06000033 RID: 51 RVA: 0x00003760 File Offset: 0x00001960
        private void OnCastSkillEnd(DataContext context, int charId, bool isAlly, short skillId, sbyte power, bool interrupted)
        {
            bool flag = charId != this.CharacterId || skillId != base.SkillTemplateId;
            bool flag2 = !flag;
            if (flag2)
            {
                bool flag3 = !this.IsSrcSkillPerformed;
                bool flag4 = flag3;
                if (flag4)
                {
                    if (!interrupted)
                    {
                        this.IsSrcSkillPerformed = true;
                        this._frameCounter = 0;
                        this._registeredStateMachineUpdateEnd = true;
                        base.AddMaxEffectCount(true);
                        base.AppendAffectedAllEnemyData(context, 231, EDataModifyType.Custom, -1);
                        this.UpdateEnemyUid(context, true);
                        base.ShowSpecialEffectTips(0);
                        Events.RegisterHandler_CombatStateMachineUpdateEnd(new Events.OnCombatStateMachineUpdateEnd(this.OnStateMachineUpdateEnd));
                    }
                    else
                    {
                        base.RemoveSelf(context);
                    }
                }
                else
                {
                    bool flag7 = !interrupted;
                    bool flag8 = flag7;
                    if (flag8)
                    {
                        base.RemoveSelf(context);
                    }
                }
            }
        }

        private void OnPrepareSkillBegin(DataContext context, int charId, bool isAlly, short skillId)
        {
            bool flag = isAlly == base.CombatChar.IsAlly || !this.IsSrcSkillPerformed || DomainManager.Combat.GetElement_CombatCharacterDict(charId).GetAutoCastingSkill();
            if (!flag)
            {
                base.ReduceEffectCount(1);
            }
        }

        private void OnCombatCharChanged(DataContext context, bool isAlly)
        {
            bool flag = !this.IsSrcSkillPerformed || isAlly == base.CombatChar.IsAlly;
            if (!flag)
            {
                this.UpdateEnemyUid(context, false);
            }
        }

        private void OnEnemyNeiliAllocationChanged(DataContext context, DataUid dataUid)
        {
            DomainManager.Combat.UpdateSkillCanUse(context, DomainManager.Combat.GetCombatCharacter(!base.CombatChar.IsAlly, false));
        }

        private void UpdateEnemyUid(DataContext context, bool init)
        {
            CombatCharacter currEnemy = DomainManager.Combat.GetCombatCharacter(!base.CombatChar.IsAlly, false);
            bool flag = !init;
            if (flag)
            {
                GameDataBridge.RemovePostDataModificationHandler(this._enemyNeiliAllocationUid, base.DataHandlerKey);
            }
            this._enemyNeiliAllocationUid = new DataUid(8, 10, (ulong)((long)currEnemy.GetId()), 3U);
            GameDataBridge.AddPostDataModificationHandler(this._enemyNeiliAllocationUid, base.DataHandlerKey, new Action<DataContext, DataUid>(this.OnEnemyNeiliAllocationChanged));
            DomainManager.Combat.UpdateSkillCanUse(context, currEnemy);
        }

        public override ValueTuple<sbyte, sbyte> GetModifiedValue(AffectedDataKey dataKey, ValueTuple<sbyte, sbyte> dataValue)
        {
            if (dataKey.FieldId == 231)
            {
                CombatSkillItem skillConfig = Config.CombatSkill.Instance[dataKey.CombatSkillId];
                dataValue.Item1 = (sbyte)(skillConfig.EquipType - 1);
                dataValue.Item2 += (sbyte)(this.CostNeiliAllocationPerGrade * (skillConfig.Grade + 1));
                return dataValue;
            }
            return dataValue;
            
        }

        // Token: 0x06000034 RID: 52 RVA: 0x00003838 File Offset: 0x00001A38
        private void OnSkillEffectChange(DataContext context, int charId, SkillEffectKey key, short oldCount, short newCount, bool removed)
        {
            bool flag = removed && this.IsSrcSkillPerformed && charId == this.CharacterId && key.SkillId == base.SkillTemplateId && key.IsDirect == this.IsDirect;
            bool flag2 = flag;
            if (flag2)
            {
                base.RemoveSelf(context);
            }
        }

        // Token: 0x06000035 RID: 53 RVA: 0x0000388C File Offset: 0x00001A8C
        private void OnStateMachineUpdateEnd(DataContext context, CombatCharacter combatChar)
        {
            bool flag = base.CombatChar != combatChar || base.CombatChar.StateMachine.GetCurrentState().IsUpdateOnPause;
            bool flag2 = !flag;
            if (flag2)
            {
                this._frameCounter++;
                CombatCharacter combatCharacter = DomainManager.Combat.GetCombatCharacter(!base.CombatChar.IsAlly, false);
                if (this._frameCounter >= AffectFrameCount)
                {
                    this._frameCounter = 0;            
                    for (int i = 0; i < (int)this.AcupointCount; i++)
                    {
                        DomainManager.Combat.AddAcupoint(context, combatCharacter, 2, this.SkillKey, -1, 1, true);
                    }
                    //base.AbsorbBreathValue(context, combatCharacter, 100);
                    //base.AbsorbStanceValue(context, combatCharacter, 100);
                    
                    if (combatCharacter.GetAffectingMoveSkillId() >= 0)
                    {
                        //DomainManager.Combat.ChangeMobilityValue(context, combatCharacter, (int)(-GlobalConfig.Instance.AgileSkillNonJumpDirectionCostMobilityPercent * 20 / 100), true, base.CombatChar);
                    }
                    DomainManager.Combat.AddToCheckFallenSet(combatCharacter.GetId());
                    base.ShowSpecialEffectTips(1);
                    base.ReduceEffectCount(1);
                }
                if (_frameCounter % 10 == 0)
                {
                    base.ChangeMobilityValue(context, combatCharacter, -combatCharacter.GetMobilityValue());

                }
            }
        }

        private DataUid _enemyNeiliAllocationUid;

        protected sbyte CostNeiliAllocationPerGrade = 4;

        // Token: 0x04000015 RID: 21
        private const short AffectFrameCount = 420;

        // Token: 0x04000016 RID: 22
        private const sbyte AcupointLevel = 2;

        // Token: 0x04000017 RID: 23
        private sbyte AcupointCount = 2;

        // Token: 0x04000018 RID: 24
        private int _frameCounter;

        // Token: 0x04000019 RID: 25
        private bool _registeredStateMachineUpdateEnd;

        // Token: 0x0400001A RID: 26
        protected short AffectFrameCount2 = 600;
    }
}
