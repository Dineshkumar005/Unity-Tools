using Dk_Utils.StateMachine;
using UnityEditor;
using UnityEngine;

namespace Dk_Utils.StateMachine.Editor {

    [CustomEditor(typeof(StateMachineDefinition))]
    public class StateMachineEditor : UnityEditor.Editor {
        public override void OnInspectorGUI() {
            if (GUILayout.Button("Open")) {
                StateMachineEditorWindow.Open(target as StateMachineDefinition);
            }
        }
    }
}