using Dk_Utils.Editor;
using System.Collections.Generic;
using Dk_Utils.Extensions;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Dk_Utils.Events.Editor {

    [CustomPropertyDrawer(typeof(EventChannelReference))]
    public class EventChannelReferencePropertyDrawer : PropertyDrawer {
        private readonly Dictionary<EventChannelReference.InitializeMode, string> icons = new()
 {
           { EventChannelReference.InitializeMode.Create,   "d_CreateAddNew" },
           { EventChannelReference.InitializeMode.Local,    "d_Folder Icon" },
           { EventChannelReference.InitializeMode.Registry, "d_Package Manager" },
           { EventChannelReference.InitializeMode.Reference,"d_FilterByType" }
       };

        public override VisualElement CreatePropertyGUI(SerializedProperty property) {
            var foldout = new CustomFoldout(property.displayName);
            var initModeProp = property.FindPropertyRelative("initializeMode");

            ObjectField channelField = null;
            TextField channelNameField = null;
            Button modeSelectBtn = null;

            void UpdateVisualState(EventChannelReference.InitializeMode mode) {
                if (mode == EventChannelReference.InitializeMode.Create) {
                    foldout.ShowToggle();
                }
                else {
                    foldout.HideToggle();
                }

                if (mode == EventChannelReference.InitializeMode.Reference) {
                    channelField?.Show();
                    channelNameField?.Hide();
                }
                else {
                    channelField?.Hide();
                    channelNameField?.Show();
                }

                if (modeSelectBtn != null && icons.TryGetValue(mode, out string iconName)) {
                    modeSelectBtn.SetEditorIconBG(iconName);
                }
            }


            void SetMode(EventChannelReference.InitializeMode mode) {
                var currentMode = (EventChannelReference.InitializeMode)initModeProp.intValue;

                if (mode == EventChannelReference.InitializeMode.Create) {
                    if (mode != currentMode) {
                        foldout.value = true;
                    }
                }
                else if (currentMode == EventChannelReference.InitializeMode.Create) {
                    foldout.value = false;
                }

                initModeProp.serializedObject.Update();
                initModeProp.enumValueIndex = (int)mode;
                initModeProp.serializedObject.ApplyModifiedProperties();
            }

            VisualElement MakeHeader() {
                var header = new VisualElement();
                header.style.flexGrow = 1;
                header.style.flexDirection = FlexDirection.Row;
                header.style.alignItems = Align.Center;

                var label = new Label(property.displayName);
                label.name = "Title";
                label.style.flexGrow = 1;
                label.style.flexShrink = 1;
                label.style.minWidth = 60;
                label.style.paddingLeft = 2;
                header.Add(label);

                var channelProp = property.FindPropertyRelative("channel");
                channelField = new ObjectField();
                channelField.objectType = typeof(EventChannel);
                channelField.BindProperty(channelProp);
                channelField.name = channelProp.displayName;
                channelField.style.flexGrow = 1;
                channelField.style.flexShrink = 1;
                channelField.style.marginRight = 4;
                channelField.label = "";
                channelField.Hide();

                header.Add(channelField);

                var channelNameProp = property.FindPropertyRelative("channelName");
                channelNameField = new TextField();
                channelNameField.BindProperty(channelNameProp);
                channelNameField.style.flexGrow = 1;
                channelNameField.style.flexShrink = 1;
                channelNameField.style.marginRight = 4;
                channelNameField.label = "";
                channelNameField.Hide();

                header.Add(channelNameField);

                modeSelectBtn = Dk_Utils.Editor.VisualElementExtensions.CreateButton("InitializeModeSelectButton");
                modeSelectBtn.text = "";
                header.Add(modeSelectBtn);

                modeSelectBtn.AddTracker(initModeProp, prop => {
                    UpdateVisualState((EventChannelReference.InitializeMode)prop.intValue);
                });

                modeSelectBtn.RegisterCallback<ClickEvent>(e => {
                    var menu = new GenericDropdownMenu();
                    var mode = (EventChannelReference.InitializeMode)initModeProp.enumValueIndex;

                    menu.AddItem("Create", mode == EventChannelReference.InitializeMode.Create,
                        () => SetMode(EventChannelReference.InitializeMode.Create));

                    menu.AddItem("Local", mode == EventChannelReference.InitializeMode.Local,
                        () => SetMode(EventChannelReference.InitializeMode.Local));

                    menu.AddItem("Registry", mode == EventChannelReference.InitializeMode.Registry,
                        () => SetMode(EventChannelReference.InitializeMode.Registry));

                    menu.AddItem("Reference", mode == EventChannelReference.InitializeMode.Reference,
                        () => SetMode(EventChannelReference.InitializeMode.Reference));

                    menu.DropDown(modeSelectBtn.worldBound, modeSelectBtn, DropdownMenuSizeMode.Auto);
                });


                return header;
            }

            VisualElement GetElement(SerializedProperty targetProperty) {
                switch (targetProperty.name) {
                    case "initializeMode":
                    case "channel":
                    case "channelName":
                        return null;

                    default:
                        return new PropertyField(targetProperty.Copy());
                }
            }

            foldout.MakeHeader = MakeHeader;
            foldout.BindProperty(property);
            foldout.DrawPropertyDrawers(property, GetElement);
            UpdateVisualState((EventChannelReference.InitializeMode)initModeProp.enumValueIndex);
            return foldout;
        }
    }
}