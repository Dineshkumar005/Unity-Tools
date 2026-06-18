using System;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Dk_Utils.Events.Editor {

    [CustomPropertyDrawer(typeof(EventChannelReference))]
    public class EventChannelReferencePropertyDrawer : PropertyDrawer{
        public override VisualElement CreatePropertyGUI(SerializedProperty property) {
            Foldout baseElement = new Foldout();
            baseElement.BindProperty(property);
            baseElement.text = property.displayName;

            var initModeProp = property.FindPropertyRelative("initializeMode");
            PropertyField initModeField = new PropertyField();
            initModeField.BindProperty(initModeProp);
            baseElement.Add(initModeField);

            var channelProp = property.FindPropertyRelative("channel");
            PropertyField channelField = new PropertyField();
            channelField.BindProperty(channelProp);
            channelField.name = channelProp.displayName;
            baseElement.Add(channelField);

            var visibleInRegProp = property.FindPropertyRelative("visibleInRegistry");
            Toggle visibleInRegField = new Toggle(visibleInRegProp.displayName);
            visibleInRegField.BindProperty(visibleInRegProp);
            baseElement.Add(visibleInRegField);

            var availLocalProp = property.FindPropertyRelative("availableLocal");
            Toggle availLocalField = new Toggle(availLocalProp.displayName);
            availLocalField.BindProperty(availLocalProp);
            baseElement.Add(availLocalField);

            var channelNameProp = property.FindPropertyRelative("channelName");
            PropertyField channelNameField = new PropertyField();
            channelNameField.BindProperty(channelNameProp);
            channelNameField.name = channelNameProp.displayName;
            baseElement.Add(channelNameField);

            Action<EventChannelReference.InitializeMode> ToggleMode = (mode) => {
                switch (mode) {
                    case EventChannelReference.InitializeMode.Reference:
                        channelField.style.display = DisplayStyle.Flex;
                        channelNameField.style.display = DisplayStyle.None;
                        visibleInRegField.style.display = DisplayStyle.None;
                        availLocalField.style.display = DisplayStyle.None;
                        break;
                    case EventChannelReference.InitializeMode.Registry:
                        channelField.style.display = DisplayStyle.None;
                        channelNameField.style.display = DisplayStyle.Flex;
                        visibleInRegField.style.display = DisplayStyle.None;
                        availLocalField.style.display = DisplayStyle.None;
                        break;
                    case EventChannelReference.InitializeMode.Local:
                        channelField.style.display = DisplayStyle.None;
                        channelNameField.style.display = DisplayStyle.Flex;
                        visibleInRegField.style.display = DisplayStyle.None;
                        availLocalField.style.display = DisplayStyle.None;
                        break;
                    case EventChannelReference.InitializeMode.Create:
                        channelField.style.display = DisplayStyle.None;
                        channelNameField.style.display = DisplayStyle.Flex;
                        visibleInRegField.style.display = DisplayStyle.Flex;
                        availLocalField.style.display = DisplayStyle.Flex;
                        break;
                }
            };

            initModeField.RegisterValueChangeCallback(
                (e) => {
                    ToggleMode((EventChannelReference.InitializeMode) initModeProp.enumValueIndex);
                });

            ToggleMode((EventChannelReference.InitializeMode)initModeProp.enumValueIndex);
            return baseElement;
        }
    }
}
