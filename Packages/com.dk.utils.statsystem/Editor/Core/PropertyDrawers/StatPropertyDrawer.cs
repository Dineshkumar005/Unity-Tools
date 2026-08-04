using Dk_Utils.Editor;
using Dk_Utils.StatSystem;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using VisualElementExtensions = Dk_Utils.Editor.VisualElementExtensions;

namespace Dk_Utils.StatSystem.Editor {
    [CustomPropertyDrawer(typeof(Stat), true)]
    public class StatPropertyDrawer : PropertyDrawer {
        public override VisualElement CreatePropertyGUI(SerializedProperty property) {
            var root = new VisualElement();


            VisualElement DrawerFactory(SerializedProperty targetProperty) {

                switch (targetProperty.name) {
                    case "id":
                        return GetIDField(targetProperty);
                    case "baseValue":
                        return GetValueField(property, targetProperty);
                    case "formula":
                        return GetFormulaField(property, targetProperty);
                    case "_currentValue":
                        return GetCurrentValueField(property, targetProperty);
                    case "valueProcessors":
                        return GetValueProcessorsField(property, targetProperty);
                    default:
                        return new PropertyField(targetProperty.Copy());
                }
            }

            root.DrawPropertyDrawers(property, DrawerFactory);
            return root;
        }

        private VisualElement GetValueProcessorsField(SerializedProperty statProperty, SerializedProperty targetProperty) {
            var statTypeProperty = statProperty.FindPropertyRelative("statType");
            var container = new VisualElement();
            var field = new PropertyField(targetProperty.Copy());
            field.style.flexGrow = 1;

            void UpdateField(SerializedProperty statTypeProperty) {
                var valueType = (StatType)statTypeProperty.enumValueIndex;
                switch (valueType) {
                    case StatType.Dynamic:
                        field.Show();
                        return;
                    default:
                        field.Hide();
                        return;
                }
            }

            UpdateField(statTypeProperty);

            container.Add(field);
            container.AddTracker(statTypeProperty, UpdateField);
            return container;
        }

        private VisualElement GetCurrentValueField(SerializedProperty statProperty, SerializedProperty targetProperty) {
            var statTypeProperty = statProperty.FindPropertyRelative("statType");
            var container = new VisualElement();
            var field = new PropertyField(targetProperty.Copy());
            field.style.flexGrow = 1;

            void UpdateField(SerializedProperty statTypeProperty) {
                var valueType = (StatType)statTypeProperty.enumValueIndex;
                switch (valueType) {
                    case StatType.Dynamic:
                        field.Show();
                        field.SetEnabled(true);
                        return;
                    default:
                        if (EditorApplication.isPlaying) {
                            field.Show();
                            field.SetEnabled(false);
                        }
                        else {
                            field.Hide();
                        }
                        return;
                }
            }

            UpdateField(statTypeProperty);

            container.Add(field);
            container.AddTracker(statTypeProperty, UpdateField);
            return container;
        }

        private VisualElement GetFormulaField(SerializedProperty statProperty, SerializedProperty targetProperty) {
            var statTypeProperty = statProperty.FindPropertyRelative("statType");
            var container = new VisualElement();
            var field = new PropertyField(targetProperty.Copy());
            field.style.flexGrow = 1;

            void UpdateField(SerializedProperty statTypeProperty) {
                var valueType = (StatType)statTypeProperty.enumValueIndex;
                switch (valueType) {
                    case StatType.FormulaDynamic:
                    case StatType.Formula:
                        field.Show();
                        return;
                    default:
                        field.Hide();
                        return;
                }
            }

            UpdateField(statTypeProperty);

            container.Add(field);
            container.AddTracker(statTypeProperty, UpdateField);
            return container;
        }

        private VisualElement GetValueField(SerializedProperty statProperty, SerializedProperty valueProperty) {
            var statTypeProperty = statProperty.FindPropertyRelative("statType");
            var container = new VisualElement();
            var field = new PropertyField(valueProperty.Copy());
            field.style.flexGrow = 1;

            void UpdateField(SerializedProperty statTypeProperty) {
                var valueType = (StatType)statTypeProperty.enumValueIndex;
                switch (valueType){
                    case StatType.FormulaDynamic:
                    case StatType.Formula:
                        field.SetEnabled(false);
                        if (EditorApplication.isPlaying) {
                            field.Show();
                            return;
                        }
                        field.Hide();
                        return;
                    default:
                        field.Show();
                        field.SetEnabled(true);
                        return;
                }
            }

            UpdateField(statTypeProperty);

            container.Add(field);
            container.AddTracker(statTypeProperty, UpdateField);
            return container;
        }


        private VisualElement GetIDField(SerializedProperty idProperty) {
            var container = new VisualElement();
            container.style.flexDirection = FlexDirection.Row;
            container.style.flexGrow = 1;

            var field = new UnsignedLongField("ID");
            field.style.flexGrow = 1;
            field.style.flexShrink = 1;

            var editButton = VisualElementExtensions.CreateButton("Edit ID", "editicon.sml");

            field.BindProperty(idProperty.Copy());
            field.SetEnabled(false);

            void DisableEdit() {
                if(field.value == 0) {
                    if(field.userData is ulong val) {
                        field.value = val;
                        idProperty.ulongValue = val;
                    }
                }
                field.SetEnabled(false);
            }

            EventCallback<KeyDownEvent> submitEvent = (e) => {
                if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) {
                    DisableEdit();
                    e.StopPropagation();
                }
            };
            field.RegisterCallback(submitEvent);

            EventCallback<FocusOutEvent> focusOutEvent = (e) => {
                DisableEdit();
            };
            field.RegisterCallback(focusOutEvent);
            

            EventCallback<ClickEvent> onEdit = (e) => {
                field.SetEnabled(!field.enabledSelf);

                if (field.enabledSelf) {
                    field.userData = field.value;
                }
            };
            editButton.RegisterCallback(onEdit);

            container.Add(field);
            container.Add(editButton);
            return container;
        }
    }
}