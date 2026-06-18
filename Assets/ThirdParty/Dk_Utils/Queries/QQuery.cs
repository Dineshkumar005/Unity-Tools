using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Dk_Utils.Queries {
    public partial class QQuery {

        private static QQuery _instance;
        private static QQuery instance;

        [OnCodeInitializing]
        private static void Initialize() {
            _instance = new QQuery();
        }
    }
}
