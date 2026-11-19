using Config;
using GameData.Domains;
using GameData.Domains.SpecialEffect.CombatSkill.XiangShu.Agile;
using GameData.Domains.SpecialEffect.CombatSkill.XiangShu.Attack.HuanXin;
using GameData.Domains.SpecialEffect.CombatSkill.XiangShu.Attack.ShuFang;
using GameData.Domains.SpecialEffect.CombatSkill.XiangShu.Attack.XiangShu;
using GameData.Domains.SpecialEffect.CombatSkill.XiangShu.Attack.ZiWuXiao;
using GameData.Domains.SpecialEffect.CombatSkill.XiangShu.Defense;
using GameData.Domains.SpecialEffect.CombatSkill.XiangShu.Neigong.Boss;
using GameData.Domains.SpecialEffect.CombatSkill.XiangShu.Neigong.RandomEnemy;
using Config;
using HarmonyLib;
using TaiwuModdingLib.Core.Plugin;
using TaiwuModTest_Backend.Logging;
using TaiwuModTest_Backend.Utils;
using TaiwuModTest_Backend.Passives;
using TaiwuModTest_Backend.Patches;
using TaiwuModTest_Backend.BossAnimPatches;
using GameData.Domains.Character;

namespace TaiwuModTest_Backend
{
    [PluginConfig("TaiwuBossMod", "Izayoixx", "1.0.0.0")]
    public class BossPlugin : TaiwuRemakePlugin
    {
        public static string identifier = "com.izayoixx.TaiwuBossMod";
        private Harmony harmony;
        public static string pluginDir;

        public static int SectRef = 1;
        public static int BossID = 14;
        public static bool RemoveNegFeatures = false;
        public static bool LearnBossSkills = false;
        public static bool SetHarmony = false;
        public static bool FreeSkills = false;
        public static bool NoWeight = false;
        public static bool CustomWeapon = false;
        public static bool HealthBuff = false;
        public static bool ModifyRatio = false;
        public static bool CustomCharTemplate = false;
        public static int InnerRatio = 50;
        public static bool MaxExp = false;
        public static bool BuildingCore = false;
        public static int BuildingCoreAmount = 0;
        public static int SkillLearnType = -1;
        public static bool MaxFame = false;
        public static bool DoubleNeili = false;
        public static string CustomName = "";
        public static bool LearnLifeSkills = false;
        public static bool SetImmortal = false;
        public static bool MaxJiao = false;
        public static bool LegendaryBookMax = false;
        public static bool RemoveAgeMarkers = false;
        public static bool SecondPhase = false;
        public static bool MaxPower = false;

        public static List<CustomEffect> CustomEffectDict = new List<CustomEffect>();

        public static int TaiwuID;
        public static int Taiwu_Template;
        

        public static List<short> NewSkillList = new List<short>();

        public override void Initialize()
        {
            FileLogger.Init();
            ModIdResolver.Log = s => FileLogger.Info(s);
            harmony = new Harmony("identifier");
            harmony.PatchAll(typeof(Building_Patches));
            harmony.PatchAll(typeof(CharacterFeature_Patches));
            harmony.PatchAll(typeof(Combat_Patches));
            harmony.PatchAll(typeof(LoaderHooks));
            harmony.PatchAll(typeof(Misc_Patches));
            harmony.PatchAll(typeof(SkillUse_Patches));
            harmony.PatchAll(typeof(SpecialEffect_Patches));
            harmony.PatchAll(typeof(WeaponAnim_Patches));
            harmony.PatchAll(typeof(VisualAge_Patches));
            harmony.PatchAll(typeof(SkillFunction_Patches));
            harmony.PatchAll(typeof(Dragon_Patches));
            harmony.PatchAll(typeof(LegendaryBook_Patches));
            //harmony.PatchAll(typeof(CharacterRecruit_Patches));
            harmony.PatchAll(typeof(BossCastBackend));
            pluginDir = DomainManager.Mod.GetModDirectory(base.ModIdStr);
            FileLogger.Info($"Initialized Backend Mod!");
            MergeModData();
            InitializeModData();
        }
        public override void OnModSettingUpdate()
        {
            DomainManager.Mod.GetSetting(base.ModIdStr, "SectRef", ref SectRef);
            DomainManager.Mod.GetSetting(base.ModIdStr, "BossID", ref BossID);
            DomainManager.Mod.GetSetting(base.ModIdStr, "RemoveNegFeatures", ref RemoveNegFeatures);
            DomainManager.Mod.GetSetting(base.ModIdStr, "LearnBossSkills", ref LearnBossSkills);
            DomainManager.Mod.GetSetting(base.ModIdStr, "SetHarmony", ref SetHarmony);
            DomainManager.Mod.GetSetting(base.ModIdStr, "FreeSkills", ref FreeSkills);
            DomainManager.Mod.GetSetting(base.ModIdStr, "NoWeight", ref NoWeight);
            DomainManager.Mod.GetSetting(base.ModIdStr, "CustomWeapon", ref CustomWeapon);
            DomainManager.Mod.GetSetting(base.ModIdStr, "HealthBuff", ref HealthBuff);
            DomainManager.Mod.GetSetting(base.ModIdStr, "ModifyRatio", ref ModifyRatio);
            DomainManager.Mod.GetSetting(base.ModIdStr, "InnerRatio", ref InnerRatio);
            DomainManager.Mod.GetSetting(base.ModIdStr, "CustomCharTemplate", ref CustomCharTemplate);
            DomainManager.Mod.GetSetting(base.ModIdStr, "MaxExp", ref MaxExp);
            DomainManager.Mod.GetSetting(base.ModIdStr, "BuildingCore", ref BuildingCore);
            DomainManager.Mod.GetSetting(base.ModIdStr, "BuildingCoreAmount", ref BuildingCoreAmount);
            DomainManager.Mod.GetSetting(base.ModIdStr, "SkillLearnType", ref SkillLearnType);
            DomainManager.Mod.GetSetting(base.ModIdStr, "MaxFame", ref MaxFame);
            DomainManager.Mod.GetSetting(base.ModIdStr, "DoubleNeili", ref DoubleNeili);
            DomainManager.Mod.GetSetting(base.ModIdStr, "CustomName", ref CustomName);
            DomainManager.Mod.GetSetting(base.ModIdStr, "LearnLifeSkills", ref LearnLifeSkills);
            DomainManager.Mod.GetSetting(base.ModIdStr, "SetImmortal", ref SetImmortal);
            DomainManager.Mod.GetSetting(base.ModIdStr, "MaxJiao", ref MaxJiao);
            DomainManager.Mod.GetSetting(base.ModIdStr, "LegendaryBookMax", ref LegendaryBookMax);
            DomainManager.Mod.GetSetting(base.ModIdStr, "RemoveAgeMarkers", ref RemoveAgeMarkers);
            DomainManager.Mod.GetSetting(base.ModIdStr, "SecondPhase", ref SecondPhase);
            DomainManager.Mod.GetSetting(base.ModIdStr, "MaxPower", ref MaxPower);
            if (BossID >= 14 || BossID == 10)
            {
                BossID = -1;
            }
            if (SkillLearnType > 4)
            {
                SkillLearnType = -1;
            }
            InitializeModData();
            //DumpSectIds();
        }

