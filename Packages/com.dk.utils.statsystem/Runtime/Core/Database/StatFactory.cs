
using System;
using System.Collections.Generic;

namespace Dk_Utils.StatSystem {
    public class StatFactory {
      
        //private static readonly StatFactory instance = new();

        //private readonly Dictionary<Type, Func<IModifierData, Modifier>> modifiersRegistry = new();

        public static Stat GetStat(StatConfig config) {
            var stat = StatsDatabase.GetStat(config.id);
            stat.ApplyConfig(config);
            return stat;
        }

        public static Stat GetStat(StatData data) {
            var stat = StatsDatabase.GetStat(data.id);
            stat.ApplyStatData(data);
            return stat;
        }

        //public static void RegisterModifierFactory<T>(Func<IModifierData, Modifier> factory) where T : Modifier {
        //    instance.modifiersRegistry[typeof(T)] = factory;
        //}

        public static Modifier GetModifier(IModifierData data) {
            var modifier = StatsDatabase.GetModifier(data.GetID());
            modifier.ApplyData(data);
            return modifier;
        }
    }
}
