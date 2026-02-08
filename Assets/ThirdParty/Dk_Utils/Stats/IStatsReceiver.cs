using UnityEngine;
using System.Collections.Generic;

namespace Dk_Utils.Stats
{
    public interface IStatsReceiver
    {
        public List<string> GetRequestedStats();
        public void SetStat(string name, Stat value);
    }
}