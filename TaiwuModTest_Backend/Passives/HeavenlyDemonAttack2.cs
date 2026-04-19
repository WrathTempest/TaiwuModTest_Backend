using GameData.Combat.Math;
using GameData.Common;
using GameData.DomainEvents;
using GameData.Domains;
using GameData.Domains.Character;
using GameData.Domains.Combat;
using GameData.Domains.CombatSkill;
using GameData.Domains.SpecialEffect;
using GameData.Domains.SpecialEffect.CombatSkill;
using GameData.Domains.SpecialEffect.CombatSkill.Common.Agile;
using GameData.Domains.SpecialEffect.CombatSkill.XiangShu.Neigong.RandomEnemy;
using GameData.GameDataBridge;
using GameData.Utilities;
using HarmonyLib;
using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using TaiwuModTest_Backend.Logging;
using TaiwuModTest_Backend.Utils;

namespace TaiwuModTest_Backend.Passives
{
    internal class HeavenlyDemonAttack2 : CombatSkillEffectBase
    {
        public HeavenlyDemonAttack2()
        {
        }

        public HeavenlyDemonAttack2(CombatSkillKey skillKey) : base(skillKey, 69425)
        {
        }

        public override void OnEnable(DataContext context)
        {
            //this.UpdateEnemyUid(true);
            Events.RegisterHandler_PrepareSkillBegin(new Events.OnPrepareSkillBegin(this.OnPrepareSkillBegin));
            Events.RegisterHandler_CombatCharChanged(new Events.OnCombatCharChanged(this.OnCombatCharChanged));
            Events.RegisterHandler_GetTrick(new Events.OnGetTrick(this.OnGetTrick));
            Events.RegisterHandler_SkillEffectChange(new Events.OnSkillEffectChange(this.OnSkillEffectChange));

            Array.Copy(base.CombatChar.GetDefeatMarkCollection().PoisonMarkList, this._selfLastPoisonMark, 6);
            this._selfMarkUid = new DataUid(8, 10, (ulong)((long)base.CharacterId), 50U);
            GameDataBridge.AddPostDataModificationHandler(this._selfMarkUid, base.DataHandlerKey, new Action<DataContext, DataUid>(this.OnSelfMarkChanged));

            this._selfLastNeiliAllocation = base.CombatChar.GetNeiliAllocation();
            this._selfNeiliAllocationUid = new DataUid(8, 10, (ulong)((long)base.CharacterId), 3U);
            GameDataBridge.AddPostDataModificationHandler(this._selfNeiliAllocationUid, base.DataHandlerKey, new Action<DataContext, DataUid>(this.OnSelfNeiliAllocationChanged));
            this.UpdateEnemyUid(true);
        }

        // Token: 0x06003246 RID: 12870 RVA: 0x0021ED10 File Offset: 0x0021CF10
        public override void OnDisable(DataContext context)
        {
            GameDataBridge.RemovePostDataModificationHandler(this._enemyTricksUid, base.DataHandlerKey);
            Events.UnRegisterHandler_PrepareSkillBegin(new Events.OnPrepareSkillBegin(this.OnPrepareSkillBegin));
            Events.UnRegisterHandler_CombatCharChanged(new Events.OnCombatCharChanged(this.OnCombatCharChanged));
            Events.UnRegisterHandler_GetTrick(new Events.OnGetTrick(this.OnGetTrick));
            Events.UnRegisterHandler_SkillEffectChange(new Events.OnSkillEffectChange(this.OnSkillEffectChange));
            GameDataBridge.RemovePostDataModificationHandler(this._selfMarkUid, base.DataHandlerKey);
            GameDataBridge.RemovePostDataModificationHandler(this._enemyInjuriesUid, base.DataHandlerKey);
            GameDataBridge.RemovePostDataModificationHandler(this._selfNeiliAllocationUid, base.DataHandlerKey);
            GameDataBridge.RemovePostDataModificationHandler(this._enemyNeiliAllocationUid, base.DataHandlerKey);
        }

        private void OnPrepareSkillBegin(DataContext context, int charId, bool isAlly, short skillId)
        {
            bool flag = charId != base.CharacterId || skillId != base.SkillTemplateId;
            if (!flag)
            {
                bool flag2 = base.EffectCount <= 0;
                if (flag2)
                {
                    this.IsSrcSkillPerformed = true;
                    base.AddMaxEffectCount(true);
                }
                else
                {
                    base.RemoveSelf(context);
                }
            }
        }

