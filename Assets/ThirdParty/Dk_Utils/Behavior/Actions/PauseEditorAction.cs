using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;
using UnityEditor;

namespace Dk_Utils.Behavior.Actions {

    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Pause Editor", story: "Pause Editors", category: "Action", id: "b35f1135a74c8730517e234a5729b98d")]
    public partial class PauseEditorAction : Action {

        protected override Status OnStart() {
#if UNITY_EDITOR
            if (EditorApplication.isPlaying) {
                EditorApplication.isPaused = true;
            }
#endif
            return Status.Success;
        }
    }
}
