using Dk_Utils.Editor;
using Dk_Utils.StatSystem;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using ValueType = Dk_Utils.StatSystem.ValueType;
using VisualElementExtensions = Dk_Utils.Editor.VisualElementExtensions;

namespace Dk_Utils.StatSystem.Editor {

    [CustomPropertyDrawer(typeof(Modifier), true)]
    public class ModifierPropertyDrawer : PropertyDrawer {

        public override VisualElement CreatePropertyGUI(SerializedProperty property) {
            var root = new VisualElement();


            VisualElement DrawerFactory(SerializedProperty targetProperty) {
                return ElementFactory(property, targetProperty);
            }

            root.DrawPropertyDrawers(property, DrawerFactory);
            return root;
        }

        public virtual VisualElement ElementFactory(SerializedProperty modifierProperty, SerializedProperty targetProperty) {
            switch (targetProperty.name) {
                case "id":
                    return GetIDField(targetProperty);
                case "value":
                    return GetValueField(modifierProperty, targetProperty);
                case "formula":
                    return GetFormulaField(modifierProperty, targetProperty);
                default:
                    return new PropertyField(targetProperty.Copy());
            }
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
                if (field.value == 0) {
                    if (field.userData is ulong val) {
                        field.value = val;
                        idProperty.ulongValue = val;
                        idProperty.serializedObject.Update();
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

        private VisualElement GetFormulaField(SerializedProperty modifierProperty, SerializedProperty targetProperty) {
            var valueTypeProperty = modifierProperty.FindPropertyRelative("valueType");
            var container = new VisualElement();
            var field = new PropertyField(targetProperty.Copy());
            field.style.flexGrow = 1;

            void UpdateField(SerializedProperty valueTypeProperty) {
                var valueType = (ValueType)valueTypeProperty.enumValueIndex;
                switch (valueType) {
                    case ValueType.Formula:
                    case ValueType.FormulaDynamic:
                        field.Show();
                        return;
                    default:
                        field.Hide();
                        return;
                }
            }

            UpdateField(valueTypeProperty);

            container.Add(field);
            container.AddTracker(valueTypeProperty, UpdateField);
            return container;
        }

        private VisualElement GetValueField(SerializedProperty modifierProperty, SerializedProperty targetProperty) {
            var valueTypeProperty = modifierProperty.FindPropertyRelative("valueType");
            var container = new VisualElement();
            var field = new PropertyField(targetProperty.Copy());
            field.style.flexGrow = 1;

            void UpdateField(SerializedProperty valueTypeProperty) {
                var valueType = (ValueType)valueTypeProperty.enumValueIndex;
                switch (valueType) {
                    case ValueType.Formula:
                    case ValueType.FormulaDynamic:
                        field.Hide();
                        return;
                    default:
                        field.Show();
                        return;
                }
            }

            UpdateField(valueTypeProperty);

            container.Add(field);
            container.AddTracker(valueTypeProperty, UpdateField);
            return container;
        }
    }

}
