using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.Editor {

    [UxmlElement]
    public partial class GenericListField : VisualElement {

        private const string styleSheetPath = "Packages/com.dk.utils.core/Editor/Styles/Main.uss";


        internal const string Header = "GLF_COPY";
        internal const string Separator = "||__TYPE__||";

        [SerializeField]
        private StyleSheet styleSheet;

        private List<Type> options = new List<Type>();
        public Type baseType;
        public bool isValid;
        public FieldInfo fieldInfo;

        public bool allowAddOrRemove {
            get {
                return listView.allowAdd && listView.allowRemove;
            }
            set {

                if (value != listView.allowRemove && listView.allowAdd) {
                    listView.allowAdd = value;
                    listView.allowRemove = value;
                    Rebuild();
                }
            }
        }

        public bool showSearchBar = true;
        public Func<string, object, bool> filter;

        public ListView listView { get; private set; }
        private ToolbarSearchField searchField;
        private Button searchToggle;
        private bool isSearchActive = false;

        private bool isExpanded; // Main toggle state

        private PropertyField defaultField;

        private SerializedObject serializedObject;
        private string propertyPath;

        private SerializedProperty property {
            get { return serializedObject?.FindProperty(propertyPath); }
            set {
                serializedObject = value?.serializedObject;
                propertyPath = value?.propertyPath;
            }
        }

        private IList allItems;
        private List<int> filteredItems = new List<int>();

        // custom
        public Func<VisualElement> makeCustomElement;
        public Action<VisualElement, SerializedProperty> bindCustomElement;
        public Action<VisualElement> unbindCustomElement;

        public GenericListField() {
            styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(styleSheetPath);

            defaultField = new PropertyField();
            InitializeListView();
        }

        #region ListView

        private void InitializeListView() {
            listView = new ListView();
            if (styleSheet != null) listView.styleSheets.Add(styleSheet);

            listView.makeHeader = CreateHeader;
            listView.makeItem = CreateElement;
            listView.bindItem = BindElement;
            listView.unbindItem = UnbindElement;

            listView.showAddRemoveFooter = false;
            listView.virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight;
            listView.reorderable = true;
            listView.style.flexGrow = 1;
            listView.style.flexShrink = 1;
            listView.style.height = Length.Percent(100);
            listView.itemsSource = filteredItems;
            listView.itemIndexChanged += OnReorder;

            style.marginTop = 2;
            style.marginBottom = 2;
            style.flexGrow = 1;
            style.flexShrink = 1;
        }

        private VisualElement CreateHeader() {
            VisualElement headerContainer = new VisualElement();
            headerContainer.name = "GenericListHeader";

            VisualElement header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            //header.style.marginBottom = 2;
            //header.style.marginTop = 2;
            header.style.marginLeft = -13;
            header.style.height = 16;

            headerContainer.Add(header);

            Button toggleButton = new Button();
            toggleButton.name = "ToggleButton";
            toggleButton.style.flexGrow = 1;
            toggleButton.style.flexDirection = FlexDirection.Row;
            toggleButton.RemoveFromClassList("unity-button");
            header.Add(toggleButton);

            VisualElement toggleImage = new VisualElement();
            toggleImage.name = "ToggleImage";
            toggleImage.style.width = 13;
            toggleImage.style.height = 13;
            toggleImage.style.marginLeft = 0;
            toggleImage.style.marginRight = 3;
            toggleButton.Add(toggleImage);
            toggleButton.clicked += ToggleList;

            Label label = new Label();
            label.name = "HeaderLabel";
            label.style.flexGrow = 1;
            label.style.unityTextAlign = TextAnchor.MiddleLeft;
            toggleButton.Add(label);

            TextField count = new TextField();
            count.name = "Count";
            count.style.maxWidth = 50;
            count.style.minWidth = 18;
            count.style.height = 18;
            count.style.marginRight = 2;
            count.SetEnabled(false);
            header.Add(count);

            searchToggle = VisualElementExtensions.CreateButton("SearchToggle", "Search Icon");
            searchToggle.text = "";
            searchToggle.clicked += OnToggleSearch;
            header.Add(searchToggle);

            Button addButton = VisualElementExtensions.CreateButton("AddButton", "d_CreateAddNew");
            addButton.clicked += OnAdd;
            header.Add(addButton);

            searchField = new ToolbarSearchField();
            searchField.placeholderText = "Search";
            searchField.style.flexGrow = 1;
            searchField.style.flexShrink = 1;
            searchField.style.width = Length.Auto();
            searchField.RegisterValueChangedCallback(e => Filter(e.newValue));
            headerContainer.Add(searchField);


            var manipulator = new ContextualMenuManipulator(evt => {

                evt.menu.AppendAction("Copy", _ => {

                    object value = null;
                    if (property.propertyType == SerializedPropertyType.ManagedReference) {
                        value = property?.managedReferenceValue;
                    }
                    else if(!property.isArray) {
                        value = property?.boxedValue;
                    }

                    if (value != null) {
                        string type = value.GetType().AssemblyQualifiedName;
                        string json = JsonUtility.ToJson(value);

                        EditorGUIUtility.systemCopyBuffer = $"{Header}{type}{Separator}{json}";
                    }
                    else {
                        EditorGUIUtility.systemCopyBuffer = string.Empty;
                    }

                });

                evt.menu.AppendAction("Paste", _ => {
                    var buffer = EditorGUIUtility.systemCopyBuffer;

                    if (string.IsNullOrEmpty(buffer))
                        return;

                    var parts = buffer.Split(new[] { Separator }, StringSplitOptions.None);

                    if (parts.Length != 2)
                        return;

                    string typeName = parts[0];
                    string json = parts[1];

                    if (!typeName.StartsWith(Header)) {
                        return;
                    }

                    var type = Type.GetType(typeName.Replace(Header, ""));

                    if (type == null) {
                        Debug.LogWarning($"Failed to resolve type: {typeName}");
                        return;
                    }

                    var serializedObjects = GetSelectedSerializedObjects();

                    foreach (var so in serializedObjects) {
                        var instance = Activator.CreateInstance(type);
                        JsonUtility.FromJsonOverwrite(json, instance);

                        // Optional: validate type compatibility
                        if (!fieldInfo.FieldType.IsAssignableFrom(type)) {
                            Debug.LogWarning($"Pasted type {type} is not assignable to {fieldInfo.FieldType}");
                            return;
                        }

                        var prop = so.FindProperty(property.propertyPath);
                        prop.managedReferenceValue = instance;

                        if (property.propertyType == SerializedPropertyType.ManagedReference || property.propertyType == SerializedPropertyType.ArraySize) {
                            property.managedReferenceValue = instance;
                        }
                        else {
                            property.boxedValue = instance;
                        }

                    }
                    UpdateAndDisposeSerializedObjects(serializedObjects);

                    Filter(string.Empty);
                });

                evt.menu.AppendAction("Paste as New Item", _ => {
                    var buffer = EditorGUIUtility.systemCopyBuffer;

                    if (string.IsNullOrEmpty(buffer))
                        return;

                    var parts = buffer.Split(new[] { Separator }, StringSplitOptions.None);

                    if (parts.Length != 2)
                        return;

                    string typeName = parts[0];
                    string json = parts[1];

                    var type = Type.GetType(typeName);

                    if (type == null) {
                        Debug.LogWarning($"Failed to resolve type: {typeName}");
                        return;
                    }

                    var serializedObjects = GetSelectedSerializedObjects();

                    foreach (var so in serializedObjects) {
                        var instance = Activator.CreateInstance(type);
                        JsonUtility.FromJsonOverwrite(json, instance);

                        // Optional: validate type compatibility
                        if (!baseType.IsAssignableFrom(type)) {
                            Debug.LogWarning($"Pasted type {type} is not assignable to {baseType}");
                            return;
                        }

                        var prop = so.FindProperty(property.propertyPath);

                        prop.arraySize++;
                        var element = prop.GetArrayElementAtIndex(prop.arraySize - 1);
                        element.boxedValue = instance;
                    }

                    UpdateAndDisposeSerializedObjects(serializedObjects);

                    Filter(string.Empty);
                });
            });



            headerContainer.AddManipulator(manipulator);
            headerContainer.userData = manipulator;

            return headerContainer;
        }

        private void OnToggleSearch() {
            isSearchActive = !isSearchActive;
            searchField.value = string.Empty;

            var bg = searchToggle.Q<VisualElement>("BG");
            var bg_name = isSearchActive ? "Search On Icon" : "Search Icon";
            if (bg != null) bg.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent(bg_name).image as Texture2D);

            UpdateSearch();
        }

        private VisualElement CreateElement() {
            if(makeCustomElement != null) {
                return makeCustomElement?.Invoke();
            }

            VisualElement element = new VisualElement();

            VisualElement header = new VisualElement();
            header.style.marginTop = 3;
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            element.Add(header);

            VisualElement dragHandle = new VisualElement();
            dragHandle.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent("d_MoveTool").image as Texture2D);
            dragHandle.style.width = 12;
            dragHandle.style.height = 12;
            dragHandle.style.marginLeft = 3;
            header.Add(dragHandle);

            Button viewBtn = VisualElementExtensions.CreateButton("ViewButton", "d_scenevis_hidden");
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
            iconField.name ="IconField";
            iconField.style.width = 15;
            iconField.style.height = 15;
            iconField.style.flexShrink = 0;
            selectBtn.Insert(0, iconField);

            header.Add(selectBtn);

            Button removeBtn = VisualElementExtensions.CreateButton("RemoveButton", "CrossIcon");
            header.Add(removeBtn);

            PropertyField propertyField = new PropertyField();
            propertyField.name = "Value";
            propertyField.style.flexGrow = 1;
            propertyField.style.marginBottom = 5;
            element.Add(propertyField);

            var validPropBg = propertyField.style.backgroundColor;
            propertyField.RegisterValueChangeCallback((e) => {
                if (!SerializedPropertyUtility.IsPropertyValid(e.changedProperty) || e.changedProperty.boxedValue == null || baseType.IsAssignableFrom(e.changedProperty.boxedValue.GetType())) {
                    propertyField.style.backgroundColor = validPropBg;
                }
                else {
                    propertyField.style.backgroundColor = Color.red;
                }
            });

            propertyField.style.backgroundColor = new Color(0f, 0f, 0f, 0.15f);
            propertyField.style.borderTopLeftRadius = 4f;
            propertyField.style.borderTopRightRadius = 4f;
            propertyField.style.borderBottomLeftRadius = 4f;
            propertyField.style.borderBottomRightRadius = 4f;
            propertyField.style.marginTop = 2f;
            propertyField.style.paddingTop = 4f;
            propertyField.style.paddingBottom = 6f;
            propertyField.style.paddingLeft = 15f;
            propertyField.style.paddingRight = 8f;

            return element;
        }

        private void OnAdd() {
            var addButton = listView.Q<Button>("AddButton");
            SetPropertyValueType(addButton, null, -1);
        }

        

        private void ToggleList() {
            ToggleList(!isExpanded);
        }

        private void ToggleList(bool enable) {
            VisualElement container = listView.Q<ScrollView>();
            VisualElement toggleImage = listView.Q<VisualElement>("ToggleImage");

            if (container == null || toggleImage == null) return;

            isExpanded = enable;
            if (property != null) {
                property.isExpanded = enable;
                property.serializedObject.ApplyModifiedProperties();
            }

            container.style.display = enable ? DisplayStyle.Flex : DisplayStyle.None;
            toggleImage.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent(enable ? "IN Foldout on" : "IN Foldout").image as Texture2D);

            if (enable) {
                if (isSearchActive) {
                    return;
                }
                ResetSearch();
            }
            else if (!enable) {
                ResetSearch();
            }
            UpdateSearch();
        }

        private void SetElementVisibility(PropertyField propertyField, Button viewBtn, SerializedProperty property, bool visible) {
            VisualElement bg = viewBtn.Q<VisualElement>("BG");
            if (visible) {
                propertyField.style.display = DisplayStyle.Flex;
                if (bg != null) bg.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent("d_scenevis_visible").image as Texture2D);
                property.isExpanded = true;
                propertyField.BindProperty(property);
                propertyField.MarkDirtyRepaint();
                propertyField.RegisterCallbackOnce<GeometryChangedEvent>(e => {
                    if (propertyField.ElementAt(0) is Foldout foldout) {
                        foldout.Q<Toggle>().Q<VisualElement>().style.height = 0;
                    }
                });
            }
            else {
                propertyField.Unbind();
                property.isExpanded = false;
                propertyField.style.display = DisplayStyle.None;
                if (bg != null) bg.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent("d_scenevis_hidden").image as Texture2D);
            }
        }

        #endregion

        #region Bind/Unbind

        public void BindProperty(SerializedProperty property, Type overrideType = null) {
            // Check if it's the same property to prevent redundant re-binds
            if (this.property != null && this.property.propertyPath == property.propertyPath) return;

            if (this.property != null) {
                Unbind();
            }

            fieldInfo = property.GetFieldInfo();
            if (fieldInfo == null) {
                isValid = false;
                return;
            }

            SetOptions(fieldInfo.FieldType, overrideType);
            this.property = property;
            this.isExpanded = property.isExpanded;

            Rebuild();
        }

        public void Unbind() {
            if (property != null) {
                property.isExpanded = isExpanded;
            }

            fieldInfo = null;
            isExpanded = false;
            baseType = null;
            property = null;
            allItems = null;
            filteredItems.Clear();
            isSearchActive = false;
            searchField.value = string.Empty;
            options.Clear();
            Rebuild();
        }

        private void Rebuild() {
            defaultField.RemoveFromHierarchy();
            listView.RemoveFromHierarchy();

            listView.Q<VisualElement>("GenericListHeader").Q<Button>("AddButton").SetEnabled(options.Count > 0 && listView.allowAdd);

            searchToggle.style.display = showSearchBar ? DisplayStyle.Flex : DisplayStyle.None;

            if (property == null) {
                defaultField.Unbind();
            }
            else {
                if (!isValid) {
                    defaultField.BindProperty(property);
                    Add(defaultField);
                    return;
                }
                Bind();
            }
            UpdateSearch();
        }

        private void ResetSearch() {
            searchField.value = string.Empty;
            isSearchActive = false;
        }

        private void UpdateSearch() {
            if (!showSearchBar || !isSearchActive) {
                searchField.value = string.Empty;
                searchField.style.display = DisplayStyle.None;
            }
            else {
                searchField.style.display = DisplayStyle.Flex;
                ToggleList(true);
            }
            Filter(searchField.value);
        }

        private int GetActualIndex(int listIndex) {
            if (filteredItems != null && filteredItems.Count > listIndex && listIndex >= 0)
                return filteredItems[listIndex];

            return listIndex;
        }

        private void Filter(string query) {
            filteredItems.Clear();

            if (property == null) {
                RebuildListView();
                return;
            }

            if (string.IsNullOrEmpty(query)) {
                for (int i = 0; i < property.arraySize; i++) {
                    filteredItems.Add(i);
                }

                RebuildListView(true);
                return;
            }


            if (filter != null) {
                for (int i = 0; i < allItems.Count; i++) {
                    if (filter(query, allItems[i])) {
                        filteredItems.Add(i);
                    }
                }
            }
            else {
                for (int i = 0; i < property.arraySize; i++) {
                    if (string.IsNullOrEmpty(query)) {
                        filteredItems.Add(i);
                    }
                    else {
                        var arrayElement = property.GetArrayElementAtIndex(i);
                        string name = arrayElement.FindPropertyRelative("name")?.stringValue;

                        if (string.IsNullOrEmpty(name)) {
                            if (arrayElement.isArray) {
                                name = arrayElement.GetFieldInfo().FieldType.Name;
                            }
                            else {
                                name = arrayElement.boxedValue?.GetType().Name;
                            }
                        }

                        if (string.IsNullOrEmpty(name) || name.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0) {
                            continue;
                        }

                        filteredItems.Add(i);
                    }
                }
            }

            RebuildListView(false);
        }

        private void OnReorder(int oldIndex, int newIndex) {

            var serializedObjects = GetSelectedSerializedObjects();

            foreach (var so in serializedObjects) {
                var prop = so.FindProperty(property.propertyPath);
                prop.MoveArrayElement(oldIndex, newIndex);
            }

            UpdateAndDisposeSerializedObjects(serializedObjects);
        }

        private void RebuildListView(Nullable<bool> reoderable = null) {
            var canReorder = reoderable ?? listView.reorderable;
            if (listView.reorderable != canReorder)
                listView.reorderable = canReorder;

            listView.itemsSource = filteredItems;
            listView.Rebuild();
        }

        private void Bind() {
            this.AddTracker(property, _ => TrackProperty(this.property));
            Add(listView);

            // Sync current isExpanded state from property
            isExpanded = property.isExpanded;
            TrackProperty(property);

            allItems = listView.itemsSource;
            ResetSearch();
        }

        private void TrackProperty(SerializedProperty property) {
            TextField count = listView.Q<TextField>("Count");
            var label = listView.Q<Label>("HeaderLabel");
            var toggleImage = listView.Q<VisualElement>("ToggleImage");
            VisualElement container = listView.Q<ScrollView>();

            if (toggleImage != null)
                toggleImage.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent(isExpanded ? "IN Foldout on" : "IN Foldout").image as Texture2D);

            if (label != null) label.text = property.displayName;
            if (count != null) count.value = property.arraySize.ToString();

            //listView.itemsSource = GetArrayElements(property);
            Filter(searchField.value);

            // Sync visual container state
            if (container != null)
                container.style.display = isExpanded ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private IList GetArrayElements(SerializedProperty arrayProperty) {
            List<SerializedProperty> elements = new List<SerializedProperty>();
            for (int i = 0; i < arrayProperty.arraySize; i++) {
                elements.Add(arrayProperty.GetArrayElementAtIndex(i));
            }
            return elements;
        }

        private void BindElement(VisualElement element, int index) {
            int actualIndex = GetActualIndex(index);

            PropertyField itemField = element.Q<PropertyField>("Value");
            SerializedProperty itemProperty = property.GetArrayElementAtIndex(actualIndex);

            if(bindCustomElement != null) {
                bindCustomElement?.Invoke(element, itemProperty);
                return;
            }

            itemField.BindProperty(itemProperty);

            Button viewBtn = element.Q<Button>("ViewButton");
            Button selectBtn = element.Q<Button>("SelectButton");
            Label selectBtnLabel = element.Q<Label>("SelectButtonLabel");
            VisualElement iconField = selectBtn.Q<VisualElement>("IconField");

            var itemNameProperty = itemProperty.boxedValue != null ? itemProperty.FindPropertyRelative("name") : null;

            void UpdateSelectButtonText(SerializedProperty itemNameProperty) {
                var selectBtnText = itemProperty.boxedValue == null ? "Null" : TypeUtility.GetNiceTypeName(itemProperty.boxedValue.GetType());
                Texture2D icon = null;

                if (itemNameProperty != null) {
                    var itemName = string.IsNullOrEmpty(itemNameProperty.stringValue) ? "No Name" : itemNameProperty.stringValue;
                    selectBtnText = $"{itemName} ({selectBtnText})";
                } else if(itemProperty.boxedValue is UnityEngine.Object unityObject) {
                    selectBtnText = $"{unityObject.name} {selectBtnText}";
                    if (EditorUtility.IsPersistent(unityObject)) {
                        var assetPath = AssetDatabase.GetAssetPath(unityObject);
                        selectBtnText = $"{selectBtnText} <color=#888888>({assetPath}</color>)";
                        icon = AssetDatabase.GetCachedIcon(assetPath) as Texture2D;
                    }

                }

                if(icon == null) {
                    iconField.Hide();
                }
                else {
                    iconField.style.backgroundImage = icon;
                    iconField.Show();
                }

                selectBtn.text = "";
                selectBtnLabel.text = selectBtnText;
                selectBtn.tooltip = string.Join('\n', selectBtnText.Split(" "));
                selectBtn.SetEnabled(options.Count > 1);

                if(options.Count>1) selectBtn.Q<VisualElement>("BG").Show();
                else selectBtn.Q<VisualElement>("BG").Hide();

                viewBtn.SetEnabled(itemProperty.boxedValue != null);
            }

            UpdateSelectButtonText(itemNameProperty);
            if (itemNameProperty != null) {
                selectBtn.AddTracker(itemNameProperty, UpdateSelectButtonText);
            }


            EventCallback<ClickEvent> OnSelect = (e) => {
                SetPropertyValueType(selectBtn, itemProperty, actualIndex);
            };

            selectBtn.RegisterCallback(OnSelect);
            selectBtn.userData = OnSelect;

            Button removeBtn = element.Q<Button>("RemoveButton");
            EventCallback<ClickEvent> removeAction = (evt) => {

                var serializedObjects = GetSelectedSerializedObjects();
                foreach (var so in serializedObjects) {
                    var prop = so.FindProperty(property.propertyPath);

                    prop.DeleteArrayElementAtIndex(actualIndex);
                }
                UpdateAndDisposeSerializedObjects(serializedObjects);
            };

            removeBtn.RegisterCallback(removeAction);
            removeBtn.userData = removeAction;
            removeBtn.SetEnabled(listView.allowRemove);

            EventCallback<ClickEvent> toggleView = (e) => SetElementVisibility(itemField, viewBtn, itemProperty, itemField.style.display == DisplayStyle.None);

            viewBtn.RegisterCallback(toggleView);
            viewBtn.userData = toggleView;

            var manipulator = new ContextualMenuManipulator(evt => {
                int actualIndex = GetActualIndex(index);
                var itemProperty = property.GetArrayElementAtIndex(actualIndex);

                evt.menu.AppendAction("Copy", _ => {
                    var value = itemProperty.boxedValue;
                    if (value != null) {
                        string type = value.GetType().AssemblyQualifiedName;
                        string json = JsonUtility.ToJson(value);

                        EditorGUIUtility.systemCopyBuffer = $"{type}{Separator}{json}";
                    }
                    else {
                        EditorGUIUtility.systemCopyBuffer = string.Empty;
                    }

                });

                evt.menu.AppendAction("Paste", _ => {
                    var buffer = EditorGUIUtility.systemCopyBuffer;

                    if (string.IsNullOrEmpty(buffer))
                        return;

                    var parts = buffer.Split(new[] { Separator }, StringSplitOptions.None);

                    if (parts.Length != 2)
                        return;

                    string typeName = parts[0];
                    string json = parts[1];

                    var type = Type.GetType(typeName);

                    if (type == null) {
                        Debug.LogWarning($"Failed to resolve type: {typeName}");
                        return;
                    }

                    var serializedObjects = GetSelectedSerializedObjects();

                    foreach (var so in serializedObjects) {
                        var instance = Activator.CreateInstance(type);
                        JsonUtility.FromJsonOverwrite(json, instance);

                        // Optional: validate type compatibility
                        if (!baseType.IsAssignableFrom(type)) {
                            Debug.LogWarning($"Pasted type {type} is not assignable to {baseType}");
                            return;
                        }

                        var prop = so.FindProperty(property.propertyPath);

                        var element = prop.GetArrayElementAtIndex(actualIndex);
                        element.boxedValue = instance;
                    }

                    UpdateAndDisposeSerializedObjects(serializedObjects);

                    listView.RefreshItem(index);
                });
            });

            element.AddManipulator(manipulator);
            element.userData = manipulator;


            // Maintain element visibility per original logic
            SetElementVisibility(itemField, viewBtn, itemProperty, itemProperty.isExpanded);
        }

        private void SetPropertyValueType(VisualElement element, SerializedProperty itemProperty, int index) {

            if (options.Count == 1) {
                var type = options[0];
                HandleTypeSelection(element, itemProperty, index, type);
                return;
            }

            CustomPickerWindow window = CustomPickerWindow.GetInstance();

            if(options.Count == 0) {
                window.AddItem("No concrete class Found", null);
            }
            else {
                foreach (var type in options) {
                    string typeName = $"{TypeUtility.GetNiceTypeName(type)} ({type.FullName})";
                    window.AddItem(typeName, () => HandleTypeSelection(element, itemProperty, index, type));
                }
            }

            window.Show(element.worldBound, title: $"Select {property.displayName} Type");
        }

        private void HandleTypeSelection(VisualElement visualElement, SerializedProperty itemProperty, int index, Type type) {
            bool addNew = index == -1;

            var serializedObjects = GetSelectedSerializedObjects();
            if (type.IsGenericType) {
                var args = type.GetGenericArguments();
                if (args.Length != 1)
                    return;

                
                Type genericParam = args[0];
                Type[] constraints = genericParam.GetGenericParameterConstraints();

                Type baseType = constraints.Length > 0 ? constraints[0] : typeof(object);

                var validTypes = TypeCache
                    .GetTypesDerivedFrom(baseType)
                    .Where(t => !t.IsAbstract && !t.IsGenericType)
                    .ToList();

                if (!baseType.IsAbstract && !baseType.IsGenericType) {
                    validTypes.Insert(0, baseType);
                }

                if (validTypes.Count == 1) {
                    type = type.MakeGenericType(validTypes[0]);

                } else {
                    CustomPickerWindow paramsWindow = CustomPickerWindow.GetInstance();

                    if (validTypes.Count == 0) {
                        paramsWindow.AddItem("No concrete class Found", null);
                    }
                    else {
                        foreach (var genericType in validTypes) {
                            string typeName = $"{TypeUtility.GetNiceTypeName(genericType)} ({genericType.FullName})";
                            paramsWindow.AddItem(typeName, async () => {

                                var targetType = type.MakeGenericType(genericType);
                                SetPropertyValue(visualElement, index, targetType);
                            });
                        }
                    }

                    paramsWindow.Show(visualElement.worldBound, title: $"Select {property.displayName} Type");
                    return;
                }
            }

            SetPropertyValue(visualElement, index, type);
        }

        private void AddNewItem() {

            var serializedObjects = GetSelectedSerializedObjects();

            foreach (var so in serializedObjects) {
                var prop = so.FindProperty(property.propertyPath);
                prop.arraySize++;
                prop.isExpanded = true;
            }

            UpdateAndDisposeSerializedObjects(serializedObjects);
        }

        private async void SetPropertyValue(VisualElement visualElement, int index, Type type) {
            bool newItem = index == -1;

            var serializedObjects = GetSelectedSerializedObjects();
            var isReferencedObject = typeof(ScriptableObject).IsAssignableFrom(type);
            object objectValue = null;
            if (isReferencedObject) {
                try {
                    objectValue = await SelectScriptableObject(visualElement, type);
                } catch (Exception e) {
                    return;
                }
            }

            if(index == -1) {
                AddNewItem();
            }

            foreach (var so in serializedObjects) {
                var prop = so.FindProperty(property.propertyPath);
                var targetIndex = newItem ? prop.arraySize - 1 : index;
                var element = prop.GetArrayElementAtIndex(targetIndex);

                element.boxedValue = isReferencedObject ? objectValue : Activator.CreateInstance(type);
            }

            UpdateAndDisposeSerializedObjects(serializedObjects);

            if (newItem) {
                isExpanded = true;

                ResetSearch();
                UpdateSearch();

                listView.ScrollToItem(listView.itemsSource.Count - 1);
            }
            else {
                listView.RefreshItem(index);
            }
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

            foreach(var assetPath in paths) {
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

        private void UnbindElement(VisualElement element, int index) {
            if (unbindCustomElement != null) {
                unbindCustomElement?.Invoke(element);
                return;
            }

            element.Q<PropertyField>("Value").Unbind();
            UnregisterCallbackFromUserData(element.Q<Button>("SelectButton"));
            UnregisterCallbackFromUserData(element.Q<Button>("RemoveButton"));
            UnregisterCallbackFromUserData(element.Q<Button>("ViewButton"));

            if (element.userData is ContextualMenuManipulator manipulator) {
                element.RemoveManipulator(manipulator);
                element.userData = null;
            }
        }

        private void UnregisterCallbackFromUserData(Button btn) {
            btn.RemoveTracker();
            if (btn?.userData is EventCallback<ClickEvent> cb) {
                btn.UnregisterCallback(cb);
                btn.userData = null;
            }
        }

        public void SetOptions(Type type, Type overrideType) {
            options.Clear();
            baseType = null;

            if (type.IsArray) baseType = type.GetElementType();
            else if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>)) baseType = type.GetGenericArguments()[0];

            if (baseType == null || baseType.IsValueType) { isValid = false; return; }
            if (overrideType != null && baseType.IsAssignableFrom(overrideType)) baseType = overrideType;

            options.AddRange(TypeUtility.GetDerivedSerializableTypes(baseType));
            options.RemoveAll(t => !t.IsClass || t.IsAbstract);
            if (!baseType.IsAbstract && !baseType.IsInterface) options.Add(baseType);



            isValid = true;
        }

        #endregion

        #region SerializedObjects

        private List<SerializedObject> GetSelectedSerializedObjects() {
            var serializedObjects = new List<SerializedObject>();

            if (property == null) {
                return serializedObjects;
            }

            foreach (var target in property.serializedObject.targetObjects) {
                if (target != property.serializedObject.targetObject) {
                    serializedObjects.Add(new SerializedObject(target));
                }
                else {
                    serializedObjects.Add(property.serializedObject);
                }
            }

            return serializedObjects;
        }

        private void UpdateAndDisposeSerializedObjects(List<SerializedObject> serializedObjects) {
            foreach (var so in serializedObjects) {
                if (so.targetObject == property.serializedObject.targetObject) {
                    continue;
                }

                so.ApplyModifiedProperties();
                so.Dispose();
            }

            property.serializedObject.ApplyModifiedProperties();
        }

        #endregion
    }
}