using Dk_Utils.Events;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Dk_Utils.StatSystem {

    [System.Serializable]
    public partial class StatsManager : MonoBehaviour {

        public enum StatSource {
            LocalInstance,
            DatabaseByTag,
            DatabaseByID
        }

        [SerializeField] private EventChannelReference channel;
        [SerializeField] private StatSource statSource;

        [SerializeField] private List<ulong> idList;
        [SerializeField] private string[] tags;
        [SerializeField] private List<Stat> stats;
        
        internal StatFormulaEvaluator evaluator;

        public List<Stat> Stats {
            get => stats;
            private set => stats = value;
        }

        public string UniqueID { get; private set; }
        private Dictionary<string, Stat> statsDictionary = new Dictionary<string, Stat>();
        private EventServiceProviderParameters statsServiceParams;

        //[AutoStaticsCleanup]
        //private readonly static Dictionary<StatsManager, object> initialStats = new();
        private bool isInitialized = false;

        private void Awake() {
            evaluator = new StatFormulaEvaluator(this);
            //initialStats[this] = CaptureState();
        }

        private void Initialize() {
            InitializeStats();
            InitializeStatsService();
        }

        private void InitializeStatsService() {
            channel.Initialize(gameObject);
            channel?.GetChannel().RegisterServiceProvider(GetStatServiceParams());
        }

        private EventServiceProviderParameters GetStatServiceParams() {
            return statsServiceParams ??= new EventServiceProviderParameters {
                Sender = this,
                ServiceType = typeof(Stat),
                Tags = new HashSet<string> { UniqueID },
                Callback = (data) => {
                    if (data is string statName) {
                        return GetStat(statName);
                    }
                    return null;
                }
            };
        }

        private void InitializeStats() {
            GetStats();

            foreach (Stat stat in stats) {
                statsDictionary.Add(stat.Name, stat);
                stat.InitializeStat(evaluator);
            }
        }

        private void GetStats() {
            if(statSource == StatSource.LocalInstance) {
                return;
            }

            stats.Clear();

            if(statSource == StatSource.DatabaseByTag) {
                stats = StatsDatabase.GetStatsByAllTags(tags);
            } else if(statSource == StatSource.DatabaseByID) {
                stats = StatsDatabase.GetStatsWithID(idList);
            }
        }

        private void OnEnable() {
            //if (initialStats.TryGetValue(this, out var data)) {
            //    RestoreState(data);
            //}

            Initialize();
        }

        private void OnDisable() {
            DisposeStats();
            DisposeStatService();
        }

        private void DisposeStatService() {
            channel?.GetChannel()?.UnregisterServiceProvider(GetStatServiceParams());
        }

        private void DisposeStats() {
            foreach (var stat in stats) {
                stat.Dispose();
            }
            statsDictionary.Clear();
        }

        public Stat GetStat(string statName) {
            if (statsDictionary.TryGetValue(statName, out Stat stat)) {
                return stat;
            }
            Debug.LogWarning($"Stat '{statName}' not found in StatsManager.");
            return null;
        }

        public bool TryGetStat(string statName, out Stat stat) {
            return statsDictionary.TryGetValue(statName, out stat);
        }

        public void SetStatData(string name, StatConfig value) {
            if (statsDictionary.TryGetValue(name, out Stat stat)) {
                stat.ApplyConfig(value);
            }
            else {
                Debug.LogWarning($"Stat '{name}' not found in StatsManager: {this.name}");
            }
        }

        private List<StatConfig> GetAllData() {
            return stats.Select((x) => x.GetStatConfig()).ToList();
        }


        public void ApplyEffect(params Modifier[] modifiers) {
            foreach (var modifier in modifiers) {
                if (statsDictionary.TryGetValue(modifier.statsName, out Stat stat)) {
                    if(modifier is ValueProcessor && !stat.IsDynamic()) {
                        Debug.LogWarning("Value processor should be used on Dynamic Stat");
                        return;
                    }
                    stat.AddModifier(modifier);
                }
                else {
                    Debug.LogWarning($"Stat {modifier.statsName} not found in StatsManager: {this.name}");
                }
            }
        }

        public void ApplyEffect(params StatModifier[] modifiers) {
            foreach (var modifier in modifiers) {
                if (statsDictionary.TryGetValue(modifier.statsName, out Stat stat)) {
                    stat.AddModifier(modifier);
                }
                else {
                    Debug.LogWarning($"Stat {modifier.statsName} not found in StatsManager: {this.name}");
                }
            }
        }

        public void ApplyEffect(params ValueProcessor[] modifiers) {
            foreach (var modifier in modifiers) {
                if (statsDictionary.TryGetValue(modifier.statsName, out Stat stat)) {
                    if (!stat.IsDynamic()) {
                        Debug.LogWarning("Value processor should be used on Dynamic Stat");
                    }

                    stat.AddModifier(modifier);
                }
                else {
                    Debug.LogWarning($"Stat {modifier.statsName} not found in StatsManager: {this.name}");
                }
            }
        }

        public void RemoveEffect(params Modifier[] modifiers) {
            foreach (var modifier in modifiers) {
                if (statsDictionary.TryGetValue(modifier.statsName, out Stat stat)) {
                    if(modifier is ValueProcessor && !stat.IsDynamic()) {
                        continue;
                    }

                    stat.RemoveModifier(modifier);
                }
                else {
                    Debug.LogWarning($"Stat {name} not found in {GetType().Name}");
                }
            }
        }

        public float GetValue(string statName) {
            if (statsDictionary.TryGetValue(statName, out Stat stat)) {
                return stat.currentValue;
            }

            Debug.Log($"{statName} not found!");
            return 0f;
        }

        public float Evaluate(string formula) {
            return evaluator.Evaluate(formula);
        }

        public bool ResolveStateReference(StatReference reference) {
            if (TryGetStat(reference.name, out var stat)) {
                reference.SetStat(stat);
                return true;
            }
            return false;
        }
    }
}