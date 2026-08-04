using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.Remoting.Messaging;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.Editor {

    [UxmlElement]
    public partial class SelectFromField : VisualElement {


        internal class OptionInfo {
            public string name;
            public int index;
            public SerializedProperty property;
        }

        private VisualElement singleSelectionField;
        private ListView multiSelectionField;

        private SerializedProperty sourceProperty;
        private SerializedProperty property;
        private bool isBind;

        private List<int> filteredItems = new List<int>();
        private bool isExpanded;
        private bool isSearchActive;
        private bool showSearchBar = true;

        private VisualElement propertyTrackerHolder;
        private VisualElement sourcePropertyTrackerHolder;

        public SelectFromField() {

            singleSelectionField = CreateSingleSelectionElement();
            multiSelectionField = CreateList();

            propertyTrackerHolder = new VisualElement();
            sourcePropertyTrackerHolder = new VisualElement();

            propertyTrackerHolder.style.width = 0;
            propertyTrackerHolder.style.height = 0;
            sourcePropertyTrackerHolder.style.width = 0;
            sourcePropertyTrackerHolder.style.height = 0;

            Add(propertyTrackerHolder);
            Add(sourcePropertyTrackerHolder);
        }

        public void Bind(SerializedProperty property, SerializedProperty sourceProperty) {
            if (isBind || property == null || sourceProperty == null) {
                return;
            }

            Unbind();

            this.property = property;
            this.sourceProperty = sourceProperty;
            sourcePropertyTrackerHolder.AddTracker(sourceProperty, TrackSourceProperty);

            Add(property.isArray ? multiSelectionField : singleSelectionField);
            if (property.isArray) {
                BindList();
            }
            else {
                BindElement(singleSelectionField, -1);
            }


            Refresh();
            isBind = true;
        }

        public void Unbind() {
            singleSelectionField.RemoveFromHierarchy();
            multiSelectionField.RemoveFromHierarchy();

            sourcePropertyTrackerHolder.RemoveTracker();
            UnbindElement(singleSelectionField, -1);
            UnbindList();

            property = null;
            sourceProperty = null;
            isBind = false;
        }


        private VisualElement CreateSingleSelectionElement() {
            var root = new VisualElement();
            root.style.alignItems = Align.Center;
            root.style.flexDirection = FlexDirection.Row;
            root.style.flexGrow = 1;

            var label = new Label("Label");
            label.name = "DisplayNameLabel";
            label.style.minWidth = 90;
            label.style.width = Length.Percent(40);
            root.Add(label);

            var field = CreateElement();
            root.Add(field);

            return root;
        }

        private VisualElement CreateElement() {
            VisualElement element = new VisualElement();
            element.style.marginTop = 3;
            element.style.flexDirection = FlexDirection.Row;
            element.style.alignItems = Align.Center;
            element.style.flexShrink = 1;
            element.style.flexGrow = 1;

            VisualElement dragHandle = new VisualElement();
            dragHandle.name = "DragHandle";
            dragHandle.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent("d_MoveTool").image as Texture2D);
            dragHandle.style.width = 12;
            dragHandle.style.height = 12;
            dragHandle.style.marginLeft = 3;
            element.Add(dragHandle);

            Button selectBtn = VisualElementExtensions.CreateButton("SelectButton", "icon dropdown");
            selectBtn.style.alignItems = Align.FlexEnd;
            selectBtn.style.justifyContent = Justify.FlexStart;
            selectBtn.style.height = 18;
            selectBtn.style.flexGrow = 1;
            selectBtn.style.flexShrink = 1;
            selectBtn.style.paddingLeft = 2;
            selectBtn.style.unityTextAlign = TextAnchor.MiddleLeft;
            selectBtn.style.flexDirection = FlexDirection.Row;

            VisualElement selectBtnFill = new Label();
            selectBtnFill.name = "SelectButtonLabel";
            selectBtnFill.style.flexGrow = 1;
            selectBtnFill.style.flexShrink = 1;
            selectBtnFill.style.paddingLeft = 2;
            selectBtn.Insert(0, selectBtnFill);

            VisualElement iconField = new VisualElement();
            iconField.name = "IconField";
            iconField.style.width = 15;
            iconField.style.height = 15;
            iconField.style.flexShrink = 0;
            selectBtn.Insert(0, iconField);

            element.Add(selectBtn);

            Button removeBtn = VisualElementExtensions.CreateButton("RemoveButton", "CrossIcon");
            element.Add(removeBtn);

            return element;
        }

        private void BindElement(VisualElement element, int index) {
            var actualIndex = GetActualIndex(index);
            var targetProperty = GetSerializedPropertyOnIndex(property, actualIndex) ?? property;

            var dragHandle = element.Q<VisualElement>("DragHandle");
            var displayLabel = element.Q<Label>("DisplayNameLabel");
            var selectBtn = element.Q<Button>("SelectButton");
            var selectBtnLbl = selectBtn.Q<Label>("SelectButtonLabel");
            var iconField = element.Q<VisualElement>("IconField");
            var removeBtn = element.Q<Button>("RemoveButton");


            dragHandle.ToggleDisplayStyle(property.isArray);
            removeBtn.ToggleDisplayStyle(property.isArray);

            selectBtn.RegisterCallbackSafe<ClickEvent>(
                async e => {
                    Action<OptionInfo> selection = (info) => {
                        SetValue(targetProperty, info.index);
                    };

                    await HandleSelection(element, selection);
                    RefreshElement(element, actualIndex);
                }
            );

            if (property.isArray) {
                removeBtn.RegisterCallbackSafe<ClickEvent>(
                    (e) => {
                        property.DeleteArrayElementAtIndex(actualIndex);
                        property.serializedObject.ApplyModifiedProperties();
                        Refresh();
                    }
                );
            }

            

            element.AddTracker(targetProperty, _ => RefreshElement(element, actualIndex));
            RefreshElement(element, actualIndex);
        }

        void RefreshElement(VisualElement element, int index) {
            var targetProperty = GetSerializedPropertyOnIndex(property, index) ?? property;

            var displayLabel = element.Q<Label>("DisplayNameLabel");
            var selectBtn = element.Q<Button>("SelectButton");
            var selectBtnLbl = selectBtn.Q<Label>("SelectButtonLabel");
            var iconField = element.Q<VisualElement>("IconField");

            var prop = GetSerializedPropertyOnIndex(sourceProperty, targetProperty.intValue);
            var selectBtnText = targetProperty.intValue == -1 ? "None" : $"Missing [{targetProperty.intValue}]";
            if (prop != null) {
                selectBtnText = $"{GetPropertyName(prop)} [{targetProperty.intValue.ToString()}]";
            }
            selectBtnLbl.text = selectBtnText;
            selectBtn.tooltip = selectBtnText;

            var icon = GetIcon(prop);
            iconField.style.backgroundImage = icon;
            iconField.ToggleDisplayStyle(icon != null);
            if (!property.isArray) {
                displayLabel.text = property.displayName;
            }
        }

        private void UnbindElement(VisualElement element, int index) {
            element.RemoveTracker();
            element.Q<Button>("SelectButton").UnregisterCallbackSafe<ClickEvent>();
            element.Q<Button>("RemoveButton").UnregisterCallbackSafe<ClickEvent>();
        }

        private async Task HandleSelection(VisualElement element, Action<OptionInfo> action) {
            var options = GetOptions();

            var selectionWindow = CustomPickerWindow.GetInstance();

            foreach (var option in options) {
                selectionWindow.AddItem(
                    name = $" [{option.index}]  {option.name}",
                    () => {
                        action?.Invoke(option);
                    },
                    icon: GetIcon(option.property)
                );
            }

            try {
                selectionWindow.Show(element.worldBound, title: $"Select");
                await selectionWindow.GetTaskAsync();
            } catch(Exception e) { }
        }

        private List<OptionInfo> GetOptions() {
            var options = new List<OptionInfo>();

            if (!sourceProperty.isArray) {
                return options;
            }
            else {
                for(int i = 0; i < sourceProperty.arraySize; i++) {
                    var prop = sourceProperty.GetArrayElementAtIndex(i);
                    options.Add(new OptionInfo {
                        name = GetPropertyName(prop),
                        index = i,
                        property = prop
                    });
                }
            }

            return options;
        } 

        private string GetPropertyName(SerializedProperty property) {
            if(property == null) {
                return "Missing";
            }

            if (property.propertyType == SerializedPropertyType.ObjectReference) {
                var val = property.objectReferenceValue;
                if(val != null) {
                    return val.name;
                }
            }
            else if (property.propertyType == SerializedPropertyType.ManagedReference) {
                var val = property.managedReferenceValue;
                if(val is UnityEngine.Object obj) {
                    return obj.name;
                }
            }

            var nameProp = property.FindPropertyRelative("name");
            if (nameProp != null) {
                return nameProp.stringValue;
            }
            return property.displayName;
        }

        private Texture2D GetIcon(SerializedProperty property) {
            if(property == null) {
                return null;
            }

            if(property.propertyType == SerializedPropertyType.ObjectReference) {
                var val = property.objectReferenceValue;
                if(val != null) {
                    var assetPath = AssetDatabase.GetAssetPath(val);
                    return !string.IsNullOrEmpty(assetPath) ? AssetDatabase.GetCachedIcon(assetPath) as Texture2D : null;
                }
            } else if(property.propertyType == SerializedPropertyType.ManagedReference) {
                var val = property.managedReferenceValue as UnityEngine.Object;
                if (val != null) {
                    var assetPath = AssetDatabase.GetAssetPath(val);
                    return !string.IsNullOrEmpty(assetPath) ? AssetDatabase.GetCachedIcon(assetPath) as Texture2D : null;
                }
            } else {
                var val = property.boxedValue as UnityEngine.Object;
                if (val != null) {
                    var assetPath = AssetDatabase.GetAssetPath(val);
                    return !string.IsNullOrEmpty(assetPath) ? AssetDatabase.GetCachedIcon(assetPath) as Texture2D : null;
                }
            }

            return null;
        }

        private void SetValue(SerializedProperty property, int index) {
            if (property.propertyType == SerializedPropertyType.Integer) {
                property.intValue = index;
                property.serializedObject.ApplyModifiedProperties();
            }
        }

        private void Refresh() {
            if(property == null) {
                return;
            }

            property.serializedObject.Update();
            filteredItems.Clear();

            if (property.isArray) {
                UpdateSearch();
            }
            else {
                RefreshElement(singleSelectionField, -1);
            }
        }

        private SerializedProperty GetSerializedPropertyOnIndex(SerializedProperty property, int index) {
            if (!property.isArray || index == -1) {
                return null;
            }

            if(property.arraySize > 0 && index < property.arraySize) {
                return property.GetArrayElementAtIndex(index);
            }

            return null;
        }

        private ListView CreateList() {
            var listView = new ListView();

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

            return listView;
        }

        private void BindList() {
            //multiSelectionField.BindProperty(property);
            propertyTrackerHolder.AddTracker(property, TrackProperty);

            isExpanded = property.isExpanded;

            var searchToggle = multiSelectionField.Q<Button>("SearchToggle");
            searchToggle.style.display = showSearchBar ? DisplayStyle.Flex : DisplayStyle.None;

            TrackProperty(property);
            ResetSearch();
            UpdateSearch();
        }

        private void TrackSourceProperty(SerializedProperty property) {
            Refresh();
        }

        private void UnbindList() {
            //multiSelectionField.Unbind();
            propertyTrackerHolder.RemoveTracker();
            Refresh();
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

            var searchToggle = VisualElementExtensions.CreateButton("SearchToggle", "Search Icon");
            searchToggle.text = "";
            searchToggle.clicked += OnToggleSearch;
            header.Add(searchToggle);

            Button addButton = VisualElementExtensions.CreateButton("AddButton", "d_CreateAddNew");
            addButton.clicked += async () => {
                await HandleSelection(addButton, AddItem);
            };
            header.Add(addButton);

            var searchField = new ToolbarSearchField();
            searchField.name = "SearchField";
            searchField.placeholderText = "Search";
            searchField.style.flexGrow = 1;
            searchField.style.flexShrink = 1;
            searchField.style.width = Length.Auto();
            searchField.RegisterValueChangedCallback(e => Filter(e.newValue));
            headerContainer.Add(searchField);


            return headerContainer;
        }

        private int GetActualIndex(int listIndex) {
            if (filteredItems != null && filteredItems.Count > listIndex && listIndex >= 0)
                return filteredItems[listIndex];

            return listIndex;
        }

        private void AddItem(OptionInfo optionInfo) {
            property.arraySize++;
            var prop = property.GetArrayElementAtIndex(property.arraySize - 1);
            prop.intValue = optionInfo.index;
            property.serializedObject.ApplyModifiedProperties();
            ResetSearch();
            
            multiSelectionField.ScrollToItem(property.arraySize - 1);
        }

        private void TrackProperty(SerializedProperty property) {
            TextField count = multiSelectionField.Q<TextField>("Count");
            var label = multiSelectionField.Q<Label>("HeaderLabel");
            var toggleImage = multiSelectionField.Q<VisualElement>("ToggleImage");
            VisualElement container = multiSelectionField.Q<ScrollView>();
            var searchField = multiSelectionField.Q<ToolbarSearchField>("SearchField");

            if (toggleImage != null)
                toggleImage.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent(isExpanded ? "IN Foldout on" : "IN Foldout").image as Texture2D);

            if (label != null) label.text = property.displayName;
            if (count != null) count.value = property.arraySize.ToString();

            Filter(searchField.value);

            // Sync visual container state
            if (container != null)
                container.style.display = isExpanded ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void OnToggleSearch() {
            var searchToggle = multiSelectionField.Q<Button>("SearchToggle");
            var searchField = multiSelectionField.Q<ToolbarSearchField>("SearchField");

            isSearchActive = !isSearchActive;
            searchField.value = string.Empty;

            var bg = searchToggle.Q<VisualElement>("BG");
            var bg_name = isSearchActive ? "Search On Icon" : "Search Icon";
            if (bg != null) bg.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent(bg_name).image as Texture2D);

            UpdateSearch();
        }

        private void ToggleList() {
            ToggleList(!isExpanded);
        }

        private void ToggleList(bool enable) {
            VisualElement container = multiSelectionField.Q<ScrollView>();
            VisualElement toggleImage = multiSelectionField.Q<VisualElement>("ToggleImage");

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

        private void ResetSearch() {
            var searchField = multiSelectionField.Q<ToolbarSearchField>("SearchField");
            searchField.value = string.Empty;
            isSearchActive = false;
        }

        private void UpdateSearch() {
            var searchField = multiSelectionField.Q<ToolbarSearchField>("SearchField");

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


            for (int i = 0; i < property.arraySize; i++) {
                if (string.IsNullOrEmpty(query)) {
                    filteredItems.Add(i);
                }
                else {
                    var arrayElement = property.GetArrayElementAtIndex(i);


                    if(query != arrayElement.intValue.ToString() && query != i.ToString()) {
                        string name = GetPropertyName(sourceProperty.GetArrayElementAtIndex(arrayElement.intValue));
                        
                        if (string.IsNullOrEmpty(name) || name.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0) {
                            continue;
                        } 
                    }

                    filteredItems.Add(i);
                }
            }

            RebuildListView(false);
        }

        private void RebuildListView(Nullable<bool> reoderable = null) {
            var canReorder = reoderable ?? multiSelectionField.reorderable;
            if (multiSelectionField.reorderable != canReorder)
                multiSelectionField.reorderable = canReorder;

            multiSelectionField.itemsSource = filteredItems;
            multiSelectionField.Rebuild();
        }

        private void OnReorder(int oldIndex, int newIndex) {
            property.MoveArrayElement(oldIndex, newIndex);
            property.serializedObject.ApplyModifiedProperties();
        }
    }
}