        public override void OnLoadedArchiveData()
        {
            base.OnLoadedArchiveData();
            FileLogger.Init();
            MergeModData();
            InitializeModData();
            UpdatePlayerChar();

        }

        public override void OnEnterNewWorld()
        {
            base.OnEnterNewWorld();
            FileLogger.Init();
            MergeModData();
            InitializeModData();
            UpdatePlayerChar();
        }
        public override void Dispose()
        {
            harmony.UnpatchSelf();
        }
        public static void UpdatePlayerChar()
        {
            GameData.Domains.Character.Character taiwu = DomainManager.Taiwu.GetTaiwu();
            if (taiwu == null)
            {
                return;
            }
            TaiwuID = taiwu.GetId();
            Taiwu_Template = taiwu.GetTemplateId();
        }

        public static void InitializeModData()
        {
            CustomEffectDict.Clear();
            NewSkillList.Clear();
            List<CombatSkillItem> modSkills = ModConfigData.GetModConfigData<CombatSkillItem>("CombatSkillItem");
            foreach (CombatSkillItem skill in modSkills)
            {
                NewSkillList.Add(skill.TemplateId);
            }
            

            CustomEffectDict.Add(new CustomEffect("HeavenlyDemonAttack", new List<Type>
            {
                typeof(HeavenlyDemonAttack),
                typeof(ChaiRen),
            }));
            CustomEffectDict.Add(new CustomEffect("HeavenlyDemonAttack2", new List<Type>
            {
                typeof(HeavenlyDemonAttack2),
            }));
            CustomEffectDict.Add(new CustomEffect("HeavenlyDemonAttack3", new List<Type>
            {
                typeof(GuiShenXuanYiLing),
                typeof(HeavenlyDemonAttack3)
            }));
            CustomEffectDict.Add(new CustomEffect("HeavenlyDemonAssist", new List<Type>
            {
                typeof(HeavenlyDemonAssist)
            }));
            CustomEffectDict.Add(new CustomEffect("HeavenlyDemonDefense", new List<Type>
            {
                typeof(SanYuanJiuDunTianDiBian), //heal random defeat markers
                typeof(XuanYuJueShen), //apply random debuffs to enemy
                typeof(XiTuShiLing), //steal true qi when hit
                typeof(JiuBao) //after skill redistribute injuries
            }));
            CustomEffectDict.Add(new CustomEffect("HeavenlyDemonAgile", new List<Type>
            {
                typeof(HeavenlyDemonAgile),
                typeof(XieNiWuSheng),
                typeof(CheDiBingTian),
                typeof(YiFeiYan),
                typeof(ChenRan),
                typeof(BaiLongQianYuan)
            }));
            CustomEffectDict.Add(new CustomEffect("HeavenlyDemonNeigong", new List<Type>
            {
                typeof(HeavenlyDemonNeigong), //reduce enemy recovery if in attack range, increase damage if you have more styles than opponent, increase follow up attack rate
                //typeof(FuJunYouYu), //add to assist skill
            }));

        }

        public static void MergeModData()
        {
            ModConfigData.Initialize();
            DataFileHandler.LoadAndMergeAll();
        }

        public static bool IsBossEnabled()
        {
            if (BossID < 0 || BossID >= Boss.Instance.Count || Boss.Instance[BossID] == null) return false;
            return true;
        }
    }
}
