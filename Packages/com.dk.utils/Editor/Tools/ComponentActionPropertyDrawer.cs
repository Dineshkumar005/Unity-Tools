using Dk_Utils.Tools.ComponentActions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Dk_Utils.Extensions;
using Dk_Utils.Editor;

namespace Dk_Utils.Tools.Editor {
    [CustomPropertyDrawer(typeof(ComponentAction), true)]
    public class ComponentActionPropertyDrawer : PropertyDrawer {
        private static readonly List<string> HiddenProps = new()
        {
            "componentName", "methodDisplayName",
            "parametersList",
        };

        public override VisualElement CreatePropertyGUI(SerializedProperty property) {
            var element = new Foldout();
            element.AddToClassList("unity-property-field");
            element.BindProperty(property);

            element.Q<VisualElement>("unity-content").style.marginLeft = 1;

            AddCustomPropertyGUI(property, element);
            AddOtherPropertyGUI(property, element);
            return element;
        }

        private void AddCustomPropertyGUI(SerializedProperty property, VisualElement root) {
            SerializedProperty componentNameProp = property.FindPropertyRelative("componentName");
            SerializedProperty methodDisplayNameProp = property.FindPropertyRelative("methodDisplayName");
            SerializedProperty parametersListProp = property.FindPropertyRelative("parametersList");

            //
            // Component Field
            //
            var componentField = new PropertyField(componentNameProp, "Component Type (Full Name)");
            componentField.tooltip = "Enter the full name of the component type (e.g., UnityEngine.Transform)";
            root.Add(componentField);

            //
            // Method Dropdown
            //
            var methodField = new DropdownField("Method") {
                tooltip = "Select a public method from the component",
                value = string.IsNullOrEmpty(methodDisplayNameProp.stringValue)
                    ? "Select Method..."
                    : methodDisplayNameProp.stringValue
            };
            methodField.AddToClassList(DropdownField.alignedFieldUssClassName);
            root.Add(methodField);

            UpdateRootLabel(root, componentNameProp, methodDisplayNameProp);

            root.TrackPropertyValue(methodDisplayNameProp, prop => {
                UpdateRootLabel(root, componentNameProp, methodDisplayNameProp);
            });

            //
            // Parameters List
            //
            var parametersListView = new ListView {
                showAddRemoveFooter = false,
                virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight,
                showBorder = false,
            };

            VisualElement parametersListViewContainer = parametersListView.Q<ScrollView>();

            parametersListView.makeHeader = () => {
                var header = new VisualElement();
                header.style.flexDirection = FlexDirection.Row;
                header.style.alignItems = Align.Center;
                header.style.justifyContent = Justify.FlexStart;
                header.style.paddingLeft = 2;
                header.style.paddingRight = 4;
                header.style.marginBottom = 2;
                header.style.backgroundColor = new Color(0, 0, 0, 0.05f);

                // 🔽 Arrow icon (foldout triangle)
                var arrow = new Image();
                arrow.image = EditorGUIUtility.IconContent("IN foldout on").image; // expanded
                arrow.style.width = 12;
                arrow.style.height = 12;
                arrow.style.marginRight = 4;

                // Label
                var label = new Label("Parameters");
                label.style.unityFontStyleAndWeight = FontStyle.Bold;
                label.style.unityTextAlign = TextAnchor.MiddleLeft;

                header.Add(arrow);
                header.Add(label);

                parametersListViewContainer.style.display = parametersListProp.isExpanded ? DisplayStyle.Flex : DisplayStyle.None;
                arrow.image = EditorGUIUtility.IconContent(parametersListProp.isExpanded ? "IN foldout on" : "IN foldout").image;

                // Click to toggle expand/collapse
                header.RegisterCallback<ClickEvent>(_ => {
                    parametersListProp.isExpanded = !parametersListProp.isExpanded;
                    arrow.image = EditorGUIUtility.IconContent(parametersListProp.isExpanded ? "IN foldout on" : "IN foldout").image;
                    parametersListViewContainer.style.display = parametersListProp.isExpanded ? DisplayStyle.Flex : DisplayStyle.None;
                });

                // Hover highlight (optional)
                header.RegisterCallback<MouseEnterEvent>(_ =>
                    header.style.backgroundColor = new Color(0.25f, 0.25f, 0.25f, 0.15f));
                header.RegisterCallback<MouseLeaveEvent>(_ =>
                    header.style.backgroundColor = new Color(0, 0, 0, 0.05f));

                return header;
            };


            parametersListView.style.SetMargin(1, -2, 1, 3);
            parametersListView.makeItem = CreateElement;
            parametersListView.bindItem = (ve, i) => {
                var elementProperty = parametersListProp.GetArrayElementAtIndex(i);
                if (property == null) {
                    return;
                }

                BindElement(ve, elementProperty);
            };
            parametersListView.unbindItem = (ve, i) => {
                UnbindElement(ve);
            };

            parametersListView.itemsSource = new List<int>();
            for (int i = 0; i < parametersListProp.arraySize; i++)
                parametersListView.itemsSource.Add(i);

            parametersListView.Bind(property.serializedObject);
            root.Add(parametersListView);

            // Refresh on property change
            parametersListView.TrackPropertyValue(methodDisplayNameProp, prop => {
                if (parametersListProp.arraySize <= 0) {
                    parametersListView.style.display = DisplayStyle.None;
                    return;
                }

                parametersListView.itemsSource = new List<int>();
                for (int i = 0; i < parametersListProp.arraySize; i++)
                    parametersListView.itemsSource.Add(i);

                parametersListView.Rebuild();
                parametersListView.style.display = DisplayStyle.Flex;
            });

            parametersListView.style.display = parametersListProp.arraySize <= 0 ? DisplayStyle.None : DisplayStyle.Flex;

            //
            // Component changed
            //
            componentField.RegisterCallback<ChangeEvent<string>>(evt => {
                string newTypeName = componentNameProp.stringValue;
                if (string.IsNullOrEmpty(newTypeName)) {
                    methodDisplayNameProp.stringValue = "Select Method...";
                    methodField.value = methodDisplayNameProp.stringValue;
                    property.serializedObject.ApplyModifiedProperties();
                    UpdateActionMethod(property, null);
                    return;
                }

                if (GetMethods(newTypeName, out var methods) && methods.Length > 0) {
                    methodDisplayNameProp.stringValue = "Select Method...";
                    methodField.value = methodDisplayNameProp.stringValue;
                    property.serializedObject.ApplyModifiedProperties();
                    UpdateActionMethod(property, null);

                    //var firstMethod = methods.First();
                    //string formatted = FormatMethodName(firstMethod);

                    //methodDisplayNameProp.stringValue = formatted;
                    //methodField.value = formatted;

                    //UpdateActionMethod(property, firstMethod);
                }
                else {
                    methodDisplayNameProp.stringValue = "No Methods Found";
                    methodField.value = methodDisplayNameProp.stringValue;
                    UpdateActionMethod(property, null);
                }

                property.serializedObject.ApplyModifiedProperties();
                parametersListView.Rebuild();
            });

            //
            // Method picker popup
            //
            methodField.RegisterCallback<PointerDownEvent>(evt => {
                evt.StopPropagation();
                string componentTypeName = componentNameProp.stringValue;
                if (!GetMethods(componentTypeName, out var methods) || methods.Length == 0)
                    return;

                var picker = CustomPickerWindow.GetInstance();
                foreach (var method in methods) {
                    string methodName = FormatMethodName(method);
                    picker.AddItem(methodName, method, (obj) => {
                        parametersListView.style.display = DisplayStyle.Flex;

                        var info = (MethodInfo)obj;
                        string formatted = FormatMethodName(info);

                        methodDisplayNameProp.stringValue = formatted;
                        methodField.value = formatted;

                        UpdateActionMethod(property, info);
                    });
                }

                picker.Show(methodField.worldBound, "Select Method");
            });
        }

