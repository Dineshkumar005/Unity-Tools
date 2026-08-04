using Dk_Utils.Editor;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;
using Dk_Utils.Extensions;


namespace Dk_Utils.Attributes.Editor {
    [CustomPropertyDrawer(typeof(SelectTypeAttribute))]
    public class SelectTypeAttributeDrawer : PropertyDrawer {


        public override VisualElement CreatePropertyGUI(SerializedProperty property) {

            SelectTypeAttribute selectTypeAttribute = (SelectTypeAttribute)attribute;
            List<string> typeNames;
            List<Type> types;


            InitializeTypes(selectTypeAttribute.types);

            VisualElement CreateElement() {
                VisualElement container = new VisualElement();
                var dropdown = new DropdownField();
                dropdown.AddToClassList(DropdownField.alignedFieldUssClassName);
                dropdown.style.height = Length.Pixels(20);
                dropdown.style.SetMargin(1, 1, 1, 1);
                container.Add(dropdown);
                return container;
            }

            void BindElement(VisualElement element, int index) {
                BindProperty(element, property.GetArrayElementAtIndex(index), false);
            }

            void BindProperty(VisualElement element, SerializedProperty property, bool showLabel) {
                var dropdown = element.Q<DropdownField>();

                EventCallback<ClickEvent> eventCallback = e => {
                    var customPickerWindow = CustomPickerWindow.GetInstance();
                    for (int i = 0; i < types.Count; i++) {
                        int capturedIndex = i;
                        customPickerWindow.AddItem(
                            types[i].FullName,
                            () => {
                                property.stringValue = GetName(types[capturedIndex]);
                                property.serializedObject.ApplyModifiedProperties();

                                UpdateDropdown(dropdown, property, selectTypeAttribute.types);
                            });
                    }

                    customPickerWindow.Show(dropdown.worldBound, "Select Component Type");
                };

                dropdown.RegisterCallback(eventCallback);
                dropdown.userData = eventCallback;

                UpdateDropdown(dropdown, property, selectTypeAttribute.types);
                dropdown.label = showLabel ? property.displayName : string.Empty;
            }

            void UnBindElement(VisualElement element, int index) {
                var dropdown = element.Q<DropdownField>();
                if (dropdown.userData is EventCallback<ClickEvent> eventCallback) {
                    dropdown.UnregisterCallback(eventCallback);
                    dropdown.userData = null;
                }
            }

            void UpdateDropdown(DropdownField dropdown, SerializedProperty property, Type[] targetTypes) {
                Type type = GetType(property.stringValue);
                if (IsTypeValid(type, targetTypes)) {
                    dropdown.value = type.Name;
                }
                else {
                    dropdown.value = "Select Type";
                    property.stringValue = string.Empty;
                }
            }

            void InitializeTypes(Type[] targetTypes) {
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

            bool IsTypeValid(Type type, Type[] targetTypes) {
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


            if (property.propertyType == SerializedPropertyType.String) {
                var element = CreateElement();
                BindProperty(element, property, true);
                return element;
            }
            else if (property.isArray) {
                ListView listView = new ListView();
                listView.headerTitle = property.name;
                listView.showFoldoutHeader = true;
                listView.showAddRemoveFooter = true;
                listView.makeItem = CreateElement;
                listView.bindItem = BindElement;
                listView.unbindItem = UnBindElement;
                listView.BindProperty(property);

                return listView;
            }
            else {
                return new PropertyField(property);
            }

            string GetName(Type type) {
                return selectTypeAttribute.nameType switch {
                    SelectTypeAttribute.NameType.Name => type.Name,
                    SelectTypeAttribute.NameType.FullName => type.FullName,
                    _ => type.AssemblyQualifiedName
                };
            }

            static Type GetType(string typeName) {
                if (string.IsNullOrWhiteSpace(typeName)) {
                    return null;
                }

                var type = Type.GetType(typeName);
                if (type != null) {
                    return type;
                }

                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies()) {
                    type = asm.GetType(typeName);
                    if (type != null) {
                        return type;
                    }
                }

                return null;
            }
        }
    }
}