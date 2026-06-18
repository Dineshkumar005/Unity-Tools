using Dk_Utils.EditorTools;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Dk_Utils.Tools.Editor {

    [CustomPropertyDrawer(typeof(TypeReference))]
    [CustomPropertyDrawer(typeof(TypeReference<>))]
    public class TypeReferencePropertyDrawer : PropertyDrawer {
        public override VisualElement CreatePropertyGUI(SerializedProperty property) {
            Type baseType = (property.boxedValue as ITypeReference).GetBaseType();

            List<string> typeNames;
            List<Type> types;

            InitializeTypes(baseType);

            VisualElement CreateElement() {
                var dropdown = new DropdownField();
                dropdown.label = property.displayName;
                dropdown.AddToClassList(DropdownField.alignedFieldUssClassName);
                return dropdown;
            }


            void BindProperty(VisualElement element, SerializedProperty property) {
                var dropdown = element as DropdownField;
                var typeNameProp = property.FindPropertyRelative("TypeName");

                EventCallback<ClickEvent> eventCallback = e => {
                    var customPickerWindow = CustomPickerWindow.GetInstance();
                    for (int i = 0; i < types.Count; i++) {
                        int capturedIndex = i;
                        customPickerWindow.AddItem(
                            types[i].FullName,
                            () => {
                                typeNameProp.stringValue = types[capturedIndex].AssemblyQualifiedName;
                                typeNameProp.serializedObject.ApplyModifiedProperties();

                                UpdateDropdown(dropdown, typeNameProp, baseType);
                            });
                    }

                    customPickerWindow.Show(dropdown.worldBound, "Select Component Type");
                };

                dropdown.RegisterCallback(eventCallback);
                dropdown.userData = eventCallback;

                UpdateDropdown(dropdown, typeNameProp, baseType);
            }

            void UpdateDropdown(DropdownField dropdown, SerializedProperty property, params Type[] targetTypes) {
                Type type = Type.GetType(property.stringValue);
                if (IsTypeValid(type, targetTypes)) {
                    dropdown.value = type.Name;
                }
                else {
                    dropdown.value = "Select Type";
                    property.stringValue = string.Empty;
                }
            }

            void InitializeTypes(params Type[] targetTypes) {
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

            var element = CreateElement();
            BindProperty(element, property);
            return element;
        }
    }
}