        /// <summary>
        /// Updates the underlying ComponentAction object safely from SerializedProperty.
        /// Works even if inside arrays/lists.
        /// </summary>
        private static void UpdateActionMethod(SerializedProperty property, MethodInfo method) {
            property.serializedObject.ApplyModifiedProperties();
            property.serializedObject.Update();

            object targetObj = GetTargetObjectOfProperty(property);
            if (targetObj is ComponentAction action) {
                Undo.RegisterCompleteObjectUndo(property.serializedObject.targetObject, "Change Method");

                ComponentAction.Utility.UpdateMethodInfo(action, method);
            }
        }

        private static void UpdateRootLabel(VisualElement root, SerializedProperty componentProp, SerializedProperty methodProp) {
            var foldout = root as Foldout;

            Type componentType = Type.GetType(componentProp.stringValue);
            if (componentType != null) {
                foldout.text = componentType.Name;
                string mName = methodProp.stringValue;
                if (!string.IsNullOrEmpty(mName) && mName != "Select Method.." && mName != "No Methods Found") {
                    foldout.text += "." + methodProp.stringValue;

                    return;
                }
            }

            foldout.text = "Empty Action";
        }

        private static string FormatType(Type t) {
            if (t.IsArray)
                return $"{FormatType(t.GetElementType())}[]";

            if (t.IsGenericType) {
                string typeName = t.Name.Split('`')[0];

                Type[] args = t.GetGenericArguments();

                string argStr = string.Join(", ", args.Select(FormatType));

                return $"{typeName}<{argStr}>";
            }

            return t.Name;
        }

