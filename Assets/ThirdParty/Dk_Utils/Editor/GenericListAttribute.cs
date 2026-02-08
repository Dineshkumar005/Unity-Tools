using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Unity.Properties;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;


namespace Dk_Utils.EditorTools
{
    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    public class GenericListAttribute : PropertyAttribute
    {
        public string fieldName;
        public Type baseType;

        public GenericListAttribute() : base(true) {

        }

        public GenericListAttribute(string fieldName) : base(true) {
            this.fieldName = fieldName;
        }
        
        public GenericListAttribute(Type baseType) : base(true) {
            this.baseType = baseType;
        }
    }


    [CustomPropertyDrawer(typeof(GenericListAttribute))]
    public class GenericListAttributePropertyDrawer : PropertyDrawer
    {
        private List<Type> types = new List<Type>();
        private Type elementType;
        private SerializedProperty property;
        private ListView listView;

        public override VisualElement CreatePropertyGUI(SerializedProperty property) {
            this.property = property;

            var attr = attribute as GenericListAttribute;

            if (attr.baseType != null && fieldInfo.FieldType.IsAssignableFrom(attr.baseType)) {
                GetTypes(attr.baseType);
            }
            else if (!string.IsNullOrEmpty(attr.fieldName)) {
                Type baseType = Type.GetType(attr.fieldName);
                if (baseType != null && fieldInfo.FieldType.IsAssignableFrom(baseType)) {
                    GetTypes(baseType);
                }
                else {
                    GetTypes(fieldInfo.FieldType);
                }
            }
            else {
                GetTypes(fieldInfo.FieldType); // Get the types that are assignable to the generic type
            }

            listView = new ListView();

            listView.makeHeader = () => CreateHeader(listView);

            listView.makeItem = CreateElement;

            listView.bindItem = (element, index) => {
                PropertyField itemField = element.Q<PropertyField>("Value");
                SerializedProperty itemProperty = property.GetArrayElementAtIndex(index);

                if (itemProperty == null) {
                    Debug.LogError($"Item property at index {index} is null. Property: {property.name}");
                    property.DeleteArrayElementAtIndex(index);
                    return;
                }

                itemField.Unbind();
                itemField.BindProperty(itemProperty);

                Button selectBtn = element.Q<Button>("SelectButton");
                if(itemProperty.boxedValue == null) {
                    selectBtn.text = "Null";
                    itemField.label = "Null";
                }
                else {
                    selectBtn.text = itemProperty.boxedValue.GetType().Name;
                    itemField.label = itemProperty.boxedValue.GetType().Name;
                }

                Toggle toggle = itemField.Q<Toggle>();
                if (toggle != null) {
                    toggle.style.display = DisplayStyle.None;
                }

                itemProperty.isExpanded = true;

                selectBtn.clicked += () => {
                    CustomPickerWindow window = new CustomPickerWindow();
                    foreach (var type in types) {
                        string typeName = type.Name;
                        window.AddItem(typeName, () => {
                            var newValue = Activator.CreateInstance(type);
                            itemProperty.boxedValue = newValue;

                            property.serializedObject.ApplyModifiedProperties();
                            listView.RefreshItem(index);
                        });
                    }

                    window.Show(selectBtn.worldBound, $"Select {property.displayName} Type");
                };


                itemField.style.flexGrow = 1;
                Button removeBtn = element.Q<Button>("RemoveButton");

                EventCallback<ClickEvent> removeAction = (evt) => {

                    if (property.arraySize <= index) {
                        return; 
                    }
                    property.DeleteArrayElementAtIndex(index);
                    property.serializedObject.ApplyModifiedProperties();
                };

                removeBtn.RegisterCallback(removeAction);
            };

            listView.showAddRemoveFooter = false;
            listView.itemsSource = GetArrayElements(property);
            //listView.BindProperty(property);
            listView.headerTitle = property.displayName;
            listView.style.marginTop = 2;
            listView.style.marginBottom = 2;
            listView.style.flexGrow = 1;
            listView.virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight;
            listView.reorderable = true;

            listView.TrackPropertyValue(property, _ => {
                listView.itemsSource = GetArrayElements(property);
                listView.Rebuild();
            });

            TextField count = listView.Q<TextField>("Count");
            count.value = property.arraySize.ToString();

            count.TrackPropertyValue(property,
                (prop) => {
                    count.value = property.arraySize.ToString();
                }
            );

            VisualElement container = listView.Q<ScrollView>();
            container.style.display = property.isExpanded ? DisplayStyle.Flex : DisplayStyle.None;
            //listView.style.backgroundColor = property.isExpanded ? new Color(0.2f, 0.2f, 0.2f) : new Color(0, 0, 0, 0);


            return listView;
        }

