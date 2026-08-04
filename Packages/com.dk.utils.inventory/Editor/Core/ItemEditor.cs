using Dk_Utils.Inventory;
using UnityEditor;
using UnityEngine;

namespace Dk_Utils.Editor.Inventory {
    [CustomEditor(typeof(Item), true)]
    public class ItemEditor : UnityEditor.Editor {
        public override void OnInspectorGUI() {
            EditorGUI.BeginChangeCheck();
            serializedObject.UpdateIfRequiredOrScript();
            SerializedProperty iterator = serializedObject.GetIterator();
            bool enterChildren = true;
            GUI.enabled = false;
            while (iterator.NextVisible(enterChildren)) {
                EditorGUILayout.PropertyField(iterator, true);
                enterChildren = false;
            }
            GUI.enabled = true;

            serializedObject.ApplyModifiedProperties();

            EditorGUI.EndChangeCheck();
        }
    }
}
