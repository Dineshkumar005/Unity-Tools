using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using static UnityEngine.Audio.ProcessorInstance.AvailableData;

namespace Dk_Utils.EditorTools {

    [UxmlElement]
    public partial class GenericListField : VisualElement {

        internal const string Header = "GLF_COPY";
        internal const string Separator = "||__TYPE__||";

        [SerializeField]
        private StyleSheet styleSheet;

        private List<Type> options = new List<Type>();
        public Type baseType;
        public bool isValid;
        public FieldInfo fieldInfo;

        public bool showSearchBar = true;
        public Func<string, object, bool> filter;

        public ListView listView { get; private set; }
        private ToolbarSearchField searchField;
        private Button searchToggle;
        private bool isSearchActive = false;

        private bool isExpanded; // Main toggle state

        private PropertyField defaultField;
        private SerializedProperty property;

        private IList allItems;
        private List<int> filteredItems = new List<int>();

        public GenericListField() {
            styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/ThirdParty/Dk_Utils/Editor/Main.uss");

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
            //listView.style.marginTop = 2;
            //listView.style.marginBottom = 2;
            listView.virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight;
            listView.reorderable = true;
            listView.style.flexGrow = 1;
            listView.style.flexShrink = 1;
            listView.style.height = Length.Percent(100);
            listView.itemsSource = filteredItems;
            listView.itemIndexChanged += OnReorder;

            style.flexGrow = 1;
            style.flexShrink = 1;
        }

        private VisualElement CreateHeader() {
            VisualElement headerContainer = new VisualElement();

            VisualElement header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            //header.style.marginBottom = 2;
            //header.style.marginTop = 2;
            header.style.marginLeft = -13;
            header.style.height = 18;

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
                    if(property.propertyType == SerializedPropertyType.ManagedReference || property.propertyType == SerializedPropertyType.ArraySize) {
                        value = property?.managedReferenceValue;
                    }
                    else {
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
            VisualElement element = new VisualElement();

            VisualElement header = new VisualElement();
            header.style.marginTop = 5;
            header.style.flexDirection = FlexDirection.Row;
            element.Add(header);

            VisualElement dragHandle = new VisualElement();
            dragHandle.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent("d_MoveTool").image as Texture2D);
            dragHandle.style.width = 12;
            dragHandle.style.height = 12;
            dragHandle.style.marginTop = 3;
            dragHandle.style.marginLeft = 3;
            header.Add(dragHandle);

            Button viewBtn = VisualElementExtensions.CreateButton("ViewButton", "d_scenevis_hidden");
            header.Add(viewBtn);

            Button selectBtn = VisualElementExtensions.CreateButton("SelectButton", "icon dropdown");
            selectBtn.style.alignItems = Align.FlexEnd;
            selectBtn.style.justifyContent = Justify.FlexStart;
            selectBtn.style.height = 18;
            selectBtn.style.flexGrow = 1;
            selectBtn.style.unityTextAlign = TextAnchor.MiddleLeft;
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
                if (e.changedProperty.boxedValue == null || baseType.IsAssignableFrom(e.changedProperty.boxedValue.GetType())) {
                    propertyField.style.backgroundColor = validPropBg;
                }
                else {
                    propertyField.style.backgroundColor = Color.red;
                }
            });