        private IList GetArrayElements(SerializedProperty arrayProperty) {
            List<SerializedProperty> elements = new List<SerializedProperty>();
            for (int i = 0; i < arrayProperty.arraySize; i++) {
                elements.Add(arrayProperty.GetArrayElementAtIndex(i));
            }
            return elements;
        }

        private VisualElement CreateHeader(ListView listView) {
            VisualElement header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            header.style.marginBottom = 2;
            header.style.marginTop = 2;
            header.style.marginLeft = -13;

            header.style.height = 18;

            Button button = new Button();
            button.name = "ToggleButton";
            button.style.flexGrow = 1;
            button.style.flexDirection = FlexDirection.Row;
            button.RemoveFromClassList("unity-button");
            header.Add(button);

            VisualElement toggleImage = new VisualElement();
            toggleImage.name = "ToggleImage";
            toggleImage.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent(property.isExpanded ? "IN Foldout on" : "In Foldout").image as Texture2D);
            toggleImage.style.width = 13;
            toggleImage.style.height = 13;
            toggleImage.style.marginLeft = 0;
            toggleImage.style.marginRight = 3;
            button.Add(toggleImage);

            Label label = new Label(property.displayName);
            label.style.flexGrow = 1;
            label.style.unityTextAlign = TextAnchor.MiddleLeft;
            button.Add(label);

            VisualElement container = listView.Q<ScrollView>();

            button.clicked += () => {
                property.isExpanded = !property.isExpanded;
                container.style.display = property.isExpanded ? DisplayStyle.Flex : DisplayStyle.None;

                //listView.style.backgroundColor = property.isExpanded ? new Color(0.2f, 0.2f, 0.2f) : new Color(0, 0, 0, 0);
                toggleImage.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent( property.isExpanded ? "IN Foldout on" : "IN Foldout").image as Texture2D);
            };

            TextField count = new TextField();
            count.name = "Count";
            count.style.maxWidth = 50;
            count.SetEnabled(false);

            header.Add(count);

            Button addButton = CreateButton("AddButton", "d_CreateAddNew");

            addButton.clicked += () => {
                CustomPickerWindow window = CustomPickerWindow.GetInstance();
                foreach (var type in types) {
                    string typeName = $"{type.Name} ({type.FullName})";

                    window.AddItem(typeName, () => {
                        var newValue = Activator.CreateInstance(type);
                        property.arraySize++;
                        property.GetArrayElementAtIndex(property.arraySize - 1).boxedValue = newValue;

                        property.serializedObject.ApplyModifiedProperties();
                        listView.Rebuild();
                    });
                }

                window.Show(addButton.worldBound, title: $"Select {property.displayName} Type");
            };
            header.Add(addButton);
            return header;
        }

        private VisualElement CreateElement() {
            VisualElement element = new VisualElement();

            VisualElement header = new VisualElement();
            header.style.marginTop = 5;
            header.style.flexDirection = FlexDirection.Row;
            element.Add(header);

            VisualElement dragHandle = new VisualElement();  // handle
            dragHandle.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent("d_MoveTool").image as Texture2D);
            dragHandle.style.width = 12;
            dragHandle.style.height = 12;
            dragHandle.style.marginTop = 3;
            dragHandle.style.marginLeft = 3;
            header.Add(dragHandle);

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
            propertyField.name = "Value";
            propertyField.style.flexGrow = 1;
            propertyField.style.marginBottom = 5;
            element.Add(propertyField);

            viewBtn.clicked += () => {
                VisualElement bg = viewBtn.Q<VisualElement>("BG");
                if (propertyField.style.display == DisplayStyle.None) {
                    propertyField.style.display = DisplayStyle.Flex;
                    bg.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent("d_scenevis_visible").image as Texture2D);
                }
                else {
                    propertyField.style.display = DisplayStyle.None;
                    bg.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent("d_scenevis_hidden").image as Texture2D);
                }
            };

            var validPropBg = propertyField.style.backgroundColor;
            var invalidPropBg = Color.red;

            propertyField.RegisterValueChangeCallback(
                (e) => {
                    if (e.changedProperty.boxedValue == null || elementType.IsAssignableFrom(e.changedProperty.boxedValue.GetType())) {
                        propertyField.style.backgroundColor = validPropBg;
                    }
                    else {
                        Debug.LogError("Invalid Assignment of Value");
                        propertyField.style.backgroundColor = invalidPropBg;
                    }
                });

            return element;
        }

        public void GetTypes(Type type) {
            if (type.IsGenericType) {
                type = type.GenericTypeArguments[0];
                elementType = type;
            }
            else {
                elementType = type;
            }

            types.Clear();

            types.AddRange(
                AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(assembly => assembly.GetTypes())
                .Where(t => t != type && t.IsClass && !t.IsAbstract && type.IsAssignableFrom(t))
                .ToList()
                );

            if (type.IsClass && !type.IsAbstract) {
                types.Add(type);
            }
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
    }
}