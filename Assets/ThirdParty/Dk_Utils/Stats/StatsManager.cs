using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using Dk_Utils.Events;
using System;
using Dk_Utils.SaveSystem;
using Dk_Utils.Stats;

namespace Dk_Utils.StatSystem {
    public class StatsManager : MonoBehaviour, ISaveable {

        [SerializeField] private EventChannelReference channel;
        [SerializeField] private List<Stat> stats = new List<Stat>();
        private StatFormulaEvaluator evaluator;

        public List<Stat> Stats {
            get => stats;
            private set => stats = value;
        }

        public string UniqueID { get; private set; }
        private Dictionary<string, Stat> statsDictionary = new Dictionary<string, Stat>();

        private readonly static Dictionary<StatsManager, object> initialStats = new();

        private void Awake() {
            evaluator = new StatFormulaEvaluator(this);

            foreach (Stat stat in stats) {
                statsDictionary.Add(stat.name, stat);
                stat.Initialize();
            }

            IStatsReceiver[] statsReceivers = GetComponents<IStatsReceiver>();
            foreach (IStatsReceiver statsReceiver in statsReceivers) {
                foreach (string statName in statsReceiver.GetRequestedStats()) {
                    if (statsDictionary.TryGetValue(statName, out Stat stat)) {
                        statsReceiver.SetStat(statName, stat);
                    }
                }
            }

            channel.Initialize(gameObject);

            channel?.GetChannel().RegisterServiceProvider(new EventServiceProviderParameters {
                Sender = this,
                ServiceType = typeof(Stat),
                Callback = (data) => {
                    if (data is string statName) {
                        return GetStat(statName);
                    }
                    return null;
                }
            });

            initialStats[this] = CaptureState();
        }

        private void OnEnable() {
            if(initialStats.TryGetValue(this, out var data)) {
                RestoreState(data);
            }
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

        public void SetStatData(string name, StatData value) {
            if (statsDictionary.TryGetValue(name, out Stat stat)) {
                stat.ApplyStatData(value);
            }
            else {
                Debug.LogWarning($"Stat '{name}' not found in StatsManager: {this.name}");
            }
        }

        private List<StatData> GetAllData() {
            return stats.Select((x) => x.GetStatData()).ToList();
        }


        public void ApplyEffect(params StatModifier[] modifiers) {
            foreach(var modifier in modifiers) {
                if (statsDictionary.TryGetValue(modifier.statsName, out Stat stat)) {
                    stat.AddModifier(modifier);
                }
                else {
                    Debug.LogWarning($"Stat {modifier.statsName} not found in StatsManager: {this.name}");
                }
            }
        }

        public void ApplyEffect(params ValueProcessor[] modifiers) {
            foreach(var modifier in modifiers) {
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

        public void RemoveEffect(StatModifier modifier) {
            if (statsDictionary.TryGetValue(modifier.statsName, out Stat stat)) {
                stat.RemoveModifier(modifier);
            }
            else {
                Debug.LogWarning($"Stat {name} not found in {GetType().Name}");
            }
        }

        public void RemoveEffect(ValueProcessor modifier) {
            if (statsDictionary.TryGetValue(modifier.statsName, out Stat stat)) {
                if (!stat.IsDynamic()) {
                    return;
                }

                stat.RemoveModifier(modifier);
            }
            else {
                Debug.LogWarning($"Stat {name} not found in {GetType().Name}");
            }
        }

        public object CaptureState() {
            return GetAllData();
        }

        public void RestoreState(object state) {
            if (state is List<StatData> statDataList) {
                foreach (var statData in statDataList) {
                    var stat = GetStat(statData.name);
                    if (stat != null) {
                        stat.ApplyStatData(statData);
                    }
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