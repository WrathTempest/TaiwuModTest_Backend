using GameData.Combat.Math;
using GameData.Common;
using GameData.DomainEvents;
using GameData.Domains;
using GameData.Domains.Character;
using GameData.Domains.Combat;
using GameData.Domains.CombatSkill;
using GameData.Domains.SpecialEffect;
using GameData.Domains.SpecialEffect.CombatSkill.XiangShu.Neigong.Boss;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static Unity.IO.LowLevel.Unsafe.AsyncReadManagerMetrics;

namespace TaiwuModTest_Backend.Passives
{
    internal class HeavenlyDemonNeigong : BossNeigongBase
    {
        // Token: 0x06000036 RID: 54 RVA: 0x00003A15 File Offset: 0x00001C15
        public HeavenlyDemonNeigong()
        {
        }

        // Token: 0x06000037 RID: 55 RVA: 0x00003A1F File Offset: 0x00001C1F
        public HeavenlyDemonNeigong(CombatSkillKey skillKey) : base(skillKey, 69424)
        {
        }

        protected override void ActivePhase2Effect(DataContext context)
        {
            base.AppendAffectedData(context, this.CharacterId, 69, EDataModifyType.TotalPercent, -1);
            base.AppendAffectedData(context, this.CharacterId, 102, EDataModifyType.TotalPercent, -1);
            base.CombatChar.OuterInjuryAutoHealSpeeds.Add(1);
            base.CombatChar.InnerInjuryAutoHealSpeeds.Add(1);
            base.CombatChar.InnerOldInjuryAutoHealSpeeds.Add(1);
            base.CombatChar.OuterOldInjuryAutoHealSpeeds.Add(1);
            //base.AppendAffectedAllEnemyData(context, 212, EDataModifyType.Custom, -1);
            //base.AppendAffectedAllEnemyData(context, 213, EDataModifyType.Custom, -1);
            NeiliAllocation originNeiliAllocation = base.CombatChar.GetOriginNeiliAllocation();
            for (byte b = 0; b < 4; b += 1)
            {
                base.CombatChar.ChangeNeiliAllocation(context, b, (int)((double)(originNeiliAllocation.GetTotal() / 4) * 1.0), false);
            }
            Events.RegisterHandler_NormalAttackEnd(new Events.OnNormalAttackEnd(this.OnNormalAttackEnd));
            Events.RegisterHandler_CombatStateMachineUpdateEnd(new Events.OnCombatStateMachineUpdateEnd(this.OnStateMachineUpdateEnd));

            this._inAttackRange = DomainManager.Combat.InAttackRange(base.CombatChar);
            base.AppendAffectedAllEnemyData(context, 8, EDataModifyType.TotalPercent, -1);
            base.AppendAffectedAllEnemyData(context, 7, EDataModifyType.TotalPercent, -1);

            base.AppendAffectedData(context, base.CharacterId, 89, EDataModifyType.Custom, -1);

            base.AppendAffectedData(context, base.CharacterId, 76, EDataModifyType.Add, -1);
            //inevitable hits
            base.AppendAffectedData(context, base.CharacterId, 251, EDataModifyType.Custom, -1);

            //Set defeat markers to 72 before you get defeated
            base.AppendAffectedData(context, base.CharacterId, 281, EDataModifyType.Custom, -1);
            Events.RegisterHandler_CombatStateMachineUpdateEnd(new Events.OnCombatStateMachineUpdateEnd(this.OnCombatStateMachineUpdateEnd));
        }

        private void OnCombatStateMachineUpdateEnd(DataContext context, CombatCharacter combatChar)
        {
            bool flag = combatChar == base.CombatChar;
            if (flag)
            {
                this.UpdateCanAffect();
            }
        }

        // Token: 0x06001219 RID: 4633 RVA: 0x000D8E28 File Offset: 0x000D7028
        private void UpdateCanAffect()
        {
            bool canAffect = CombatChar.GetDefeatMarkCollection().GetTotalCount() < RequireDefeatMarkCount && base.CombatChar.CalcBreakBodyPartCount() < RequireBreakBodyPartCount;
            bool flag = canAffect == this._canAffect;
            if (!flag)
            {
                bool needUpdate = this._canAffect;
                this._canAffect = canAffect;
                bool flag2 = needUpdate;
                if (flag2)
                {
                    DomainManager.Combat.AddToCheckFallenSet(base.CharacterId);
                }
            }
        }
        public override void OnEnable(DataContext context)
        {
            base.OnEnable(context);
            Events.RegisterHandler_DistanceChanged(new Events.OnDistanceChanged(this.OnDistanceChanged));
        }
        public override void OnDisable(DataContext context)
        {
            Events.UnRegisterHandler_DistanceChanged(new Events.OnDistanceChanged(this.OnDistanceChanged));           
            Events.UnRegisterHandler_NormalAttackEnd(new Events.OnNormalAttackEnd(this.OnNormalAttackEnd));
            Events.UnRegisterHandler_CombatStateMachineUpdateEnd(new Events.OnCombatStateMachineUpdateEnd(this.OnStateMachineUpdateEnd));
            Events.UnRegisterHandler_CombatStateMachineUpdateEnd(new Events.OnCombatStateMachineUpdateEnd(this.OnCombatStateMachineUpdateEnd));
            base.OnDisable(context);
        }