        // Token: 0x06003248 RID: 12872 RVA: 0x0021EDD4 File Offset: 0x0021CFD4
        private void OnCombatCharChanged(DataContext context, bool isAlly)
        {
            bool flag = isAlly == base.CombatChar.IsAlly;
            if (!flag)
            {
                this.UpdateEnemyUid(false);
            }
        }

        private void OnSelfNeiliAllocationChanged(DataContext context, DataUid dataUid)
        {
            NeiliAllocation newNeiliAllocation = base.CombatChar.GetNeiliAllocation();

            for (int type = 0; type < 4; type++)
            {
                // If any allocation decreased compared to last state
                if (newNeiliAllocation[type] < this._selfLastNeiliAllocation[type])
                {
                    base.ReduceEffectCount(1);
                    break;
                }
            }

            this._selfLastNeiliAllocation = newNeiliAllocation;
        }

        private unsafe void OnEnemyNeiliAllocationChanged(DataContext context, DataUid dataUid)
        {
            CombatCharacter currEnemy = DomainManager.Combat.GetCombatCharacter(!base.CombatChar.IsAlly, false);
            NeiliAllocation newNeiliAllocation = currEnemy.GetNeiliAllocation();
            bool affected = false;
            for (byte type = 0; type < 4; type += 1)
            {
                int changeValue = Math.Abs(newNeiliAllocation[type] - _enemyLastNeiliAllocation[type]);
                bool flag = changeValue == 0;
                if (!flag)
                {
                    base.CombatChar.ChangeNeiliAllocation(context, type, changeValue * 2, true, true);
                    affected = true;
                }
            }
            bool flag2 = affected;
            if (flag2)
            {
                base.ShowSpecialEffectTips(2);
            }
            this._enemyLastNeiliAllocation = newNeiliAllocation;
        }

        private void OnSelfMarkChanged(DataContext context, DataUid dataUid)
        {
            byte[] poisonMarks = base.CombatChar.GetDefeatMarkCollection().PoisonMarkList;
            for (sbyte type = 0; type < 6; type += 1)
            {
                byte newCount = poisonMarks[(int)type];
                bool flag = newCount > this._selfLastPoisonMark[(int)type];
                if (flag)
                {
                    base.ReduceEffectCount((int)(newCount - this._selfLastPoisonMark[(int)type]));
                    bool flag2 = base.EffectCount <= 0;
                    if (flag2)
                    {
                        break;
                    }
                }
                this._selfLastPoisonMark[(int)type] = newCount;
            }
        }

        // Token: 0x06003249 RID: 12873 RVA: 0x0021EE00 File Offset: 0x0021D000
        private void OnGetTrick(DataContext context, int charId, bool isAlly, sbyte trickType, bool usable)
        {
            bool flag = charId != base.CharacterId || usable;
            if (!flag)
            {
                base.ReduceEffectCount(1);
            }
        }

        // Token: 0x0600324A RID: 12874 RVA: 0x0021EE2C File Offset: 0x0021D02C
        private void OnSkillEffectChange(DataContext context, int charId, SkillEffectKey key, short oldCount, short newCount, bool removed)
        {
            bool flag = removed && this.IsSrcSkillPerformed && charId == base.CharacterId && key.SkillId == base.SkillTemplateId && key.IsDirect == base.IsDirect;
            if (flag)
            {
                base.RemoveSelf(context);
            }
        }

        // Token: 0x0600324B RID: 12875 RVA: 0x0021EE7C File Offset: 0x0021D07C
        private void OnEnemyTricksChanged(DataContext context, DataUid dataUid)
        {
            int newCount = DomainManager.Combat.GetCombatCharacter(!base.CombatChar.IsAlly, false).GetTricks().Tricks.Count;
            int addTrickCount = Math.Abs(newCount - this._enemyLastTrickCount);
            bool flag = addTrickCount > 0;
            if (flag)
            {
                DomainManager.Combat.AddRandomTrick(context, base.CombatChar, addTrickCount);
                base.ShowSpecialEffectTips(0);
            }
            this._enemyLastTrickCount = newCount;
        }

