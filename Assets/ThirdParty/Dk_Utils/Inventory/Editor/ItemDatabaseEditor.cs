#if UNITY_EDITOR
using Dk_Utils.Inventory;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;
using Dk_Utils.Inventory.Items;

namespace Dk_Utils.Inventory.Editor
{

    [CustomEditor(typeof(ItemDatabase))]
    public class ItemDatabaseEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI() {
            ItemDatabase itemRegistry = (ItemDatabase)target;
            if (itemRegistry == null) {
                return;
            }
            if (GUILayout.Button("Open Item Database Editor")) {
                ItemDatabaseEditorWindow.ShowWindow(itemRegistry);
            }
            EditorGUILayout.Space(10);

            using (new EditorGUI.DisabledScope(true)) {
                DrawDefaultInspector();
            }
        }
    }
}
#endif