        private void OnDistanceChanged(DataContext context, CombatCharacter mover, short distance, bool isMove, bool isForced)
        {
            bool inAttackRange = DomainManager.Combat.InAttackRange(base.CombatChar);
            bool flag = inAttackRange == this._inAttackRange;
            if (!flag)
            {
                this._inAttackRange = inAttackRange;
                base.InvalidateAllEnemyCache(context, 8);
                base.InvalidateAllEnemyCache(context, 7);
            }
        }
        // Token: 0x06000039 RID: 57 RVA: 0x00003AE8 File Offset: 0x00001CE8
        public override bool GetModifiedValue(AffectedDataKey dataKey, bool dataValue)
        {
            if (dataKey.CharId == base.CharacterId && dataKey.FieldId == 281)
                return dataValue || this._canAffect;

            if (dataKey.CharId == base.CharacterId && dataKey.FieldId == 251)
            {
                if (!dataKey.IsNormalAttack)
                    base.ShowSpecialEffectTips(4);
                return true;
            }

            // existing behavior for the enemy fields you appended (confirm which field this was for)
            return !DomainManager.Combat.InAttackRange(base.CombatChar);
        }
        private void OnStateMachineUpdateEnd(DataContext context, CombatCharacter combatChar)
        {
            bool flag = base.CombatChar != combatChar || DomainManager.Combat.Pause;
            if (!flag)
            {
                this._frameCounter++;
                bool flag2 = this._frameCounter < (int)this.AddNeiliAllocationFrame;
                if (!flag2)
                {
                    this._frameCounter = 0;
                    for (byte type = 0; type < 4; type += 1)
                    {
                        base.CombatChar.ChangeNeiliAllocation(context, type, 1, true, true);
                    }
                }
            }
        }

        public override long GetModifiedValue(AffectedDataKey dataKey, long dataValue)
        {
            EDamageType damageType = (EDamageType)dataKey.CustomParam0;
            bool flag = dataKey.CharId != base.CharacterId || dataKey.CombatSkillId < 0 || damageType != EDamageType.Direct || base.CombatChar.UsableTrickCount <= base.EnemyChar.UsableTrickCount;
            long result;
            if (flag)
            {
                result = dataValue;
            }
            else
            {
                bool flag2 = dataKey.FieldId == 89;
                if (flag2)
                {
                    result = dataValue * DamageMultMoreStyles;
                }
                else
                {
                    result = dataValue;
                }
            }
            return result;
        }

        //Normal attacks can interrupt
        private void OnNormalAttackEnd(DataContext context, CombatCharacter attacker, CombatCharacter defender, sbyte trickType, int pursueIndex, bool hit, bool isFightBack)
        {
            bool flag = !hit || pursueIndex != 0 || attacker != base.CombatChar || base.CurrEnemyChar.GetPreparingSkillId() < 0;
            if (!flag)
            {
                bool flag2 = DomainManager.Combat.InterruptSkill(context, base.CurrEnemyChar, 100);
                if (flag2)
                {
                    base.CurrEnemyChar.SetAnimationToPlayOnce(base.CurrEnemyChar.GetBeHitAni(2), context);
                    DomainManager.Combat.SetProperLoopAniAndParticle(context, base.CurrEnemyChar, false);
                    base.ShowSpecialEffectTips(1);
                }
            }
        }

        // Token: 0x0600003A RID: 58 RVA: 0x00003B10 File Offset: 0x00001D10
        public override int GetModifyValue(AffectedDataKey dataKey, int currModifyValue)
        {
            if (dataKey.FieldId == 76)
            {
               return (int)AddPursueOdds[dataKey.CustomParam0];
            }
            
            // 🔹 Range-based penalty (checked first)
            if (this._inAttackRange)
            {
                ushort fieldId = dataKey.FieldId;

                if (fieldId == 7 || fieldId == 8)
                {
                    return ReduceRecoveryOfBreathAndStancePercent;
                }
            }

            // 🔹 Character-specific modifiers
            if (dataKey.CharId != base.CharacterId)
            {
                return 0;
            }

            if (dataKey.FieldId == 69 && base.CombatChar.PursueAttackCount > 0)
            {
                return AddNormalAttackPercent + AddDamage;
            }

            switch (dataKey.FieldId)
            {
                case 69:
                    return AddDamage;

                case 102:
                    return ReduceDamage;

                default:
                    return 0;
            }
        }

        private static readonly sbyte[] AddPursueOdds = new sbyte[]
        {
            100,
            80,
            80,
            60,
            40
        };

        private const int RequireDefeatMarkCount = 72;

        // Token: 0x04000A9A RID: 2714
        private const int RequireBreakBodyPartCount = 6;

        // Token: 0x04000A9B RID: 2715
        private bool _canAffect;

        private const int AddNormalAttackPercent = 350;

        private const int DamageMultMoreStyles = 3;

        private const int ReduceRecoveryOfBreathAndStancePercent = -75;

        private bool _inAttackRange;

        // Token: 0x0400001B RID: 27
        private const int AddDamage = 200;

        // Token: 0x0400001C RID: 28
        private const int ReduceDamage = -70;

        private sbyte AddNeiliAllocationFrame = 60;

        // Token: 0x04004EF3 RID: 20211
        private int _frameCounter;
    }
}
