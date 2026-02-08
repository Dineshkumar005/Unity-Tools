using System;
using UnityEngine;

namespace Dk_Utils.SaveSystem {
    public interface ISaveable {
        string UniqueID { get; }
        object CaptureState();
        void RestoreState(object state);
    }
}