#if HAS_SAVE_SYSTEM

using Dk_Utils.Events;
using Dk_Utils.Saves;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Dk_Utils.StatSystem {

    public partial class StatsManager : ISaveable {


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


        public object CaptureState() {
            return GetAllData();
        }

        public void RestoreState(object state) {
            if (state is List<StatConfig> statDataList) {
                foreach (var statData in statDataList) {
                    var stat = GetStat(statData.name);
                    if (stat != null) {
                        stat.ApplyConfig(statData);
                    }
                }
            }
        }
    }
}

#endif