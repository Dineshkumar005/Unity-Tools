using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Dk_Utils.Inputs.Editor {

    [CustomPropertyDrawer(typeof(InputReceiverBase<>))]
    internal class InputReceiverBasePropertyDrawer : PropertyDrawer {
        public override VisualElement CreatePropertyGUI(SerializedProperty property) {
            Foldout baseElement = new Foldout();
            baseElement.BindProperty(property);
            baseElement.text = property.displayName;

            var initModeProp = property.FindPropertyRelative("initializeMode");
            EnumField initModeField = new EnumField(initModeProp.displayName);
            initModeField.BindProperty(initModeProp);
            baseElement.Add(initModeField);

            var actionProp = property.FindPropertyRelative("action");
            PropertyField actionField = new PropertyField();
            actionField.name = actionProp.displayName;
            actionField.BindProperty(actionProp);
            baseElement.Add(actionField);

            var actionNameProp = property.FindPropertyRelative("actionName");
            TextField actionNameField = new TextField(actionNameProp.displayName);
            actionNameField.BindProperty(actionNameProp);
            baseElement.Add(actionNameField);

            var actionMapNameProp = property.FindPropertyRelative("actionMapName");
            TextField actionMapNameField = new TextField(actionMapNameProp.displayName);
            actionMapNameField.BindProperty(actionMapNameProp);
            baseElement.Add(actionMapNameField);

            var channelRefProp = property.FindPropertyRelative("channelReference");
            PropertyField channelRefField = new PropertyField();
            channelRefField.name = channelRefProp.displayName;
            channelRefField.BindProperty(channelRefProp);
            baseElement.Add(channelRefField);


            Action<InputInitializeMode> ToggleMode = (val) => {
                switch (val) {
                    case InputInitializeMode.Action:
                        actionField.style.display = DisplayStyle.Flex;
                        actionNameField.style.display = DisplayStyle.None;
                        actionMapNameField.style.display = DisplayStyle.None;
                        channelRefField.style.display = DisplayStyle.None;
                        break;
                    case InputInitializeMode.EventChannel:
                        actionField.style.display = DisplayStyle.None;
                        actionNameField.style.display = DisplayStyle.Flex;
                        actionMapNameField.style.display = DisplayStyle.Flex;
                        channelRefField.style.display = DisplayStyle.Flex;
                        break;
                    case InputInitializeMode.Local:
                        actionField.style.display = DisplayStyle.None;
                        actionNameField.style.display = DisplayStyle.Flex;
                        actionMapNameField.style.display = DisplayStyle.None;
                        channelRefField.style.display = DisplayStyle.None;
                        break;
                }
            };

            initModeField.RegisterValueChangedCallback(
                (e) => {
                    ToggleMode((InputInitializeMode) initModeProp.enumValueIndex);
                });

            ToggleMode((InputInitializeMode) initModeProp.enumValueIndex);
            return baseElement;
        }
    }
}
