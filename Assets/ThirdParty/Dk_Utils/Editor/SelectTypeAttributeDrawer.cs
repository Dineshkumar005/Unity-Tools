using Dk_Utils.EditorTool;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.EditorTools
{
    public class SelectTypeAttribute : PropertyAttribute
    {
        public Type[] types;
        public SelectTypeAttribute(params Type[] types) {
            this.types = types;
        }
    }

    [CustomPropertyDrawer(typeof(SelectTypeAttribute))]
    public class SelectTypeAttributeDrawer : PropertyDrawer
    {
        [SerializeField] private StyleSheet styleSheet;
        private List<string> typeNames;
        private List<Type> types;

        public override VisualElement CreatePropertyGUI(SerializedProperty property) {
            SelectTypeAttribute selectTypeAttribute = (SelectTypeAttribute)attribute;

            var dropdown = new DropdownField();

            dropdown.label = property.displayName;
            dropdown.AddToClassList(DropdownField.alignedFieldUssClassName);


            InitializeTypes(selectTypeAttribute.types);
            UpdateDropdown(dropdown, property, selectTypeAttribute.types);
                

            dropdown.RegisterCallback<ClickEvent>(
                (e) => {
                    CustomPickerWindow customPickerWindow = new CustomPickerWindow();
                    for (int i = 0; i < types.Count; i++) {
                        int capturedIndex = i;
                        customPickerWindow.AddItem(
                            types[i].FullName,
                            () => {
                                property.stringValue = types[capturedIndex].AssemblyQualifiedName;
                                property.serializedObject.ApplyModifiedProperties();

                                UpdateDropdown(dropdown, property, selectTypeAttribute.types);
                            });
                    }

                    customPickerWindow.Show(dropdown.worldBound, "Select Component Type");
                }
            );

            return dropdown;
        }

        private void UpdateDropdown(DropdownField dropdown, SerializedProperty property, Type[] targetTypes) {
            Type type = Type.GetType(property.stringValue);
            if (IsTypeValid(type, targetTypes)) {
                dropdown.value = type.Name;
            }
            else {
                dropdown.value = "Select Type";
                property.stringValue = string.Empty;
            }
        }

        private void InitializeTypes(Type[] targetTypes) {
            types = new List<Type>();
            typeNames = new List<string>();

            var availableType = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => a.GetTypes());

            foreach (var type in availableType) {
                if (!IsTypeValid(type, targetTypes)) {
                    continue;
                }

                types.Add(type);
                typeNames.Add(type.FullName);
            }
        }

        private bool IsTypeValid(Type type, Type[] targetTypes) {
            if (type == null) {
                return false;
            }

            foreach (var targetType in targetTypes) {
                if (!targetType.IsAssignableFrom(type)) {
                    return false;
                }
            }
            return true;
        }
    }
}