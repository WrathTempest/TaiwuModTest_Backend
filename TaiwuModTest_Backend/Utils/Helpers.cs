using Config;
using GameData.Common;
using GameData.Domains;
using GameData.Domains.Character;
using GameData.Domains.Combat;
using GameData.Domains.CombatSkill;
using GameData.Domains.Item;
using GameData.Domains.SpecialEffect;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;

namespace TaiwuModTest_Backend.Utils
{
    internal class Helpers
    {
        public static void AddBuildingCoreItems(GameData.Domains.Character.Character character, DataContext context, int value)
        {
            List<short> coreItems = new List<short>();
            foreach (BuildingBlockItem building in BuildingBlock.Instance)
            {
                if (building.BuildingCoreItem != -1)
                {
                    coreItems.Add(building.BuildingCoreItem);
                }
            }
            Inventory inventory = character.GetInventory();

            foreach (short itemId in coreItems)
            {
                bool exist = false;

                foreach (var kv in inventory.Items)
                {
                    if (kv.Key.TemplateId == itemId)
                    {
                        exist = true;

                        if (kv.Value < value)
                        {
                            character.AddInventoryItem(context, kv.Key, value);
                        }

                        break;
                    }
                }

                if (!exist)
                {
                    character.CreateInventoryItem(context, 12, itemId, value);
                }
            }
        }

        public static void RemoveAllEquippedWeapons(GameData.Domains.Character.Character character, DataContext context)
        {
            var equipment = character.GetEquipment();
            sbyte[] weaponSlots = EquipmentSlot.EquipmentType2Slots[0];
            ItemKey[] weaponKeys = new ItemKey[weaponSlots.Length];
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
        }

        public static void EquipDefaultWeapon(GameData.Domains.Character.Character character, DataContext context)
        {
            sbyte[] weaponSlots = EquipmentSlot.EquipmentType2Slots[0];
            ItemKey weapon = DomainManager.Item.CreateWeapon(context, 1, 1);
            character.AddInventoryItem(context, weapon, 1);
            character.ChangeEquipment(context, -1, weaponSlots[0], weapon);
        }

        public static void RepairAllEquipment(GameData.Domains.Character.Character character, DataContext context)
        {
            var equipment = character.GetEquipment();
            foreach (ItemKey key in equipment)
            {
                if (key.IsValid())
                {
                    EquipmentBase equip = DomainManager.Item.GetBaseEquipment(key);
                    equip.SetCurrDurability(equip.GetMaxDurability(), context);
                }
            }
        }

        public static void RefreshModWeapons(GameData.Domains.Character.Character character, DataContext context)
        {
            var equipment = character.GetEquipment();
            var inventory = character.GetInventory();
            List<WeaponItem> weapons = new List<WeaponItem>();
            sbyte[] weaponSlots = EquipmentSlot.EquipmentType2Slots[0];

            weapons = ModConfigData.GetModConfigData<WeaponItem>("WeaponItem");
            int modWeaponCount = weapons.Count() > 3 ? 3 : weapons.Count();
            if (weapons.Count > 0)
            {
                int id = weapons[0].TemplateId;
                bool hasItem = equipment.Any(item => item.TemplateId == id) || inventory.Items.Any(pair => pair.Key.TemplateId == id);

                // =========================
                // remove and re-equip mod weapons
                // =========================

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
                for (int i = 0; i < modWeaponCount; i++)
                {
                    ItemKey weapon = DomainManager.Item.CreateWeapon(context, weapons[i].TemplateId, 1);
                    character.AddInventoryItem(context, weapon, 1);
                    character.ChangeEquipment(context, -1, weaponSlots[i], weapon);
                }

            }
        }
        public static bool HasCustomFeature(GameData.Domains.Character.Character character)
        {
            GameData.Domains.Character.Character taiwu = character;
            List<short> featureIds = taiwu.GetFeatureIds();
            List<short> modTemplates = ModConfigData.GetTemplateIds<CharacterFeatureItem>("CharacterFeatureItem");
            foreach (short features in featureIds)
            {
                if (modTemplates.Contains(features)) return true;
            }
            return false;
        }
        public static bool HasCustomFeature()
        {
            if (DomainManager.Taiwu.GetTaiwu() == null) return false;
            GameData.Domains.Character.Character taiwu = DomainManager.Taiwu.GetTaiwu();
            List<short> featureIds = taiwu.GetFeatureIds();
            List<short> modTemplates = ModConfigData.GetTemplateIds<CharacterFeatureItem>("CharacterFeatureItem");
            foreach (short features in featureIds)
            {
                if (modTemplates.Contains(features)) return true;
            }
            return false;
        }




