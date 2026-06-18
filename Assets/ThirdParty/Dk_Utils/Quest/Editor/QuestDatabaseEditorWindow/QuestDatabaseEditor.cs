using UnityEditor;
using UnityEngine;

namespace Dk_Utils.Quests.Editor {

    [CustomEditor(typeof(QuestDatabase))]
    internal class QuestDatabaseEditor : UnityEditor.Editor {
        public override void OnInspectorGUI() {
            QuestDatabase itemRegistry = (QuestDatabase)target;
            if (itemRegistry == null) {
                return;
            }
            if (GUILayout.Button("Open Quest Database Editor")) {
                QuestDatabaseEditorWindow.ShowWindow(itemRegistry);
            }
            EditorGUILayout.Space(10);

            using (new EditorGUI.DisabledScope(true)) {
                DrawDefaultInspector();
            }
        }
    }
}
