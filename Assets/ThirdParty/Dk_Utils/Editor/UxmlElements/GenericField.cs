using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.EditorTools {

    [UxmlElement]
    public partial class GenericField : VisualElement {

        [SerializeField]
        private StyleSheet styleSheet;

        private List<Type> options = new List<Type>();
        public Type baseType = null;
        public bool isValid;

        private VisualElement main;
        private PropertyField defaultField;
        private SerializedProperty property;

        public GenericField() {
            styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/ThirdParty/Dk_Utils/Editor/Main.uss");

            defaultField = new PropertyField();
            main = CreateElement();
        }

        #region Element

        private VisualElement CreateElement() {
            VisualElement element = new VisualElement();
            element.styleSheets.Add(styleSheet);

            element.style.marginLeft = 3;

            VisualElement header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            element.Add(header);

            Label label = new Label();
            label.name = "MainLabel";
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
            selectBtn.style.paddingLeft = 2;
            selectBtn.style.overflow = Overflow.Hidden;
            header.Add(selectBtn);

            Button removeBtn = CreateButton("RemoveButton", "CrossIcon");
            header.Add(removeBtn);

            PropertyField propertyField = new PropertyField();
            propertyField.name = "GenericValue";
            propertyField.style.flexGrow = 1;
            propertyField.style.marginBottom = 5;

            propertyField.AddToClassList("hide-property-toggle");
            propertyField.AddToClassList("dark-bg");

            element.Add(propertyField);

            selectBtn.clicked += Select;
            removeBtn.clicked += Remove;

            viewBtn.clicked += () => ToggleView(!property.isExpanded);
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

        private void Rebuild() {
            defaultField.RemoveFromHierarchy();
            main.RemoveFromHierarchy();

            if(property == null) {
                UnbindElement();
                defaultField.Unbind();
            }
            else {
                if (!isValid) {
                    defaultField.BindProperty(property);
                    Add(defaultField);
                    return;
                }

                BindElement();
            }
        }

        private void BindElement() {
            var valueField = main.Q<PropertyField>("GenericValue");
            valueField.BindProperty(property);

            SetUpValueField();
            UpdateLabel();
            ToggleView(property.isExpanded);

            if (!Contains(main)) {
                Add(main);
            }
        }

        public void UnbindElement() {
            main.RemoveFromHierarchy();
            var valueField = main.Q<PropertyField>("GenericValue");
            valueField.Unbind();
        }

        private void SetUpValueField() {
            var viewBtn = main.Q<Button>("ViewButton");
            var valueField = main.Q<PropertyField>("GenericValue");

            viewBtn.RegisterCallbackOnce<ClickEvent>((e) => {
                valueField.schedule.Execute(() => {
                    Foldout propertyFoldout = valueField.Q<Foldout>();
                    if (propertyFoldout != null) {
                        propertyFoldout.value = true;
                    }


                }).StartingIn(0);
            });
        }

        private void UpdateLabel() {
            var selectBtn = main.Q<Button>("SelectButton");
            var viewBtn = main.Q<Button>("ViewButton");
            var label = main.Q<Label>("MainLabel");

            label.text = ObjectNames.NicifyVariableName(property.displayName);
            Type valueType = property.boxedValue?.GetType();
            selectBtn.text = property.boxedValue == null ? "" : valueType.Name;
            viewBtn.SetEnabled(property.boxedValue != null);
            selectBtn.tooltip = $"{selectBtn.text} ({valueType?.FullName})";
        }

        private void ToggleView(bool toggle) {
            var valueField = main.Q<PropertyField>("GenericValue");
            var viewBtn = main.Q<Button>("ViewButton");
            var bg = viewBtn.Q<VisualElement>("BG");

            if (!toggle || property.boxedValue == null) {
                valueField.style.display = DisplayStyle.None;
                bg.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent("d_scenevis_visible").image as Texture2D);
                property.isExpanded = false;
            }
            else {
                valueField.style.display = DisplayStyle.Flex;
                bg.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent("d_scenevis_hidden").image as Texture2D);
                property.isExpanded = true;
            }
        }

        private void Select() {
            var selectBtn = main.Q<Button>("SelectButton");
            var valueField = main.Q<PropertyField>("GenericValue");

            CustomPickerWindow window = CustomPickerWindow.GetInstance();
            foreach (var type in options) {
                string typeName = $"{type.Name} ({type.FullName})";
                window.AddItem(typeName, () => {

                    var newValue = Activator.CreateInstance(type);

                    property.boxedValue = newValue;
                    property.serializedObject.ApplyModifiedProperties();

                    UpdateLabel();
                    ToggleView(true);

                    valueField.schedule.Execute(() => {
                        Foldout propertyFoldout = valueField.Q<Foldout>();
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
        }

        private void Remove() {
            property.boxedValue = null;
            UpdateLabel();
            ToggleView(false);
        }

        #endregion

        #region Bind/Unbind

        public void BindPropertyWithObjectType(SerializedProperty property, Type objectType, Type overrideType = null) {
            if (this.property != property) {
                return;
            }

            Unbind();

            SetOptions(objectType, overrideType);
            this.property = property;
            Rebuild();
        }

        public void BindProperty(SerializedProperty property, Type overrideType = null) {
            if (this.property != null) {
                return;
            }

            var fieldInfo = property.GetFieldInfo();
            SetOptions(fieldInfo.FieldType, overrideType);
            this.property = property;
            Rebuild();
        }

        public void Unbind() {
            UnbindElement();

            baseType = null;
            options.Clear();
            property = null;

            main.RemoveFromHierarchy();
        }

        public void SetOptions(Type type, Type overrideType = null) {
            options.Clear();
            if (type.IsValueType) {
                isValid = false;
                return;
            }

            baseType = type;

            if(overrideType != null && overrideType.IsAssignableFrom(baseType)) {
                baseType = overrideType;
            }

            if (baseType.IsGenericType) {
                baseType = type.GenericTypeArguments[0];
            }
            else if (baseType.IsArray) {
                baseType = baseType.GetElementType();
            }


            options.AddRange(TypeUtility.GetDerivedSerializableTypes(baseType));
            for (int i = options.Count - 1; i >= 0; i--) {
                if (!options[i].IsClass || options[i].IsAbstract) {
                    options.RemoveAt(i);
                }
            }

            if (!baseType.IsAbstract && !baseType.IsInterface) {
                options.Add(baseType);
            }

            isValid = true;
        }

        #endregion
    }
}
