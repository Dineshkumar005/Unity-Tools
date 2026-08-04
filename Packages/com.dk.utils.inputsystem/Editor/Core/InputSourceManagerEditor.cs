//using UnityEditor;
//using UnityEngine;

//namespace Dk_Utils.Inputs.Editor
//{
//    [CustomEditor(typeof(InputSourceManager))]
//    public class InputSourceManagerEditor : UnityEditor.Editor
//    {
//        private SerializedProperty actionMapContainerProperty;


//        private void OnEnable() {
//            actionMapContainerProperty = serializedObject.FindProperty("actionMapContainer");
//        }
//        public override void OnInspectorGUI() {
//            InputSourceManager inputSource = (InputSourceManager)target;
//            serializedObject.Update();

//            SerializedProperty iterator = serializedObject.GetIterator();
//            bool enterChildren = true;

//            while (iterator.NextVisible(enterChildren)) {
//                enterChildren = false;

//                GUI.enabled = true;

//                if (iterator.name == "m_Script") {
//                    GUI.enabled = false;
//                }

//                if (iterator.name == "actionMapContainer") {
//                    DrawActionMapContainer(iterator);
//                    continue;
//                }

//                EditorGUILayout.PropertyField(iterator, true);
//            }


//            EditorGUI.BeginDisabledGroup(inputSource.inputActions == null);
//            if (GUILayout.Button("Refresh")) {
//                inputSource.Refresh();
//            }

//            if (GUILayout.Button("Reset")) {
//                inputSource.Reset();
//            }
//            EditorGUI.EndDisabledGroup();
//            serializedObject.ApplyModifiedProperties();
//        }

//        private void DrawActionMapContainer(SerializedProperty iterator) {
//            if (iterator.isExpanded = EditorGUILayout.Foldout(iterator.isExpanded, iterator.displayName, true)){
//                foreach (SerializedProperty actionMap in iterator) {
//                    EditorGUILayout.PropertyField(actionMap);
//                }
//            }
//            EditorGUILayout.Space(5);
//        }
//    }
//}