using System;
using UnityEngine;
using UnityEditor;
using UnityEngine.UIElements;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.UIElements;


namespace Dk_Utils.EditorTools
{

    [AttributeUsage(AttributeTargets.Field)]
    public class GenericAttribute : PropertyAttribute {}

    [CustomPropertyDrawer(typeof(GenericAttribute))]
    public class GenericAttributePropertyDrawer : PropertyDrawer
    {
        [SerializeField] private StyleSheet styleSheet;
        private List<Type> types = new List<Type>();
        private bool isValueType = false;

        public override VisualElement CreatePropertyGUI(SerializedProperty property) {

            GetTypes(fieldInfo.FieldType); // Get the types that are assignable to the generic type

            if(isValueType) {
                PropertyField valuePropertyField = new PropertyField(property, property.displayName);
                return valuePropertyField;
            }

            VisualElement element = CreateElement(property);
            element.styleSheets.Add(styleSheet);
            return element;
        }

        public void GetTypes(Type type) {
            if (type.IsValueType) {
                isValueType = true;
                return;
            }

            if (type.IsGenericType) {
                type = type.GenericTypeArguments[0];
            }
            else if (type.IsArray) {
                type = type.GetElementType();
            }

            types.Clear();
            
            types.AddRange(
                AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(assembly => assembly.GetTypes())
                .Where(t => t != type && t.IsClass && !t.IsAbstract && type.IsAssignableFrom(t))
                .ToList()
                );

            if(type.IsClass && !type.IsAbstract) {
                types.Add(type);
            }
        }

        private VisualElement CreateElement(SerializedProperty property) {
            VisualElement element = new VisualElement();
            element.style.marginLeft = 3;

            VisualElement header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            element.Add(header);

            Label label = new Label(
                ObjectNames.NicifyVariableName(property.displayName)
            );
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

            PropertyField propertyField = new PropertyField(property);
            propertyField.name = "GenericValue";
            propertyField.style.flexGrow = 1;
            propertyField.style.marginBottom = 5;

            propertyField.AddToClassList("hide-property-toggle");
            propertyField.AddToClassList("dark-bg");

            element.Add(propertyField);

            viewBtn.RegisterCallbackOnce<ClickEvent>((e) => {
                propertyField.schedule.Execute(() => {
                    Foldout propertyFoldout = propertyField.Q<Foldout>();
                    if (propertyFoldout != null) {
                        propertyFoldout.value = true;
                    }


                }).StartingIn(0);
            });

            Action updateLabel = () => {
                Type valueType = property.boxedValue.GetType();
                selectBtn.text = property.boxedValue == null ? "" : valueType.Name;
                viewBtn.SetEnabled(property.boxedValue != null);
                selectBtn.tooltip = $"{valueType.Name} ({valueType.FullName})";
            };

            Action<bool> toggleView = (val) => {
                VisualElement bg = viewBtn.Q<VisualElement>("BG");

                if (!val || property.boxedValue == null) {
                    propertyField.style.display = DisplayStyle.None;
                    bg.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent("d_scenevis_visible").image as Texture2D);
                    property.isExpanded = false;
                }
                else {
                    propertyField.style.display = DisplayStyle.Flex;
                    bg.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent("d_scenevis_hidden").image as Texture2D);
                    property.isExpanded = true;
                }
            };

            Action select = () => {
                CustomPickerWindow window = CustomPickerWindow.GetInstance();
                foreach (var type in types) {
                    string typeName = $"{type.Name} ({type.FullName})";
                    window.AddItem(typeName, () => {

                        var newValue = Activator.CreateInstance(type);

                        property.boxedValue = newValue;
                        property.serializedObject.ApplyModifiedProperties();

                        updateLabel();
                        toggleView(true);

                        propertyField.schedule.Execute(() => {
                            Foldout propertyFoldout = propertyField.Q<Foldout>();
                            if (propertyFoldout != null) {
                                propertyFoldout.value = true;
                            }
                        }).StartingIn(0);
                    });
                }
                Rect position = new Rect();
                position.x = selectBtn.worldBound.xMin;
                position.y = selectBtn.worldBound.yMin;

                position.width = selectBtn.worldBound.width;
                position.height = 180;

                window.Show(position, $"Select {property.displayName} Type");
            };

            selectBtn.clicked += select;

            Action remove = () => {
                property.boxedValue = null;
                updateLabel();
                toggleView(false);
            };
            removeBtn.clicked += remove;

            viewBtn.clicked += () => toggleView(!property.isExpanded);

            updateLabel();
            toggleView(property.isExpanded);

            return element;
        }

        private Button CreateButton(string name, string bg_name = null) {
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

        private void TryAddToClassList(VisualElement element, string className) {
            if (element == null || element.ClassListContains(className)) {
                return;
            }

            element.AddToClassList(className);
        }

        private void TryRemoveFromClassList(VisualElement element, string className) {
            if (element == null || !element.ClassListContains(className)) {
                return;
            }
            element.RemoveFromClassList(className);
        }
    }
}