        private void OnEnemyInjuriesChanged(DataContext context, DataUid dataUid)
        {
            Injuries selfInjuries = base.CombatChar.GetInjuries();
            Injuries newInjuries = DomainManager.Combat.GetCombatCharacter(!base.CombatChar.IsAlly, false).GetInjuries();
            bool affected = false;
            for (sbyte part = 0; part < 7; part += 1)
            {
                ValueTuple<sbyte, sbyte> selfInjury = selfInjuries.Get(part);
                bool flag = selfInjury.Item1 == 0 && selfInjury.Item2 == 0;
                if (!flag)
                {
                    ValueTuple<sbyte, sbyte> newInjury = newInjuries.Get(part);
                    ValueTuple<sbyte, sbyte> lastInjury = this._enemyLastInjuries.Get(part);
                    int healCount = 0;
                    bool flag2 = newInjury.Item1 != lastInjury.Item1;
                    if (flag2)
                    {
                        healCount += Math.Abs((int)(newInjury.Item1 - lastInjury.Item1));
                    }
                    bool flag3 = newInjury.Item2 != lastInjury.Item2;
                    if (flag3)
                    {
                        healCount += Math.Abs((int)(newInjury.Item2 - lastInjury.Item2));
                    }
                    bool flag4 = healCount == 0;
                    if (!flag4)
                    {
                        while ((int)(selfInjury.Item1 + selfInjury.Item2) > healCount)
                        {
                            bool flag5 = selfInjury.Item1 > 0 && (selfInjury.Item2 == 0 || context.Random.CheckPercentProb(50));
                            if (flag5)
                            {
                                selfInjury.Item1 -= 1;
                            }
                            else
                            {
                                selfInjury.Item2 -= 1;
                            }
                        }
                        bool flag6 = selfInjury.Item1 > 0;
                        if (flag6)
                        {
                            DomainManager.Combat.RemoveInjury(context, base.CombatChar, part, false, selfInjury.Item1, false, false);
                        }
                        bool flag7 = selfInjury.Item2 > 0;
                        if (flag7)
                        {
                            DomainManager.Combat.RemoveInjury(context, base.CombatChar, part, true, selfInjury.Item2, false, false);
                        }
                        affected = true;
                    }
                }
            }
            this._enemyLastInjuries = newInjuries;
            bool flag8 = affected;
            if (flag8)
            {
                DomainManager.Combat.UpdateBodyDefeatMark(context, base.CombatChar);
                base.ShowSpecialEffectTips(1);
            }
        }

        // Token: 0x0600324C RID: 12876 RVA: 0x0021EEF0 File Offset: 0x0021D0F0
        private void UpdateEnemyUid(bool init)
        {
            CombatCharacter currEnemy = DomainManager.Combat.GetCombatCharacter(!base.CombatChar.IsAlly, false);
            this._enemyLastInjuries = currEnemy.GetInjuries();
            this._enemyLastTrickCount = currEnemy.GetTricks().Tricks.Count;
            this._enemyLastNeiliAllocation = currEnemy.GetNeiliAllocation();
            bool flag = !init;
            if (flag)
            {
                GameDataBridge.RemovePostDataModificationHandler(this._enemyTricksUid, base.DataHandlerKey);
                GameDataBridge.RemovePostDataModificationHandler(this._enemyInjuriesUid, base.DataHandlerKey);
                GameDataBridge.RemovePostDataModificationHandler(this._enemyNeiliAllocationUid, base.DataHandlerKey);
            }
            this._enemyTricksUid = new DataUid(8, 10, (ulong)((long)currEnemy.GetId()), 28U);
            this._enemyInjuriesUid = new DataUid(8, 10, (ulong)((long)currEnemy.GetId()), 29U);
            this._enemyNeiliAllocationUid = new DataUid(8, 10, (ulong)((long)currEnemy.GetId()), 3U);
            GameDataBridge.AddPostDataModificationHandler(this._enemyTricksUid, base.DataHandlerKey, new Action<DataContext, DataUid>(this.OnEnemyTricksChanged));
            GameDataBridge.AddPostDataModificationHandler(this._enemyInjuriesUid, base.DataHandlerKey, new Action<DataContext, DataUid>(this.OnEnemyInjuriesChanged));
            GameDataBridge.AddPostDataModificationHandler(this._enemyNeiliAllocationUid, base.DataHandlerKey, new Action<DataContext, DataUid>(this.OnEnemyNeiliAllocationChanged));
        }

        private DataUid _selfMarkUid;

        // Token: 0x04000EDD RID: 3805
        private readonly byte[] _selfLastPoisonMark = new byte[6];

        // Token: 0x04000EDE RID: 3806
        private DataUid _enemyInjuriesUid;

        // Token: 0x04000EDF RID: 3807
        private Injuries _enemyLastInjuries;

        private DataUid _enemyTricksUid;

        // Token: 0x04000EE5 RID: 3813
        private int _enemyLastTrickCount;

        private DataUid _selfNeiliAllocationUid;

        // Token: 0x04000EE7 RID: 3815
        private NeiliAllocation _selfLastNeiliAllocation;

        // Token: 0x04000EE8 RID: 3816
        private DataUid _enemyNeiliAllocationUid;

        // Token: 0x04000EE9 RID: 3817
        private NeiliAllocation _enemyLastNeiliAllocation;
    }
}
