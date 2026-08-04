using Dk_Utils.StatSystem;
using System;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;


namespace Dk_Utils.StatSystem.Editor {
    [CustomPropertyDrawer(typeof(StatReference))]
    internal class StatReferencePropertyDrawer : PropertyDrawer {
        public override VisualElement CreatePropertyGUI(SerializedProperty property) {
            Foldout baseElement = new Foldout();
            baseElement.BindProperty(property);
            baseElement.text = property.displayName;

            var initModeProp = property.FindPropertyRelative("initializeMode");
            PropertyField initModeField = new PropertyField();
            initModeField.BindProperty(initModeProp);
            baseElement.Add(initModeField);

            var statNameProp = property.FindPropertyRelative("name");
            PropertyField statNameField = new PropertyField();
            statNameField.BindProperty(statNameProp);
            baseElement.Add(statNameField);

            var channelProp = property.FindPropertyRelative("channel");
            PropertyField channelField = new PropertyField();
            channelField.BindProperty(channelProp);
            baseElement.Add(channelField);


            Action<StatReference.InitializeMode> ToggleMode = (mode) => {
                switch (mode) {
                    case StatReference.InitializeMode.Direct:
                        channelField.style.display = DisplayStyle.None;
                        break;
                    case StatReference.InitializeMode.EventChannel:
                        channelField.style.display = DisplayStyle.Flex;
                        break;
                }
            };

            Action<bool> UpdateLabel = (expanded) => {
                baseElement.text = $"{property.displayName} ";
                if (!expanded) {
                    baseElement.text += $"({statNameProp.stringValue})";
                }
            };

            baseElement.RegisterValueChangedCallback(
                (e) => UpdateLabel(e.newValue)
            );


            initModeField.RegisterValueChangeCallback(
                (e) => {
                    ToggleMode((StatReference.InitializeMode)initModeProp.enumValueIndex);
                });

            ToggleMode((StatReference.InitializeMode)initModeProp.enumValueIndex);
            UpdateLabel(baseElement.value);
            return baseElement;
        }
    }
}