        public static void EquipAttackSkillList(CombatCharacter __instance, DataContext context, List<short> newskillList)
        {
            int id = __instance.GetId();
            GameData.Domains.Character.Character Char = __instance.GetCharacter();
            //LearnSkillList(__instance, context, newskillList);
            short[] equippedCombatSkills = Char.GetEquippedCombatSkills();

            foreach (short skill in newskillList)
            {
                if (Config.CombatSkill.Instance[skill] != null && !equippedCombatSkills.Contains(skill))
                {
                    sbyte equiptype = Config.CombatSkill.Instance[skill].EquipType;
                    int availableSlotCount = (int)Char.GetCombatSkillSlotCountWithGeneric(equiptype) - Char.GetCombatSkillTypeRequireGrid(equiptype);
                    sbyte skillRequiredSlotCount = Char.GetCombatSkillGridCost(skill);
                    if (availableSlotCount >= skillRequiredSlotCount)
                    {
                        Char.AddEquippedCombatSkill(context, skill);
                    }
                }
            }
            newskillList.AddRange(__instance.GetAttackSkillList());
            __instance.SetAttackSkillList(newskillList, context);
        }

        public static void RemoveEquippedSkills(GameData.Domains.Character.Character character, DataContext context, List<short> skillList)
        {
            foreach (short skill in skillList)
            {
                if (Config.CombatSkill.Instance[skill] != null)
                {
                    character.RemoveEquippedCombatSkill(context, skill);
                }

            }
        }

        public static void AppendNeigongSkills(CombatCharacter __instance, DataContext context, List<short> newskillList)
        {
            int id = __instance.GetId();
            GameData.Domains.Character.Character Char = __instance.GetCharacter();
            LearnSkillList(__instance, context, newskillList);
            short[] equippedCombatSkills = Char.GetEquippedCombatSkills();
            List<short> actualSkills = new List<short>();
            foreach (short skill in newskillList)
            {
                if (Config.CombatSkill.Instance[skill] != null && !equippedCombatSkills.Contains(skill))
                {
                    sbyte equiptype = Config.CombatSkill.Instance[skill].EquipType;
                    int availableSlotCount = (int)Char.GetCombatSkillSlotCountWithGeneric(equiptype) - Char.GetCombatSkillTypeRequireGrid(equiptype);
                    sbyte skillRequiredSlotCount = Char.GetCombatSkillGridCost(skill);
                    if (availableSlotCount >= skillRequiredSlotCount)
                    {
                        Char.AddEquippedCombatSkill(context, skill);
                        actualSkills.Add(skill);
                    }
                }
            }
            actualSkills.AddRange(__instance.GetNeigongList());
            __instance.SetNeigongList(actualSkills, context);
        }

        public static void ReplaceAgileSkillList(CombatCharacter __instance, DataContext context, List<short> newskillList)
        {
            int id = __instance.GetId();
            GameData.Domains.Character.Character Char = __instance.GetCharacter();
            LearnSkillList(__instance, context, newskillList);
            List<short> agileSkills = __instance.GetAgileSkillList();
            RemoveEquippedSkills(Char, context, agileSkills);
            List<short> actualSkills = new List<short>();
            foreach (short skill in newskillList)
            {
                if (Config.CombatSkill.Instance[skill] != null)
                {
                    sbyte equiptype = Config.CombatSkill.Instance[skill].EquipType;
                    int availableSlotCount = (int)Char.GetCombatSkillSlotCountWithGeneric(equiptype) - Char.GetCombatSkillTypeRequireGrid(equiptype);
                    sbyte skillRequiredSlotCount = Char.GetCombatSkillGridCost(skill);
                    if (availableSlotCount >= skillRequiredSlotCount)
                    {
                        Char.AddEquippedCombatSkill(context, skill);
                        actualSkills.Add(skill);
                    }
                }
            }
            __instance.SetAgileSkillList(actualSkills, context); //actually set it inside combat
        }

