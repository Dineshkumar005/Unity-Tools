using Dk_Utils.Editor;
using Dk_Utils.SceneManagement;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Dk_Utils.SceneManagement.Editor {

    [CustomPropertyDrawer(typeof(BaseScene), true)]
    internal class BaseScenePropertyDrawer : PropertyDrawer {
        public override VisualElement CreatePropertyGUI(SerializedProperty property) {
            var root = new Foldout();
            root.text = property.displayName;
            root.BindProperty(property);

            var sceneAssetProp = property.FindPropertyRelative("sceneAsset");
            var guidProp = property.FindPropertyRelative("guid");

            var field = new PropertyField(sceneAssetProp);

            void UpdateGUID(SerializedObject serializedObject) {
                var obj = sceneAssetProp.objectReferenceValue;
                if (obj != null) {
                    guidProp.stringValue = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(obj));
                    guidProp.serializedObject.ApplyModifiedProperties();
                    return;
                }

                guidProp.stringValue = string.Empty;
            }

            field.AddTracker(sceneAssetProp.serializedObject, UpdateGUID);

            root.Add(field);

            root.DrawPropertyDrawersExcept(property, "sceneAsset");

            UpdateGUID(property.serializedObject);
            return root;
        }
    }
}