            return element;
        }

        private void OnAdd() {
            var addButton = listView.Q<Button>("AddButton");
            CustomPickerWindow window = CustomPickerWindow.GetInstance();
            foreach (var type in options) {
                string typeName = $"{TypeUtility.GetNiceTypeName(type)} ({type.FullName})";
                window.AddItem(typeName, () => {
                    if(type.IsGenericType) {
                        var args = type.GetGenericArguments();
                        if (args.Length != 1)
                            return;

                        CustomPickerWindow paramsWindow = CustomPickerWindow.GetInstance();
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

                        foreach (var genericType in validTypes) {
                            string typeName = $"{TypeUtility.GetNiceTypeName(genericType)} ({genericType.FullName})";
                            paramsWindow.AddItem(typeName, () => {
                                AddNewItem(type.MakeGenericType(genericType));
                            });
                        }

                        paramsWindow.Show(addButton.worldBound, title: $"Select {property.displayName} Type");
                        return;
                    }

                    AddNewItem(type);
                });
            }
            window.Show(addButton.worldBound, title: $"Select {property.displayName} Type");
        }

        private void AddNewItem(Type type) {
            isExpanded = true;

            var serializedObjects = GetSelectedSerializedObjects();

            foreach (var so in serializedObjects) {
                var prop = so.FindProperty(property.propertyPath);

                var newValue = type == typeof(string) ? string.Empty : Activator.CreateInstance(type);
                prop.arraySize++;
                prop.GetArrayElementAtIndex(prop.arraySize - 1).boxedValue = newValue;
                prop.isExpanded = true;
            }
            UpdateAndDisposeSerializedObjects(serializedObjects);

            //property.isExpanded = true; // Set expanded so it's visible when added
            //property.serializedObject.ApplyModifiedProperties();
            ResetSearch();
            UpdateSearch();

            listView.ScrollToItem(property.arraySize - 1);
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
                    if(propertyField.ElementAt(0) is Foldout foldout) {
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

            if(this.property != null) {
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
            if (filteredItems != null && filteredItems.Count > 0)
                return filteredItems[listIndex];

            return listIndex;
        }


        private void Filter(string query) {
            filteredItems.Clear();

            if(property == null) {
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
            listView.reorderable = reoderable ?? listView.reorderable;
            listView.Rebuild();
        }

        private void Bind() {
            this.AddTracker(property, _ => TrackProperty(property));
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

            listView.itemsSource = GetArrayElements(property);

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

            itemField.BindProperty(itemProperty);

            Button selectBtn = element.Q<Button>("SelectButton");
            selectBtn.text = itemProperty.boxedValue == null ? "Null" : TypeUtility.GetNiceTypeName(itemProperty.boxedValue.GetType());

            EventCallback<ClickEvent> OnSelect = (e) => {
                SetPropertyValueType(selectBtn, itemProperty, index);
            };

            selectBtn.RegisterCallback(OnSelect);
            selectBtn.userData = OnSelect;

            Button removeBtn = element.Q<Button>("RemoveButton");
            EventCallback<ClickEvent> removeAction = (evt) => {

                var serializedObjects = GetSelectedSerializedObjects();
                foreach (var so in serializedObjects) {
                    var prop = so.FindProperty(property.propertyPath);

                    prop.DeleteArrayElementAtIndex(index);
                }
                UpdateAndDisposeSerializedObjects(serializedObjects);
            };

            removeBtn.RegisterCallback(removeAction);
            removeBtn.userData = removeAction;

            var viewBtn = element.Q<Button>("ViewButton");
            EventCallback<ClickEvent> toggleView = (e) => SetElementVisibility(itemField, viewBtn, itemProperty, itemField.style.display == DisplayStyle.None);

            viewBtn.RegisterCallback(toggleView);
            viewBtn.userData = toggleView;

            var manipulator = new ContextualMenuManipulator(evt =>
            {
                int actualIndex = GetActualIndex(index);
                var itemProperty = property.GetArrayElementAtIndex(actualIndex);

                evt.menu.AppendAction("Copy", _ =>
                {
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

                evt.menu.AppendAction("Paste", _ =>
                {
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

                        var element = prop.GetArrayElementAtIndex(index);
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
            CustomPickerWindow window = CustomPickerWindow.GetInstance();
            foreach (var type in options) {
                string typeName = $"{TypeUtility.GetNiceTypeName(type)} ({type.FullName})";
                window.AddItem(typeName, () => {
                    if (type.IsGenericType) {
                        var args = type.GetGenericArguments();
                        if (args.Length != 1)
                            return;

                        CustomPickerWindow paramsWindow = CustomPickerWindow.GetInstance();
                        Type genericParam = args[0];
                        Type[] constraints = genericParam.GetGenericParameterConstraints();

                        Type baseType = constraints.Length > 0 ? constraints[0] : typeof(object);

                        var validTypes = TypeCache
                            .GetTypesDerivedFrom(baseType)
                            .Where(t => !t.IsAbstract && !t.IsGenericType)
                            .ToList();

                        if(!baseType.IsAbstract && !baseType.IsGenericType) {
                            validTypes.Insert(0, baseType);
                        }

                        foreach (var genericType in validTypes) {
                            string typeName = $"{TypeUtility.GetNiceTypeName(genericType)} ({genericType.FullName})";
                            paramsWindow.AddItem(typeName, () => {

                                var serializedObjects = GetSelectedSerializedObjects();
                                foreach (var so in serializedObjects) {
                                    var prop = so.FindProperty(property.propertyPath);

                                    var element = prop.GetArrayElementAtIndex(index);
                                    element.boxedValue = Activator.CreateInstance(type.MakeGenericType(genericType));

                                    so.ApplyModifiedProperties();
                                }

                                UpdateAndDisposeSerializedObjects(serializedObjects);

                                listView.RefreshItem(index);
                            });
                        }

                        paramsWindow.Show(element.worldBound, title: $"Select {property.displayName} Type");
                        return;
                    }

                    var serializedObjects = GetSelectedSerializedObjects();

                    foreach (var so in serializedObjects) {
                        var prop = so.FindProperty(property.propertyPath);


                        var element = prop.GetArrayElementAtIndex(index);
                        element.boxedValue = Activator.CreateInstance(type);
                    }

                    UpdateAndDisposeSerializedObjects(serializedObjects);

                    listView.RefreshItem(index);
                });

                window.Show(element.worldBound, title: $"Select {property.displayName} Type");
            }
        }

        private void UnbindElement(VisualElement element, int index) {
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

            if(property == null) {
                return serializedObjects;
            }

            foreach(var target in property.serializedObject.targetObjects) {
                if(target != property.serializedObject.targetObject) {
                    serializedObjects.Add(new SerializedObject(target));
                }
                else {
                    serializedObjects.Add(property.serializedObject);
                }
            }

            return serializedObjects;
        }

        private void UpdateAndDisposeSerializedObjects(List<SerializedObject> serializedObjects) {
            foreach(var so in serializedObjects) {
                if(so.targetObject == property.serializedObject.targetObject) {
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