        public static void ReplaceDefenseSkillList(CombatCharacter __instance, DataContext context, List<short> newskillList)
        {
            int id = __instance.GetId();
            GameData.Domains.Character.Character Char = __instance.GetCharacter();
            LearnSkillList(__instance, context, newskillList);
            List<short> defenseSkills = __instance.GetDefenceSkillList();
            RemoveEquippedSkills(Char, context, defenseSkills);
            List<short> actualSkills = new List<short>();
            foreach (short skill in newskillList)
            {
                if (Config.CombatSkill.Instance[skill] != null)
                {
                    sbyte equiptype = Config.CombatSkill.Instance[skill].EquipType;
                    int availableSlotCount = (int)Char.GetCombatSkillSlotCountWithGeneric(equiptype) - Char.GetCombatSkillTypeRequireGrid(equiptype);
                    sbyte skillRequiredSlotCount = Char.GetCombatSkillGridCost(skill);
                    if (availableSlotCount >= skillRequiredSlotCount)
                    {
                        Char.AddEquippedCombatSkill(context, skill);
                        actualSkills.Add(skill);
                    }
                }
            }
            __instance.SetDefenceSkillList(actualSkills, context); //actually set it inside combat
        }

        public static void ReplaceAttackSkillList(CombatCharacter __instance, DataContext context, List<short> newskillList)
        {
            int id = __instance.GetId();
            GameData.Domains.Character.Character Char = __instance.GetCharacter();
            LearnSkillList(__instance, context, newskillList);
            List<short> attackSkills = __instance.GetAttackSkillList();
            RemoveEquippedSkills(Char, context, attackSkills);
            List<short> actualSkills = new List<short>();
            foreach (short skill in newskillList)
            {
                if (Config.CombatSkill.Instance[skill] != null)
                {
                    sbyte equiptype = Config.CombatSkill.Instance[skill].EquipType;
                    int availableSlotCount = (int)Char.GetCombatSkillSlotCountWithGeneric(equiptype) - Char.GetCombatSkillTypeRequireGrid(equiptype);
                    sbyte skillRequiredSlotCount = Char.GetCombatSkillGridCost(skill);
                    if (availableSlotCount >= skillRequiredSlotCount)
                    {
                        Char.AddEquippedCombatSkill(context, skill);
                        actualSkills.Add(skill);
                    }
                }
            }
            __instance.SetAttackSkillList(actualSkills, context); //actually set it inside combat
        }
        public static void LearnSkillList(CombatCharacter __instance, DataContext context, List<short> skillList)
        {
            ushort readingState = 1;
            ushort activationState = 1;
            int id = __instance.GetId();
            List<short> learnedCombatSkills = __instance.GetCharacter().GetLearnedCombatSkills();
            for (int i = 0; i < skillList.Count; i++)
            {
                if (!learnedCombatSkills.Contains(skillList[i]))
                {
                    short num = skillList[i];
                    for (byte b = 1; b <= 5; b += 1)
                    {
                        byte pageInternalIndex = CombatSkillStateHelper.GetPageInternalIndex(2, 0, b);
                        readingState = CombatSkillStateHelper.SetPageRead(readingState, pageInternalIndex);
                        activationState = CombatSkillStateHelper.SetPageActive(activationState, pageInternalIndex);
                    }
                    GameData.Domains.CombatSkill.CombatSkill combatSkill = DomainManager.CombatSkill.CreateCombatSkill(id, num, 32767);
                    combatSkill.SetActivationState(activationState, context);
                    learnedCombatSkills.Add(num);
                    DomainManager.Taiwu.RegisterCombatSkill(context, combatSkill);
                }
            }
            __instance.GetCharacter().SetLearnedCombatSkills(learnedCombatSkills, context);
        }
        public static void ApplySpecialEffect(SpecialEffectDomain __instance, DataContext context, CombatSkillKey skillKey, Type specialEffectType, sbyte effectActiveType)
        {
            SpecialEffectBase specialEffectBase = (SpecialEffectBase)Activator.CreateInstance(specialEffectType, new object[]
            {
                skillKey
            });
            __instance.Add(context, specialEffectBase);
            GameData.Domains.CombatSkill.CombatSkill skill = DomainManager.CombatSkill.GetElement_CombatSkills(skillKey);
            bool flag5 = effectActiveType == 3 || effectActiveType == 2 || effectActiveType == 1;
            if (flag5)
            {
                skill.SetSpecialEffectId(specialEffectBase.Id, context);
            }
        }
        public static T GetPrivateField<T>(object instance, string fieldName)
        {
            if (instance == null) throw new ArgumentNullException(nameof(instance));
            if (string.IsNullOrEmpty(fieldName)) throw new ArgumentNullException(nameof(fieldName));

            // Use AccessTools to get the field
            return AccessTools.FieldRefAccess<T>(instance.GetType(), fieldName)(instance);
        }
        public static void SetPrivateField<T>(object instance, string fieldName, T newValue)
        {
            if (instance == null) throw new ArgumentNullException(nameof(instance));
            if (string.IsNullOrEmpty(fieldName)) throw new ArgumentNullException(nameof(fieldName));

            Type type = instance.GetType();
            FieldInfo field = null;

            while (type != null)
            {
                field = type.GetField(fieldName,
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

                if (field != null)
                    break;

                type = type.BaseType;
            }

            if (field == null)
                throw new MissingFieldException(instance.GetType().FullName, fieldName);

            field.SetValue(instance, newValue);
        }

        public static T GetPrivateProperty<T>(object instance, string propertyName)
        {
            if (instance == null)
                throw new ArgumentNullException(nameof(instance));

            var type = instance.GetType();

            // Try property first
            var prop = type.GetProperty(
                propertyName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

            if (prop != null)
            {
                return (T)prop.GetValue(instance, null);
            }

            // Fallback: try getter method directly (get_PropertyName)
            var getter = type.GetMethod(
                "get_" + propertyName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

            if (getter != null)
            {
                return (T)getter.Invoke(instance, null);
            }

            throw new MissingMemberException(type.FullName, propertyName);
        }

        public static void SetPrivateProperty<T>(object instance, string propertyName, T value)
        {
            if (instance == null)
                throw new ArgumentNullException(nameof(instance));

            var type = instance.GetType();

            var prop = type.GetProperty(
                propertyName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

            if (prop != null)
            {
                prop.SetValue(instance, value, null);
                return;
            }

            var setter = type.GetMethod(
                "set_" + propertyName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

            if (setter != null)
            {
                setter.Invoke(instance, new object[] { value });
                return;
            }

            throw new MissingMemberException(type.FullName, propertyName);
        }

        public static string GetRealCaller(int skipFrames = 1)
        {
            var stackTrace = new StackTrace(skipFrames, true);
            foreach (var frame in stackTrace.GetFrames())
            {
                MethodBase method = frame.GetMethod();
                if (method == null) continue;

                // Skip Harmony-generated dynamic methods
                if (method.Name.Contains("DMD<")) continue;

                // Skip helper class itself
                if (method.DeclaringType == typeof(Helpers)) continue;

                return $"{method.DeclaringType.FullName}.{method.Name}";
            }

            return "UnknownCaller";
        }

        /// <summary>
        /// Logs a traced call for debugging.
        /// </summary>
        public static void LogCaller(string message = "", int skipFrames = 1)
        {
            string caller = GetRealCaller(skipFrames + 1); // +1 for hero.battleDataBehaviour.battleData method
            //Main.Log.LogInfo($"{message} Called by: {caller}");
        }

        public static object Call(
        object instance,
        string methodName,
        params object[] args)
        {
            if (instance == null)
                throw new ArgumentNullException(nameof(instance));

            Type type = instance.GetType();

            MethodInfo method = AccessTools.Method(type, methodName);

            if (method == null)
                throw new MissingMethodException(type.FullName, methodName);

            return method.Invoke(instance, args);
        }

        public static object CallStatic(
            Type type,
            string methodName,
            params object[] args)
        {
            MethodInfo method = AccessTools.Method(type, methodName);

            if (method == null)
                throw new MissingMethodException(type.FullName, methodName);

            return method.Invoke(null, args);
        }

        public static void DumpSprite(Sprite sprite, string fileName)
        {
            if (sprite == null)
                return;

            Texture2D source = sprite.texture;
            Rect rect = sprite.rect;

            Texture2D readableTex;

            // If texture is readable we can use it directly
            if (source.isReadable)
            {
                readableTex = source;
            }
            else
            {
                RenderTexture rt = RenderTexture.GetTemporary(
                    source.width,
                    source.height,
                    0,
                    RenderTextureFormat.Default,
                    RenderTextureReadWrite.sRGB
                );

                Graphics.Blit(source, rt);

                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = rt;

                readableTex = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
                readableTex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                readableTex.Apply();

                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
            }

            // Crop sprite from atlas
            Texture2D tex = new Texture2D((int)rect.width, (int)rect.height, TextureFormat.RGBA32, false, false);

            Color[] pixels = readableTex.GetPixels(
                (int)rect.x,
                (int)rect.y,
                (int)rect.width,
                (int)rect.height
            );

            tex.SetPixels(pixels);
            tex.Apply();

            byte[] png = tex.EncodeToPNG();


            string dumpDir = System.IO.Path.Combine(BossPlugin.pluginDir, "Image", "Dump");

            Directory.CreateDirectory(dumpDir);

            string path = System.IO.Path.Combine(dumpDir, fileName + ".png");

            File.WriteAllBytes(path, png);
        }

        public static Dictionary<string, Sprite> LoadReplacementSprites()
        {
            Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
            string replaceDir = Path.Combine(BossPlugin.pluginDir, "Image", "Replace");

            if (!Directory.Exists(replaceDir))
                return sprites;

            string[] files = Directory.GetFiles(replaceDir, "*.png");

            foreach (string file in files)
            {
                byte[] data = File.ReadAllBytes(file);

                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                tex.LoadImage(data);

                Sprite sprite = Sprite.Create(
                    tex,
                    new Rect(0, 0, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f),
                    100f
                );

                string key = System.IO.Path.GetFileNameWithoutExtension(file);

                sprites[key] = sprite;
            }

            return sprites;
        }

        public static Dictionary<string, TMP_SpriteAsset> LoadAllSpriteAssets(string folderPath)
        {
            var dict = new Dictionary<string, TMP_SpriteAsset>();

            if (!Directory.Exists(folderPath))
                return dict;

            string[] files = Directory.GetFiles(folderPath, "*.png");

            foreach (string file in files)
            {
                string key = Path.GetFileNameWithoutExtension(file);

                var asset = CreateSpriteAsset(file, key);

                if (asset != null && !dict.ContainsKey(key))
                    dict.Add(key, asset);
            }

            return dict;
        }

        private static TMP_SpriteAsset CreateSpriteAsset(string filePath, string spriteName)
        {
            try
            {
                byte[] fileData = File.ReadAllBytes(filePath);

                Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                texture.LoadImage(fileData);

                // Create TMP Sprite Asset
                TMP_SpriteAsset spriteAsset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
                spriteAsset.spriteSheet = texture;

                // Create sprite
                Sprite sprite = Sprite.Create(
                    texture,
                    new Rect(0, 0, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f)
                );

                // Create glyph
                TMP_SpriteGlyph glyph = new TMP_SpriteGlyph
                {
                    index = 0,
                    sprite = sprite,
                    glyphRect = new GlyphRect(0, 0, texture.width, texture.height),
                    metrics = new GlyphMetrics(
                        texture.width,
                        texture.height,
                        0,
                        texture.height,
                        texture.width
                    ),
                    scale = 1.0f
                };

                // Add glyph (IMPORTANT: use Add, not assignment)
                spriteAsset.spriteGlyphTable.Add(glyph);

                // Create character
                TMP_SpriteCharacter character = new TMP_SpriteCharacter(0, glyph)
                {
                    name = spriteName
                };

                // Add character
                spriteAsset.spriteCharacterTable.Add(character);

                // Finalize
                spriteAsset.UpdateLookupTables();

                return spriteAsset;
            }
            catch
            {
                return null;
            }
        }
    }
}
