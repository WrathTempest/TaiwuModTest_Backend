using Config;
using GameData.Common;
using GameData.Domains;
using GameData.Domains.Building;
using GameData.Domains.Character;
using GameData.Domains.Character.ParallelModifications;
using GameData.Domains.Combat.Ai;
using GameData.Domains.Organization;
using GameData.Domains.TaiwuEvent.EventHelper;
using HarmonyLib;
using Redzen.Random;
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
    public class CharacterRecruit_Patches
    {
        [HarmonyPatch(typeof(BuildingDomain), "CreateCharacterByRecruitCharacterData")]
        [HarmonyPostfix]
        public static void ModifyRecurit(BuildingDomain __instance, ref int __result, DataContext context)
        {
            GameData.Domains.Character.Character recruit = DomainManager.Character.GetElement_Objects(__result);
            sbyte org = (sbyte)context.Random.Next(1, 15);
            OrganizationItem orgConfig = Organization.Instance[org];
            short orgMemberId = OrganizationDomain.GetMemberId(org, 8);
            OrganizationMemberItem orgMemberConfig = OrganizationMember.Instance[orgMemberId];
            recruit.SetExtraNeili((int)orgMemberConfig.Neili, context);
            recruit.SetConsummateLevel(18, context);
            short[] lifeSkillsAdjust = orgMemberConfig.LifeSkillsAdjust;
            for (int i = 0; i < lifeSkillsAdjust.Length; i++)
            {
                lifeSkillsAdjust[i] = 300;
            }
            Helpers.Call(recruit, "OfflineCreateInitialLifeSkills", new Type[] {typeof (IRandomSource), typeof(short[]), typeof(sbyte) }, context.Random, lifeSkillsAdjust, (sbyte)8);          
            recruit.RecreateFeatures(context, 200, 2);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(EventHelper), "SetTaiwuAsLeaderOfTaiwuVillage")]
        public static void SetTaiwuAsLeaderOfTaiwuVillage()
        {
            DataContext context = DomainManager.TaiwuEvent.MainThreadDataContext;
            short taiwuVillageSettlementId = DomainManager.Taiwu.GetTaiwuVillageSettlementId();
            List<GameData.Domains.Character.Character> list = new List<GameData.Domains.Character.Character>();
            DomainManager.Organization.GetCharactersFromSettlement(taiwuVillageSettlementId, 0, 8, list);
            IRandomSource random = context.Random;
            foreach (GameData.Domains.Character.Character villager in list)
            {
                if (villager.IsTaiwu()) continue;
                sbyte org = (sbyte)context.Random.Next(1, 15);
                OrganizationItem orgConfig = Organization.Instance[org];
                short orgMemberId = OrganizationDomain.GetMemberId(org, 8);
                OrganizationMemberItem orgMemberConfig = OrganizationMember.Instance[orgMemberId];
                villager.SetExtraNeili((int)orgMemberConfig.Neili, context);
                villager.SetConsummateLevel(18, context);
                villager.RecreateFeatures(context, 200, 2);
                villager.SetActualAge(18, context);
                villager.SetCurrAge(18, context);
                short[] lifeSkillsAdjust = orgMemberConfig.LifeSkillsAdjust;
                for (int i = 0; i < lifeSkillsAdjust.Length; i++)
                {
                    lifeSkillsAdjust[i] = 300;
                }
                //CreateIntelligentCharacterModification mod = new CreateIntelligentCharacterModification();
                //mod.CombatSkills = new List<GameData.Domains.CombatSkill.CombatSkill>();
                //mod.InventorySkillBooks = new List<InventoryCombatSkillBookParams>();
                //Helpers.Call(villager, "OfflineAddPresetOrgMemberCombatSkills", context, mod, orgConfig, orgMemberConfig, 100);
                Helpers.Call(villager, "OfflineCreateInitialLifeSkills", new Type[] { typeof(IRandomSource), typeof(short[]), typeof(sbyte) }, context.Random, lifeSkillsAdjust, (sbyte)8);

                //mod.SkillWeaponIds = new HashSet<short>();
                //DomainManager.CombatSkill.RegisterCombatSkills(villager.GetId(), mod.CombatSkills);
                //DomainManager.Extra.InitCombatSkillProficiency(context, villager);
                //DomainManager.Character.AutoActivateReadCombatSkillNormalPages(context, mod.CombatSkills, villager.GetId());
            }
        }
    }
}