        private static string FormatMethodName(MethodInfo method) {
            string parameters = string.Join(", ", method.GetParameters()
                .Select(p => $"{FormatType(p.ParameterType)} {p.Name}"));

            return $"{method.Name}({parameters})";
        }

        private static Type GetComponentType(string typeName) {
            if (string.IsNullOrEmpty(typeName)) return null;
            Type type = Type.GetType(typeName);
            if (type != null && typeof(Component).IsAssignableFrom(type))
                return type;

            // Try UnityEngine namespaces
            return AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType(typeName))
                .FirstOrDefault(t => t != null && typeof(Component).IsAssignableFrom(t));
        }

        private static bool GetMethods(string typeName, out MethodInfo[] methods) {
            Type type = GetComponentType(typeName);
            if (type == null) {
                methods = Array.Empty<MethodInfo>();
                return false;
            }

            methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.Static)
                          .Where(m => !m.IsSpecialName && !m.GetParameters().Any(p => p.ParameterType.IsByRef || p.IsOut))
                          .ToArray();

            return methods.Length > 0;
        }

        // Helper to get the actual object behind a SerializedProperty
        private static object GetTargetObjectOfProperty(SerializedProperty prop) {
            if (prop == null) return null;

            object obj = prop.serializedObject.targetObject;
            string path = prop.propertyPath.Replace(".Array.data[", "[");
            string[] elements = path.Split('.');

            foreach (string element in elements) {
                if (element.Contains("[")) {
                    string elementName = element[..element.IndexOf('[')];
                    int index = Convert.ToInt32(element[(element.IndexOf('[') + 1)..^1]);
                    obj = GetValue(obj, elementName, index);
                }
                else {
                    obj = GetValue(obj, element);
                }
            }

            return obj;
        }

        private static VisualElement CreateElement() {

            VisualElement element = new VisualElement();
            element.style.SetMargin(0, -2, 1, 3);
            element.style.SetPadding(1, -2, 1, 3);


            VisualElement header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            element.Add(header);

            Label label = new Label();
            label.name = "DisplayLabel";
            label.style.width = new StyleLength(new Length(40, LengthUnit.Percent));
            header.Add(label);

            Button viewBtn = CreateButton("ViewButton", "d_scenevis_hidden");
            header.Add(viewBtn);

            Button selectBtn = CreateButton("SelectButton", "icon dropdown");
            selectBtn.style.alignItems = Align.FlexEnd;
            selectBtn.style.justifyContent = Justify.FlexStart;

            selectBtn.style.height = 18;
            selectBtn.style.flexGrow = 1;
            selectBtn.style.unityTextAlign = TextAnchor.MiddleLeft;
            header.Add(selectBtn);

            Button removeBtn = CreateButton("RemoveButton", "CrossIcon");
            header.Add(removeBtn);

            PropertyField propertyField = new PropertyField();
            propertyField.name = "ValueField";
            propertyField.style.flexGrow = 1;
            propertyField.style.SetMargin(1, 2, 1, 0);

            propertyField.AddToClassList("hide-property-toggle");
            propertyField.AddToClassList("dark-bg");
            element.Add(propertyField);

            GenericField genericField = new GenericField();
            genericField.name = "GenericField";
            genericField.style.flexGrow = 1;
            genericField.style.SetMargin(1, 2, 1, 0);

            genericField.AddToClassList("dark-bg");
            genericField.AddToClassList("display-none");
            element.Add(genericField);

            GenericListField genericListField = new GenericListField();
            genericListField.name = "GenericListField";
            genericListField.style.flexGrow = 1;
            genericListField.style.SetMargin(1, 2, 1, 0);

            genericListField.AddToClassList("dark-bg");
            genericListField.AddToClassList("display-none");
            element.Add(genericListField);

            return element;
        }

        private static void BindElement(VisualElement element, SerializedProperty property) {
            if (property == null) {
                return;
            }

            var propertyField = element.Q<PropertyField>("ValueField");
            var genericField = element.Q<GenericField>("GenericField");
            var genericListField = element.Q<GenericListField>("GenericListField");
            var label = element.Q<Label>("DisplayLabel");

            var selectBtn = element.Q<Button>("SelectButton");
            var viewBtn = element.Q<Button>("ViewButton");
            var removeBtn = element.Q<Button>("RemoveButton");

            var headerOptions = element.Q<Button>("HeaderOptions");

            var valueProperty = property.FindPropertyRelative("value");
            var nameProperty = property.FindPropertyRelative("parameterName");
            var parameterTypeNameProperty = property.FindPropertyRelative("parameterTypeName");
            var isOptionalProperty = property.FindPropertyRelative("isOptional");

            label.text = ObjectNames.NicifyVariableName(nameProperty.stringValue);
            genericField.Hide();
            genericListField.Hide();
            propertyField.Hide();

            genericField.Unbind();
            genericListField.Unbind();
            propertyField.Unbind();

            VisualElement activeField = propertyField;

            var obj = (property.boxedValue as ComponentAction.IParameter);

            Type elementType = ComponentAction.Utility.GetType(parameterTypeNameProperty.stringValue);
            List<Type> availableTypes = new();

            if (elementType != null) {

                if (elementType.IsValueType) {
                    selectBtn.SetEnabled(false);
                }
                else {
                    availableTypes.AddRange(AppDomain.CurrentDomain.GetAssemblies()
                        .SelectMany(assembly => assembly.GetTypes())
                        .Where(t => t.IsClass && !t.IsAbstract && elementType.IsAssignableFrom(t))
                        .ToList()
                    );

                    if (availableTypes.Count < 2) {
                        selectBtn.SetEnabled(false);

                        if (obj.Value == null) {
                            obj.Reset();
                        }
                    }
                }

                bool isList =
                    elementType.IsArray ||
                    (elementType.IsGenericType &&
                     elementType.GetGenericTypeDefinition() == typeof(List<>));

                if (isList) {
                    genericListField.BindProperty(valueProperty, elementType);
                    activeField = genericListField;
                }
                else if (elementType.IsAbstract || elementType.IsInterface || elementType.IsGenericType) {
                    genericField.BindProperty(valueProperty, elementType);
                    activeField = genericField;
                }
                else {
                    propertyField.BindProperty(valueProperty);
                    activeField = propertyField;
                }
            }
            else {
                propertyField.BindProperty(valueProperty);
                activeField = propertyField;
            }

            //propertyField.BindProperty(valueProperty);

            Action updatePropertyHeader = () => {
                ListView listView = propertyField.Q<ListView>();
                if (listView == null) {
                    Foldout propertyFoldout = propertyField.Q<Foldout>();
                    if (propertyFoldout != null) {
                        propertyFoldout.value = true;

                        propertyFoldout.Q<Toggle>().Hide();
                    }
                }
            };

            viewBtn.RegisterCallbackOnce<ClickEvent>((e) => {
                propertyField.schedule.Execute(() => {
                    if (propertyField.isVisible()) {
                        updatePropertyHeader();
                    }
                }).StartingIn(0);
            });

            Action updateLabel = () => {
                if (valueProperty.isArray) {
                    Type displayType = null;

                    object target = GetTargetObjectOfProperty(valueProperty);
                    object runtimeValue = GetTargetObjectOfProperty(valueProperty);
                    if (runtimeValue != null) {
                        displayType = runtimeValue.GetType();
                    }
                    else {
                        if (!string.IsNullOrEmpty(parameterTypeNameProperty.stringValue))
                            displayType = Type.GetType(parameterTypeNameProperty.stringValue);
                    }

                    if (displayType != null) {
                        string niceName = GetArrayElementTypeName(displayType);
                        selectBtn.text = niceName;
                        selectBtn.tooltip = niceName;
                    }
                    else {
                        selectBtn.text = "None";
                        selectBtn.tooltip = "None";
                    }

                }
                else {
                    Type valueType = valueProperty.boxedValue?.GetType() ?? elementType;
                    selectBtn.text = valueType.Name;
                    selectBtn.tooltip = $"{valueType.Name} ({valueType.FullName})";
                }
            };

            Action<bool> toggleView = (val) => {
                VisualElement bg = viewBtn.Q<VisualElement>("BG");

                if (!val) {
                    activeField.Hide();

                    bg.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent("d_scenevis_visible").image as Texture2D);
                    valueProperty.isExpanded = false;
                }
                else {
                    activeField.Show();

                    //propertyField.style.display = DisplayStyle.Flex;
                    bg.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent("d_scenevis_hidden").image as Texture2D);
                    valueProperty.isExpanded = true;
                }
            };

            propertyField.RegisterCallback<GeometryChangedEvent>((e) => {
                updatePropertyHeader();
            });

            Action select = () => {
                var window = CustomPickerWindow.GetInstance();
                foreach (var type in availableTypes) {
                    string typeName = $"{type.Name} ({type.FullName})";
                    window.AddItem(typeName, () => {
                        var newValue = CreateDefaultValue(type);

                        //toggleView

                        //Foldout propertyFoldout = propertyField.Q<Foldout>();
                        //if (propertyFoldout != null) {
                        //    propertyFoldout.value = false;
                        //}

                        valueProperty.boxedValue = newValue;
                        valueProperty.serializedObject.ApplyModifiedProperties();

                        updateLabel();
                    });
                }

                window.Show(selectBtn.worldBound, $"Select {valueProperty.displayName} Type");
            };

            selectBtn.clicked += select;

            Action remove = () => {
                obj.Reset();

                updateLabel();
                toggleView(false);
            };
            removeBtn.clicked += remove;

            viewBtn.clicked += () => toggleView(!valueProperty.isExpanded);

            updateLabel();
            toggleView(valueProperty.isExpanded);
        }

        private static void UnbindElement(VisualElement element) {
            var genericField = element.Q<GenericField>("GenericField");
            var genericListField = element.Q<GenericListField>("GenericListField");
            var propertyField = element.Q<PropertyField>("ValueField");

            BindingExtensions.Unbind(genericField);
            BindingExtensions.Unbind(genericListField);
            propertyField.Unbind();
        }


        private static string GetArrayElementTypeName(Type type) {
            if (type == null)
                return "null";

            if (type.IsArray) {
                return GetArrayElementTypeName(type.GetElementType()) + "[]";
            }

            // Generic → List<GameObject>
            if (type.IsGenericType) {
                string name = type.Name.Split('`')[0];
                string args = string.Join(", ", type.GetGenericArguments().Select(GetArrayElementTypeName));
                return $"{name}<{args}>";
            }

            return type.Name;
        }


        public static object CreateDefaultValue(Type type) {
            if (type == null) return null;

            if (type == typeof(string))
                return string.Empty;

            if (type.IsArray) {
                Type elementType = type.GetElementType();
                return Array.CreateInstance(elementType, 0);
            }

            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>)) {
                Type elementType = type.GetGenericArguments()[0];
                Type listType = typeof(List<>).MakeGenericType(elementType);
                return Activator.CreateInstance(listType);
            }

            if (type.IsValueType)
                return Activator.CreateInstance(type);


            if (!type.IsAbstract && !type.ContainsGenericParameters)
                return Activator.CreateInstance(type);

            return null;
        }


        private static Button CreateButton(string name, string bg_name = null) {
            Button button = new Button();
            button.name = name;

            button.style.width = 18;
            button.style.height = 18;

            button.style.paddingRight = 1;
            button.style.paddingLeft = 1;

            if (bg_name != null) {
                VisualElement label = new VisualElement();
                label.name = "BG";
                label.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent(bg_name).image as Texture2D);
                label.style.width = 15;
                label.style.height = 15;
                button.Add(label);
            }

            return button;
        }


        private static object GetValue(object source, string name) {
            if (source == null) return null;
            Type type = source.GetType();
            FieldInfo f = type.GetField(name, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
            if (f == null) return null;
            return f.GetValue(source);
        }

        private static object GetValue(object source, string name, int index) {
            var enumerable = GetValue(source, name) as System.Collections.IEnumerable;
            if (enumerable == null) return null;
            var enm = enumerable.GetEnumerator();
            for (int i = 0; i <= index; i++)
                if (!enm.MoveNext()) return null;
            return enm.Current;
        }



        private void AddOtherPropertyGUI(SerializedProperty property, VisualElement root) {
            SerializedProperty iterator = property.Copy();
            SerializedProperty end = iterator.GetEndProperty();

            bool enterChildren = true;
            while (iterator.NextVisible(enterChildren) && !SerializedProperty.EqualContents(iterator, end)) {
                enterChildren = false;

                if (HiddenProps.Contains(iterator.name))
                    continue;

                PropertyField field = new PropertyField(iterator);
                field.name = iterator.name;
                field.BindProperty(iterator);

                root.Add(field);
            }
        }
    }
}
