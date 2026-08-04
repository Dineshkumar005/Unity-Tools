using Codice.CM.Common.Serialization.Replication;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SearchService;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.Editor {

    [UxmlElement]
    public partial class GenericField : VisualElement {

        private const string styleSheetPath = "Packages/com.dk.utils.core/Editor/Styles/Main.uss";

        [SerializeField]
        private StyleSheet styleSheet;

        private List<Type> options = new List<Type>();
        public Type baseType = null;
        public bool isValid;

        private VisualElement main;
        private PropertyField defaultField;
        private SerializedProperty property;

        public GenericField() {
            styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(styleSheetPath);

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

            Button selectBtn = VisualElementExtensions.CreateButton("SelectButton", "icon dropdown");
            selectBtn.style.alignItems = Align.FlexEnd;
            selectBtn.style.justifyContent = Justify.FlexStart;
            selectBtn.style.height = 18;
            selectBtn.style.flexGrow = 1;
            selectBtn.style.paddingLeft = 2;
            selectBtn.style.unityTextAlign = TextAnchor.MiddleLeft;
            selectBtn.style.flexDirection = FlexDirection.Row;

            VisualElement selectBtnFill = new Label();
            selectBtnFill.name = "SelectButtonLabel";
            selectBtnFill.style.flexGrow = 1;
            selectBtnFill.style.flexShrink = 1;
            selectBtn.Insert(0, selectBtnFill);

            VisualElement iconField = new VisualElement();
            iconField.name = "IconField";
            iconField.style.width = 15;
            iconField.style.height = 15;
            iconField.style.flexShrink = 0;
            selectBtn.Insert(0, iconField);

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

            if (property == null) {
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
            var selectBtnLabel = selectBtn.Q<Label>("SelectButtonLabel");
            var iconField = selectBtn.Q<VisualElement>("IconField");
            var viewBtn = main.Q<Button>("ViewButton");
            var label = main.Q<Label>("MainLabel");

            label.text = ObjectNames.NicifyVariableName(property.displayName);


            var selectBtnText = property.boxedValue == null ? "Null" : TypeUtility.GetNiceTypeName(property.boxedValue.GetType());
            Texture2D icon = null;

            var itemNameProperty = property.boxedValue != null ? property.FindPropertyRelative("name") : null;

            if (itemNameProperty != null) {
                var itemName = string.IsNullOrEmpty(itemNameProperty.stringValue) ? "No Name" : itemNameProperty.stringValue;
                selectBtnText = $"{itemName} ({selectBtnText})";
            }
            else if (property.boxedValue is UnityEngine.Object unityObject) {
                selectBtnText = $"{unityObject.name} {selectBtnText}";
                if (EditorUtility.IsPersistent(unityObject)) {
                    var assetPath = AssetDatabase.GetAssetPath(unityObject);
                    selectBtnText = $"{selectBtnText} <color=#888888>({assetPath}</color>)";
                    icon = AssetDatabase.GetCachedIcon(assetPath) as Texture2D;
                }

            }

            if (icon == null) {
                iconField.Hide();
            }
            else {
                iconField.style.backgroundImage = icon;
                iconField.Show();
            }

            selectBtn.text = "";
            selectBtnLabel.text = selectBtnText;
            selectBtn.tooltip = string.Join('\n', selectBtnText.Split(" "));
            viewBtn.SetEnabled(property.boxedValue != null);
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

        private async void Select() {
            var selectBtn = main.Q<Button>("SelectButton");
            var valueField = main.Q<PropertyField>("GenericValue");

            CustomPickerWindow window = CustomPickerWindow.GetInstance();
            foreach (var type in options) {
                string typeName = $"{type.Name} ({type.FullName})";
                window.AddItem(typeName, async () => {

                    if ((typeof(ScriptableObject).IsAssignableFrom(type))){
                        try {
                            property.boxedValue = await SelectScriptableObject(selectBtn, type);
                        }
                        catch (Exception e) {
                            return;
                        }
                    }
                    else {
                        var newValue = Activator.CreateInstance(type);
                        property.boxedValue = newValue;
                    }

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

        private async Task<object> SelectScriptableObject(VisualElement visualElement, Type type) {
            CustomPickerWindow selectWindow = CustomPickerWindow.GetInstance();
            var paths = AssetUtility.GetAllAssetPathsOfType(type);
            object value = null;

            selectWindow.AddItem(
                name: "None",
                () => {
                    value = null;
                }
            );

            foreach (var assetPath in paths) {
                selectWindow.AddItem(
                        name: $"{System.IO.Path.GetFileName(assetPath)} <color=#888888>({assetPath}</color>)",
                        () => {
                            value = AssetDatabase.LoadAssetAtPath(assetPath, type);
                        },
                        icon: AssetDatabase.GetCachedIcon(assetPath) as Texture2D
                    );
            }

            selectWindow.Show(visualElement.worldBound, title: $"Select {TypeUtility.GetNiceTypeName(type)}");
            var selectTask = selectWindow.GetTaskAsync();
            await selectTask;
            if (!selectTask.IsCompletedSuccessfully) {
                throw new Exception("No Options Selected");
            }
            return value;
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

            if (overrideType != null && overrideType.IsAssignableFrom(baseType)) {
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
