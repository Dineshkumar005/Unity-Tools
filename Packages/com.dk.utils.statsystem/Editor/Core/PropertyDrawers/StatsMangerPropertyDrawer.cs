using Dk_Utils.Editor;
using Dk_Utils.StatSystem;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.StatSystem.Editor {

    [CustomEditor(typeof(StatsManager), true)]
    public class StatsMangerPropertyDrawer : UnityEditor.Editor {
        public override VisualElement CreateInspectorGUI() {
            var root = new VisualElement();

            PropertyField sourceField = null;
            PropertyField statsField = null;
            PropertyField tagsField = null;
            PropertyField idListField = null;

            bool inPlayMode = EditorApplication.isPlaying;

            VisualElement GetElement(SerializedProperty targetProperty) {
                var propertyField = new PropertyField(targetProperty.Copy());
                switch (targetProperty.name) {
                    case "statSource":
                        sourceField = propertyField;
                        break;
                    case "tags":
                        tagsField = propertyField;
                        break;
                    case "idList":
                        idListField = propertyField;
                        break;
                    case "stats":
                        statsField = propertyField;
                        break;

                }
                return propertyField;
            }


            void UpdateModeVisual(SerializedPropertyChangeEvent e) {
                var source = (StatsManager.StatSource)e.changedProperty.enumValueIndex;

                if (!inPlayMode) {
                    statsField.style.display = source == StatsManager.StatSource.LocalInstance ? DisplayStyle.Flex : DisplayStyle.None;
                }

                tagsField.style.display = source == StatsManager.StatSource.DatabaseByTag ? DisplayStyle.Flex : DisplayStyle.None;
                idListField.style.display = source == StatsManager.StatSource.DatabaseByID ? DisplayStyle.Flex : DisplayStyle.None;
            }

            void OnPlayModeStateChanged(PlayModeStateChange obj) {
                if(obj == PlayModeStateChange.EnteredPlayMode) {
                    statsField.Show();

                    sourceField.SetEnabled(false);
                    tagsField.SetEnabled(false);
                    idListField.SetEnabled(false);

                    inPlayMode = true;
                }
                else {
                    if (!sourceField.enabledSelf) sourceField.SetEnabled(true);
                    if (!tagsField.enabledSelf) tagsField.SetEnabled(true);
                    if (!idListField.enabledSelf) idListField.SetEnabled(true);

                    inPlayMode = false;
                }
            }

            root.DrawPropertyDrawers(serializedObject, GetElement);
            sourceField.RegisterValueChangeCallback(UpdateModeVisual);
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            UpdateModeVisual(SerializedPropertyChangeEvent.GetPooled(serializedObject.FindProperty("statSource")));
            return root;
        }


    }
}
