using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using Dk_Utils.Events;
using System;
using Dk_Utils.SaveSystem;

namespace Dk_Utils.Stats
{
    public class StatsManager : MonoBehaviour, ISaveable
    {
        [SerializeField] private EventChannelReference channel;
        [SerializeField] private List<Stat> stats = new List<Stat>();

        public List<Stat> Stats {
            get => stats;
            private set => stats = value;
        }

        public string UniqueID { get; private set; }


        private Dictionary<string, Stat> statsDictionary = new Dictionary<string, Stat>();

        private void Awake() {
            foreach(Stat stat in stats) {
                statsDictionary.Add(stat.name, stat);
                stat.Initialize();
            }

            IStatsReceiver[] statsReceivers = GetComponents<IStatsReceiver>();
            foreach (IStatsReceiver statsReceiver in statsReceivers) {
                foreach(string statName in statsReceiver.GetRequestedStats()) {
                    if(statsDictionary.TryGetValue(statName, out Stat stat)) {
                        statsReceiver.SetStat(statName, stat);
                    }
                }
            }

            channel.Initialize(gameObject);

            channel?.GetChannel().RegisterServiceProvider(new EventServiceProviderParameters {
                Sender = this,
                ServiceType = typeof(Stat),
                Callback = (data) => {
                    if(data is string statName) {
                        return GetStat(statName);
                    }
                    return null;
                }
            });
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

        public List<StatData> GetAllData() {
            return stats.Select((x) => x.GetStatData()).ToList();
        }

        public void ApplyEffect(StatModifier modifier) {
            if (statsDictionary.TryGetValue(modifier.statsName, out Stat stat)) {
                stat.AddStatModifier(modifier);
            }
            else {
                Debug.LogWarning($"Stat {modifier.statsName} not found in StatsManager: {this.name}");
            }
        }

        public void RemoveEffect(StatModifier modifier) {
            if (statsDictionary.TryGetValue(modifier.statsName, out Stat stat)) {
                stat.RemoveStatModifier(modifier);
            }
            else {
                Debug.LogWarning($"Stat {name} not found in {GetType().Name}");
            }
        }

        public object CaptureState() {
            return stats;
        }

        public void RestoreState(object state) {
            if (state is List<Stat> savedStats) {
                foreach (Stat savedStat in savedStats) {
                    var stat = GetStat(savedStat.name);
                    if (stat != null) {
                       
                        foreach(var modifier in savedStat.StatModifiers) {
                            stat.AddStatModifier(modifier);
                        }

                        if (stat.IsDynamic()) {
                            stat.currentValue = savedStat.currentValue;
                        }
                        else {
                            stat.RemoveAllStatsModifiers();
                        }
                    }
                }
            }
        }

        public bool ResolveStateReference(StatReference reference) {
            if(TryGetStat(reference.name, out var stat)) {
                reference.SetStat(stat);
                return true;
            }
            return false;
        }
    }
}