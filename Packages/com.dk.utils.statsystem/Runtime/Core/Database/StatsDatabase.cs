using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.StatSystem {

    [CreateAssetMenu(fileName = "Stats Database", menuName = "Dk_Utils/Stats/Stats Database")]
    public class StatsDatabase : ScriptableObject {

        private static StatsDatabase _instance;
        private static StatsDatabase instance {
            get {
                if (_instance == null) {
                    Initialize();
                }
                return _instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Initialize() {
            if (CreateStaticInstance())
                instance.BuildDatabase();
        }

        private static bool CreateStaticInstance() {
            if (_instance == null) {
                _instance = Resources.Load<StatsDatabase>("Stats/Stats Database");
                if (_instance == null) {
                    Debug.LogError("StatsDatabase not found. Please ensure the asset 'Stats/Stats Database' exists at Resources folder");
                }
            }
            return _instance != null;
        }

        #region fields

        public List<StatsList> statLists = new List<StatsList>();

        private List<StatsList> runtimeInstances = new();
        private Dictionary<ulong, List<Stat>> statMap = new();
        private Dictionary<ulong, List<Modifier>> modifierMap = new();

        #endregion

        #region DB build

        private void BuildDatabase() {
#if UNITY_EDITOR
            runtimeInstances.Clear();
            
            statMap.Clear();

            modifierMap.Clear();
#endif
            foreach(var statList in statLists) {
                runtimeInstances.Add(Instantiate(statList));
                AddStats(statList);
                AddModifiers(statList);
            }
        }

        private void AddStats(StatsList statsList) {

            foreach (var stat in statsList.stats) {
                if(statMap.TryGetValue(stat.ID, out var stats)) {
                    if (statsList.isOverride) {
                        stats.Insert(0, stat);
                    }
                }
                else {
                    statMap[stat.ID] = new List<Stat>() { stat };
                }
            }
        }

        private void AddModifiers(StatsList statsList) {
            foreach (var modifier in statsList.statModifiers) {
                if (modifierMap.TryGetValue(modifier.ID, out var modifiers)) {
                    if (statsList.isOverride) {
                        modifiers.Insert(0, modifier);
                    }
                }
                else {
                    modifierMap[modifier.ID] = new List<Modifier>() { modifier };
                }
            }

            foreach (var modifier in statsList.valueProcessors) {
                if (modifierMap.TryGetValue(modifier.ID, out var modifiers)) {
                    if (statsList.isOverride) {
                        modifiers.Insert(0, modifier);
                    }
                }
                else {
                    modifierMap[modifier.ID] = new List<Modifier>() { modifier };
                }
            }
        }

        #endregion

        public static Stat GetStat(ulong id) {
            if(instance.statMap.TryGetValue(id, out var statsList)) {
                if(statsList.Count > 0) {
                    return statsList[0]?.Clone();
                }
            }

            return null;
        }

        public static IModifierData GetDataInstance(ulong id) {
            return GetModifier(id)?.GetEmptyData();
        }

        public static IModifierData GetModifierData(ulong id) {
            return GetModifier(id)?.GetModifierData();
        }

        public static Modifier GetModifier(ulong id) {
            if (instance.modifierMap.TryGetValue(id, out var modifiersList)) {
                if (modifiersList.Count > 0) {
                    return modifiersList[0]?.Clone();
                }
            }

            return null;
        }

        public static List<Stat> GetStatsWithID(List<ulong> idList) {
            var stats = new List<Stat>();
            foreach (ulong id in idList) {
                var stat = GetStat(id);
                if (stat != null) {
                    stats.Add(stat);
                }
            }

            return stats;
        }

        #region tag filtering


        public static List<Stat> GetStatsByAnyTag(params string[] tags) {
            var results = new List<Stat>();

            foreach (var stats in instance.statMap) {
                foreach (var stat in stats.Value) {
                    if (stat.HasAnyTag(tags)) {
                        results.Add(stat);
                        break;
                    }
                }
            }

            return results;
        }

        public static List<Stat> GetStatsByAllTags(params string[] tags) {
            var results = new List<Stat>();
            foreach (var stats in instance.statMap) {
                foreach (var stat in stats.Value) {
                    if (stat.HasAllTags(tags)) {
                        results.Add(stat);
                        break;
                    }
                }
            }
            return results;
        }

        public static List<Modifier> GetModifiersByAnyTag(params string[] tags) {
            var results = new List<Modifier>();

            foreach (var modifiers in instance.modifierMap) {
                foreach(var modifier in modifiers.Value) {
                    if (modifier.HasAnyTag(tags)) {
                        results.Add(modifier);
                    }
                }
            }
            return results;
        }

        public static List<Modifier> GetModifiersByAllTags(params string[] tags) {
            var results = new List<Modifier>();
            foreach (var modifiers in instance.modifierMap) {
                foreach (var modifier in modifiers.Value) {
                    if (modifier.HasAllTags(tags)) {
                        results.Add(modifier);
                    }
                }
            }
            return results;
        }

        #endregion
    }
}
