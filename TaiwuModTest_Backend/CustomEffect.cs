using Config;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TaiwuModTest_Backend
{
    public class CustomEffect
    {
        public string ClassName;
        public Dictionary<short, Type> Effects;

        public CustomEffect(string className)
        {
            this.ClassName = className;
            this.Effects = new Dictionary<short, Type>();
        }

        public CustomEffect(string className, List<Type> effects)
        {
            this.ClassName = className;
            this.Effects = new Dictionary<short, Type>();
            foreach (Type effect in effects)
            {
                AddEffect(effect);
            }
        }

        public void AddEffect(Type className)
        {
            if (className == null) return;
            string name = className.Name;
            short templateId = -1;
            foreach (SpecialEffectItem effect in Config.SpecialEffect.Instance)
            {
                if (string.IsNullOrEmpty(effect.ClassName)) continue;

                // Vanilla entries are namespaced ("CombatSkill.XiangShu.Defense.JiuBao"),
                // mod entries may be bare. Compare the last segment only.
                string configName = effect.ClassName;
                int dot = configName.LastIndexOf('.');
                if (dot >= 0) configName = configName.Substring(dot + 1);

                if (configName == name)
                {
                    templateId = effect.TemplateId;
                    break;
                }
            }
            if (templateId != -1 && !this.Effects.ContainsKey(templateId))
                this.Effects.Add(templateId, className);
            else if (templateId == -1)
                Logging.FileLogger.Error($"CustomEffect: no SpecialEffect template found for {name}");
        }

    }
}
