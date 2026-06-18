using Codice.Client.BaseCommands.Merge.Xml;
using Dk_Utils.EditorTools;
using Dk_Utils.Extensions;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using static Codice.Client.Common.EventTracking.TrackFeatureUseEvent.Features.DesktopGUI;
using static UnityEngine.Audio.ProcessorInstance.AvailableData;

namespace Dk_Utils.Inventory.Editor {
    internal class CategoryGroupsPanel : IItemDatabaseEditorPanel {

        private ItemDatabase itemDatabase;
        private int activeSelectionIndex = -1;
        private bool inGroupsMode = false;

        private readonly List<int> mainListFilters = new List<int>();

        private readonly List<int> itemListFilters = new List<int>();
        private readonly List<int> itemSelections = new List<int>();
        private bool ignoreSelection;


        public CategoryGroupsPanel() {
            panelName = "Category/Groups";

            ApplyStyles();
            AddPanels();
            CreateModeToggle();
            CreateListView();
            AddHeader();
            CreateItemsList();
        }

        private void ApplyStyles() {
            style.flexDirection = FlexDirection.Row;
            style.flexGrow = 1;
            style.SetMargin(5, 8, 8, 8);
        }

        #region Panels

        private void AddPanels() {
            var leftPanel = new VisualElement();
            leftPanel.name = "LeftPanel";
            leftPanel.style.flexGrow = 1;
            leftPanel.style.flexShrink = 1;
            leftPanel.style.marginRight = 5;
            leftPanel.style.width = 250;
            leftPanel.style.maxWidth = 250;
            Add(leftPanel);

            var mainPanel = new VisualElement();
            mainPanel.name = "MainPanel";
            mainPanel.style.flexGrow = 1;
            mainPanel.style.flexShrink = 1;
            Add(mainPanel);
        }

        #endregion

        #region Mode

        private void CreateModeToggle() {
            var leftPanel = this.Q<VisualElement>("LeftPanel");

            var modeToggleGroup = new VisualElement();
            modeToggleGroup.style.alignSelf = Align.Stretch;
            modeToggleGroup.style.flexDirection = FlexDirection.Row;
            modeToggleGroup.style.SetMargin(1, 1, 5, 1);

            var categoryModeBtn = new Button();
            categoryModeBtn.name = "CategoryModeButton";
            categoryModeBtn.text = "Categories";
            categoryModeBtn.style.flexGrow = 1;
            categoryModeBtn.style.flexShrink = 1;
            modeToggleGroup.Add(categoryModeBtn);

            var groupModeBtn = new Button();
            groupModeBtn.name = "GroupModeButton";
            groupModeBtn.text = "Groups";
            groupModeBtn.style.flexGrow = 1;
            groupModeBtn.style.flexShrink = 1;
            modeToggleGroup.Add(groupModeBtn);

            categoryModeBtn.clicked += () => SwitchMode(false);
            groupModeBtn.clicked += () => SwitchMode(true);

            categoryModeBtn.ToggleInClassList("dark-bg", inGroupsMode);
            groupModeBtn.ToggleInClassList("dark-bg", !inGroupsMode);
            leftPanel.Add(modeToggleGroup);
        }


        private void SwitchMode(bool groupModeEnabled) {
            if (inGroupsMode == groupModeEnabled) {
                return;
            }

            var categoryModeBtn = this.Q<Button>("CategoryModeButton");
            var groupModeBtn = this.Q<Button>("GroupModeButton");

            categoryModeBtn.ToggleInClassList("dark-bg", !inGroupsMode);
            groupModeBtn.ToggleInClassList("dark-bg", inGroupsMode);

            inGroupsMode = groupModeEnabled;
            ClearFilter();
        }

        #endregion

        #region ListView

        private void CreateListView() {
            var leftPanel = this.Q<VisualElement>("LeftPanel");

            var listView = new ListView();
            listView.name = "MainListView";

            listView.makeHeader = CreateListHeader;
            listView.makeItem = CreateListElement;
            listView.bindItem = BindListElement;
            listView.unbindItem = UnbindListElement;
            listView.itemIndexChanged += OnReorder;

            listView.selectedIndicesChanged += (e) => {
                if (!ignoreSelection) {
                    int selectedIndex = GetActualIndex(listView.selectedIndex);
                    SetActiveSelection(selectedIndex);
                }
            };

            var scrollView = listView.Q<ScrollView>();
            scrollView.AddToClassList("dark-bg");
            scrollView.style.SetPadding(2, 2, 2, 2);

            listView.fixedItemHeight = 20;
            listView.style.flexGrow = 1;
            listView.style.flexShrink = 1;

            leftPanel.Add(listView);
        }

        private VisualElement CreateListHeader() {
            VisualElement headerContainer = new VisualElement();

            VisualElement header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            header.style.SetMargin(2, 2, 2, 2);
            header.style.height = 18;

            headerContainer.Add(header);

            Label label = new Label();
            label.name = "HeaderLabel";
            label.style.flexGrow = 1;
            label.style.flexShrink = 1;
            label.style.unityTextAlign = TextAnchor.MiddleLeft;
            label.text = "Items";
            header.Add(label);

            TextField count = new TextField();
            count.name = "MainListItemCount";
            count.style.maxWidth = 30;
            count.style.minWidth = 18;
            count.style.marginRight = 2;
            count.SetEnabled(false);
            header.Add(count);

            Button addButton = EditorTools.VisualElementExtensions.CreateButton("AddButton", "d_CreateAddNew");
            addButton.clicked += AddNewItem;
            header.Add(addButton);

            var searchField = new ToolbarSearchField();
            searchField.name = "Search";
            searchField.placeholderText = "Search";
            searchField.style.flexGrow = 1;
            searchField.style.flexShrink = 1;
            searchField.style.width = Length.Auto();
            searchField.style.marginBottom = 8;
            searchField.RegisterValueChangedCallback(e => Filter(e.newValue));
            headerContainer.Add(searchField);

            return headerContainer;
        }


        private VisualElement CreateListElement() {
            var element = new VisualElement();
            element.style.SetMargin(1, 0, 1, 0);
            element.style.flexDirection = FlexDirection.Row;
            element.style.flexGrow = 1;
            element.style.height = 20;
            element.style.justifyContent = Justify.Center;

            Label label = new Label();
            label.name = "NameLabel";
            label.style.flexGrow = 1;
            label.style.flexShrink = 1;
            label.style.SetPadding(1, 1, 1, 2);
            label.style.height = 18;
            label.style.SetMargin(1, 0, 1, 0);
            label.style.overflow = Overflow.Hidden;

            element.Add(label);

            var nameField = new TextField();
            nameField.name = "NameField";
            nameField.label = "";
            nameField.style.flexGrow = 1;
            nameField.style.flexShrink = 1;
            nameField.labelElement.style.width = Length.Percent(38);
            nameField.labelElement.style.minWidth = Length.Percent(38);
            nameField.selectAllOnFocus = true;
            nameField.Hide();
            element.Add(nameField);

            label.RegisterCallback<ClickEvent>(e => {
                if (e.clickCount == 2) {
                    label.Hide();
                    nameField.Show();
                    nameField.Focus();
                    UpdateElement(element);
                }
            });

            nameField.RegisterValueChangedCallback(e => {
                UpdateElement(element);
            });

            nameField.RegisterCallback<FocusOutEvent>(_ => {
                nameField.Hide();
                label.Show();
                nameField.value = nameField.value.Trim();
                label.text = nameField.value;
                UpdateElement(element);
            });

            return element;
        }

        private void UpdateElement(VisualElement element) {
            var nameField = element.Q<TextField>("NameField");
            var label = element.Q<Label>("NameLabel");

            bool haveErrors = string.IsNullOrEmpty(nameField.value);
            bool haveWarnings = HaveDuplicates(nameField.value);

            nameField.ToggleInClassList("warning-bg", haveWarnings);
            label.ToggleInClassList("warning-bg", haveWarnings);

            nameField.ToggleInClassList("error-bg", haveErrors);
            label.ToggleInClassList("error-bg", haveErrors);
        }

        private void OnReorder(int oldIndex, int newIndex) {
            if (inGroupsMode) {
                Undo.RegisterCompleteObjectUndo(itemDatabase, "Reorder Groups");

                var group = itemDatabase.itemGroups[oldIndex];
                itemDatabase.itemGroups.RemoveAt(oldIndex);
                itemDatabase.itemGroups.Insert(newIndex, group);
            }
            else {
                Undo.RegisterCompleteObjectUndo(itemDatabase, "Reorder Category");

                var category = itemDatabase.itemCategories[oldIndex];
                itemDatabase.itemCategories.RemoveAt(oldIndex);
                itemDatabase.itemCategories.Insert(newIndex, category);
            }

            EditorUtility.SetDirty(itemDatabase);

            ClearFilter();
        }

        #endregion

        #region Add/Remove

        private void AddNewItem() {
            if (inGroupsMode) {
                Undo.RegisterCompleteObjectUndo(itemDatabase, "Add New Group");

                itemDatabase.itemGroups.Add(new ItemGroup() {
                    name = ItemDatabaseUtility.GetUniqueGroupName(itemDatabase)
                });

                SetActiveSelection(itemDatabase.itemGroups.Count - 1);
            }
            else {
                Undo.RegisterCompleteObjectUndo(itemDatabase, "Add New Category");

                itemDatabase.itemCategories.Add(new ItemCategory() {
                    name = ItemDatabaseUtility.GetUniqueCategoryName(itemDatabase)
                });

                SetActiveSelection(itemDatabase.itemCategories.Count - 1);
            }
        }

        private void RemoveCurrentGroupOrCategory() {
            if (activeSelectionIndex == -1) {
                return;
            }

            if (inGroupsMode) {
                Undo.RegisterCompleteObjectUndo(itemDatabase, "Remove Group");
                itemDatabase.itemGroups.RemoveAt(activeSelectionIndex);
            }
            else {
                Undo.RegisterCompleteObjectUndo(itemDatabase, "Remove Category");
                itemDatabase.itemCategories.RemoveAt(activeSelectionIndex);
            }

            UpdateSearch();
            SetActiveSelection(-1);
        }

        #endregion

        #region ListView Bind/Unbind

        private void BindListElement(VisualElement element, int index) {
            element.RegisterCallbackSafe<ClickEvent>(_ => SetActiveSelection(GetActualIndex(index)));

            var label = element.Q<Label>("NameLabel");
            var nameField = element.Q<TextField>("NameField");

            var currentGroup = inGroupsMode ? itemDatabase.itemGroups[GetActualIndex(index)] : null;
            var currentCategory = !inGroupsMode ? itemDatabase.itemCategories[GetActualIndex(index)] : null;

            if (inGroupsMode) {
                label.text = currentGroup.name;
                nameField.value = currentGroup.name;
            }
            else {
                label.text = currentCategory.name;
                nameField.value = currentCategory.name;
            }

            nameField.RegisterCallbackSafe<FocusOutEvent>(
                e => {
                    if (inGroupsMode) {
                        Undo.RegisterCompleteObjectUndo(itemDatabase, "Group Name Change");
                        currentGroup.name = nameField.value;
                    }
                    else {
                        Undo.RegisterCompleteObjectUndo(itemDatabase, "Category Name Change");
                        currentCategory.name = nameField.value;
                    };

                    RebuildListView();
                    UpdateHeader();
                }
            );

            UpdateElement(element);
        }

        private void UnbindListElement(VisualElement element, int index) {
            element.UnregisterCallbackSafe<ClickEvent>();

            var nameField = element.Q<TextField>("NameField");
            nameField.UnregisterCallbackSafe<FocusOutEvent>();
        }

        #endregion

        #region Utils

        private bool HaveDuplicates(string name) {
            if (inGroupsMode) {
                return ItemDatabaseUtility.HaveDuplicateGroupNames(itemDatabase, name);
            }
            return ItemDatabaseUtility.HaveDuplicateCategoryNames(itemDatabase, name);
        }

        private ItemGroup GetCurrentGroup() {
            if(!inGroupsMode || activeSelectionIndex == -1) {
                return null;
            }

            return itemDatabase.itemGroups[activeSelectionIndex];
        }

        private ItemCategory GetCurrentCategory() {
            if(inGroupsMode || activeSelectionIndex == -1) {
                return null;
            }

            return itemDatabase.itemCategories[activeSelectionIndex];
        }

        #endregion

        #region Panel

        public override void Bind(ItemDatabase itemDatabase) {
            this.itemDatabase = itemDatabase;
            ClearFilter();
        }

        public override void Unbind() {
            itemDatabase = null;
            ClearFilter();
        }

        public override void Refresh() {
            if (itemDatabase == null) {
                return;
            }

            UpdateSearch();
            SetActiveSelection(activeSelectionIndex);
        }

        #endregion

        #region Seacrch

        private void Filter(string query) {
            mainListFilters.Clear();

            if (itemDatabase != null) {

                if (inGroupsMode) {
                    for (int i = 0; i < itemDatabase.itemGroups.Count; i++) {
                        var group = itemDatabase.itemGroups[i];
                        if (string.IsNullOrEmpty(query)) {
                            mainListFilters.Add(i);
                            continue;
                        }

                        if (group == null) {
                            continue;
                        }

                        if (group.name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) {
                            mainListFilters.Add(i);
                            continue;
                        }

                        //if (group.ID.ToString().IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) {
                        //    filters.Add(i);
                        //    continue;
                        //}
                    }
                }
                else {
                    for (int i = 0; i < itemDatabase.itemCategories.Count; i++) {
                        var category = itemDatabase.itemCategories[i];
                        if (string.IsNullOrEmpty(query)) {
                            mainListFilters.Add(i);
                            continue;
                        }

                        if (category == null) {
                            continue;
                        }

                        if (category.name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) {
                            mainListFilters.Add(i);
                            continue;
                        }

                        //if (category.ID.ToString().IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) {
                        //    filters.Add(i);
                        //    continue;
                        //}
                    }
                }
            }

            this.Q<TextField>("MainListItemCount").value = mainListFilters.Count.ToString();
            RebuildListView(string.IsNullOrEmpty(query));
        }

        private void RebuildListView(Nullable<bool> reoderable = null) {
            var list = this.Q<ListView>("MainListView");
            list.itemsSource = mainListFilters;
            list.reorderable = reoderable ?? list.reorderable;
            list.Rebuild();
        }

        private void ClearFilter() {
            Filter(string.Empty);
        }

        private void UpdateSearch() {
            var searchField = this.Q<ToolbarSearchField>("Search");
            Filter(searchField.value);
        }

        private int GetActualIndex(int listIndex) {
            if (mainListFilters != null && mainListFilters.Count > listIndex && listIndex >= 0)
                return mainListFilters[listIndex];

            return listIndex;
        }

        #endregion

        #region Selection Handling

        private void SetActiveSelection(int index) {
            var itemList = this.Q<ListView>("MainListView");

            if (index < 0 ||
                inGroupsMode && index >= itemDatabase.itemGroups.Count
                || index >= itemDatabase.itemCategories.Count) {
                index = -1;
            }

            var filterIndex = mainListFilters.IndexOf(index);
            if (filterIndex == -1) {
                filterIndex = index;
                ClearFilter();
            }

            ignoreSelection = true;
            itemList.SetSelection(-1);
            itemList.SetSelection(filterIndex);
            itemList.ScrollToItem(filterIndex);
            ignoreSelection = false;

            activeSelectionIndex = index;
            // show/ hide update selection
            UpdateHeader();
            UpdateItemList();
        }

        #endregion

        #region Header

        private void AddHeader() {
            var mainPanel = this.Q<VisualElement>("MainPanel");

            var header = new VisualElement();
            header.style.SetPadding(5, 5, 5, 5);
            header.style.marginBottom = 5;
            header.name = "HeaderContainer";
            mainPanel.Add(header);

            var nameContainer = new VisualElement();
            nameContainer.style.flexGrow = 0;
            nameContainer.style.flexDirection = FlexDirection.Row;
            nameContainer.style.alignItems = Align.Center;
            header.Add(nameContainer);

            var label = new Label();
            label.text = "Name :";
            nameContainer.Add(label);

            var nameLabel = new Label();
            nameLabel.name = "MainNameLabel";
            nameLabel.style.flexGrow = 1;
            nameLabel.style.flexShrink = 1;
            nameLabel.style.maxWidth = 200;
            nameContainer.Add(nameLabel);
            nameLabel.AddToClassList("dark-bg");

            var nameField = new TextField();
            nameField.name = "MainNameField";
            nameField.label = "";
            nameField.style.flexGrow = 1;
            nameField.style.flexShrink = 1;
            nameField.style.maxWidth = 200;
            nameField.labelElement.style.width = 40;
            nameField.labelElement.style.minWidth = 40;
            nameField.selectAllOnFocus = true;

            nameField.Hide();
            nameContainer.Add(nameField);

            nameLabel.RegisterCallback<ClickEvent>(e => {
                if (e.clickCount == 2) {
                    nameLabel.Hide();
                    nameField.Show();
                    nameField.Focus();

                    var warningLevel = WarningLevel.None;
                    if (string.IsNullOrEmpty(nameField.value)) {
                        warningLevel = WarningLevel.Error;
                    }
                    else if (HaveDuplicates(nameField.value)) {
                        warningLevel = WarningLevel.Warning;
                    }

                    RepaintHeader(warningLevel);
                }
            });

            nameField.RegisterValueChangedCallback(e => {
                var warningLevel = WarningLevel.None;
                if (string.IsNullOrEmpty(nameField.value)) {
                    warningLevel = WarningLevel.Error;
                }
                else if (HaveDuplicates(nameField.value)) {
                    warningLevel = WarningLevel.Warning;
                }

                RepaintHeader(warningLevel);
            });

            nameField.RegisterCallback<FocusOutEvent>(_ => {
                nameField.Hide();
                nameLabel.Show();
                nameField.value = nameField.value.Trim();
                nameLabel.text = nameField.value;


                var warningLevel = WarningLevel.None;
                if (string.IsNullOrEmpty(nameField.value)) {
                    warningLevel = WarningLevel.Error;
                }
                else if (HaveDuplicates(nameField.value)) {
                    warningLevel = WarningLevel.Warning;
                }
                else {
                    if (inGroupsMode) {
                        Undo.RegisterCompleteObjectUndo(itemDatabase, "Rename Group");
                        GetCurrentGroup().name = nameField.value;
                    }
                    else {
                        Undo.RegisterCompleteObjectUndo(itemDatabase, "Rename Category");
                        GetCurrentCategory().name = nameField.value;
                    }
                }

                RepaintHeader(warningLevel);
                UpdateSearch();
            });

            //nameLabel.RegisterCallback<ClickEvent>(OnRenameStart);
            //nameField.RegisterValueChangedCallback(OnRename);
            //nameField.RegisterCallback<FocusOutEvent>(OnRenameEnd);

            var nameContainerFiller = new VisualElement();
            nameContainerFiller.style.flexGrow = 1;
            nameContainerFiller.style.flexShrink = 1;
            nameContainer.Add(nameContainerFiller);

            var idLabel = new Label();
            idLabel.name = "IDLabel";
            idLabel.text = "itemId";
            idLabel.RegisterCallback<MouseDownEvent>(CopyItemID);
            nameContainer.Add(idLabel);

            var deleteBtn = new Button();
            deleteBtn.name = "DeleteItemButton";
            deleteBtn.text = "Delete";
            deleteBtn.AddToClassList("btn");
            deleteBtn.AddToClassList("delete-btn");
            deleteBtn.clicked += () => {
                RemoveCurrentGroupOrCategory();
            };
            nameContainer.Add(deleteBtn);

            header.Hide();
        }

        private void RepaintHeader(WarningLevel warningLevel) {
            var header = this.Q<VisualElement>("HeaderContainer");
            header.ToggleInClassList("dark-bg", warningLevel == WarningLevel.None);
            header.ToggleInClassList("warning-bg", warningLevel == WarningLevel.Warning);
            header.ToggleInClassList("error-bg", warningLevel == WarningLevel.Error);
        }

        private void CopyItemID(MouseDownEvent e) {
            if (e.button == 1) {
                var idLabel = this.Q<Label>("ItemIDLabel");

                var menu = new GenericMenu();
                menu.AddItem(new GUIContent("Copy"), false, () => {
                    EditorGUIUtility.systemCopyBuffer = idLabel.text;
                });
                menu.ShowAsContext();
            }
        }

        private void UpdateHeader() {
            var header = this.Q<VisualElement>("HeaderContainer");
            if (activeSelectionIndex < 0) {
                header.Hide();
                return;
            }

            header.Show();

            var idLabel = header.Q<Label>("IDLabel");
            var nameField = header.Q<TextField>("MainNameField");
            var nameLabel = header.Q<Label>("MainNameLabel");

            if (inGroupsMode) {
                var group = itemDatabase.itemGroups[activeSelectionIndex];
                idLabel.text = group.ID.ToString();
                nameLabel.text = string.IsNullOrEmpty(group.name) ? "Unnamed" : group.name;
                nameField.value = group.name;
            }
            else {
                var category = itemDatabase.itemCategories[activeSelectionIndex];
                idLabel.text = category.ID.ToString();
                nameLabel.text = string.IsNullOrEmpty(category.name) ? "Unnamed" : category.name;
                nameField.value = category.name;
            }

            //RepaintHeader(WarningLevel.None);
        }

        #endregion

        #region Items

        private void CreateItemsList() {
            var mainPanel = this.Q<VisualElement>("MainPanel");

            var container = new VisualElement();
            container.name = "ItemListContainer";
            container.style.flexGrow = 1;
            container.style.flexShrink = 1;
            mainPanel.Add(container);

            var itemListView = new ListView();
            itemListView.name = "ItemListView";

            itemListView.showAddRemoveFooter = false;
            itemListView.showAlternatingRowBackgrounds = AlternatingRowBackground.ContentOnly;
            itemListView.makeHeader = CreateItemListHeader;
            itemListView.makeItem = CreateItemListElement;
            itemListView.bindItem = BindItemElement;
            itemListView.unbindItem = UnbindItemElement;
            itemListView.selectionType = SelectionType.None;
            itemListView.reorderable = false;

            var scrollView = itemListView.Q<ScrollView>();
            scrollView.AddToClassList("dark-bg");
            scrollView.style.SetPadding(2, 2, 2, 2);

            itemListView.style.flexGrow = 1;
            itemListView.style.flexShrink = 1;

            container.Add(itemListView);
        }

        private VisualElement CreateItemListHeader() {
            var headerContainer = new VisualElement();
            headerContainer.style.SetPadding(3, 5, 3, 3);

            var header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            headerContainer.Add(header);

            var titleLabel = new Label();
            titleLabel.text = "Items";
            titleLabel.style.flexGrow = 1;
            header.Add(titleLabel);

            TextField count = new TextField();
            count.name = "ItemListCount";
            count.style.maxWidth = 30;
            count.style.minWidth = 18;
            count.style.marginRight = 2;
            count.SetEnabled(false);
            header.Add(count);

            Button addButton = EditorTools.VisualElementExtensions.CreateButton("AddItemButton", "d_CreateAddNew");
            addButton.clicked += OnAddItem;
            header.Add(addButton);

            var searchField = new ToolbarSearchField();
            searchField.name = "ItemSearch";
            searchField.placeholderText = "Search";
            searchField.style.flexGrow = 1;
            searchField.style.flexShrink = 1;
            searchField.style.width = Length.Auto();
            searchField.style.marginBottom = 8;
            searchField.RegisterValueChangedCallback(e => FilterItems(e.newValue));
            headerContainer.Add(searchField);

            return headerContainer;
        }

        private VisualElement CreateItemListElement() {
            var item = new VisualElement();
            item.style.flexDirection = FlexDirection.Row;
            item.style.alignItems = Align.Center;

            var selectionToggle = new Toggle("");
            selectionToggle.name = "SelectionToggle";
            item.Add(selectionToggle);

            var itemNameLabel = new Label();
            itemNameLabel.name = "ItemNameLabel";
            itemNameLabel.style.paddingLeft = 5;
            itemNameLabel.style.flexGrow = 1;
            itemNameLabel.style.flexShrink = 1;
            item.Add(itemNameLabel);

            Button removeBtn = EditorTools.VisualElementExtensions.CreateButton("RemoveItemButton", "CrossIcon");
            item.Add(removeBtn);

            return item;
        }

        public void BindItemElement(VisualElement element, int index) {
            var toggle = element.Q<Toggle>("SelectionToggle");
            var label = element.Q<Label>("ItemNameLabel");
            var removeBtn = element.Q<Button>("RemoveItemButton");

            var actualIndex = GetActualItemIndexIndex(index);
            var item = itemDatabase.items[actualIndex].item;
            label.text = item.name;

            toggle.value = itemSelections.Contains(actualIndex);
            toggle.RegisterCallbackSafe<ChangeEvent<bool>>(
                e => {
                    if (e.newValue) {
                        itemSelections.Add(actualIndex);
                    }
                    else {
                        itemSelections.Remove(actualIndex);
                    }
                }
            );

            removeBtn.RegisterCallbackSafe<ClickEvent>(
                e => {
                    if (inGroupsMode) {
                        Undo.RegisterCompleteObjectUndo(itemDatabase, "Remove Item From Group");
                        GetCurrentGroup().items.Remove(item.ID);
                    }
                    else {
                        Undo.RegisterCompleteObjectUndo(itemDatabase, "Change Item Category");
                        item.categoryID = 0;
                        AssetDatabase.SaveAssetIfDirty(item);
                    }

                    UpdateItemSearch();
                }
            );
        }

        public void UnbindItemElement(VisualElement element, int index) {
            var toggle = element.Q<Toggle>("SelectionToggle");
            toggle.UnregisterCallbackSafe<ChangeEvent<bool>>();

            var removeBtn = element.Q<Button>("RemoveItemButton");
            removeBtn.UnregisterCallbackSafe<ClickEvent>();
        }

        private void OnAddItem() {
            var customPickerWindow = CustomPickerWindow.GetInstance();
            var addBtn = this.Q<Button>("AddItemButton");

            ItemGroup currentGroup = GetCurrentGroup();
            ItemCategory currentCategory = GetCurrentCategory();

            bool addToGroup = inGroupsMode;

            foreach (var registryItem in itemDatabase.items) {
                if(registryItem.item == null) {
                    continue;
                }

                if(activeSelectionIndex != -1) {
                    if (inGroupsMode) {
                        if (currentGroup.items.Contains(registryItem.id)) {
                            continue;
                        }
                    } else if(currentCategory.ID == registryItem.item.ID) {
                        continue;
                    }
                }


                customPickerWindow.AddItem(
                    registryItem.item.name,
                    () => {
                        if (addToGroup) {
                            if (currentGroup.items.Contains(registryItem.item.ID)) {
                                return;
                            }

                            Undo.RegisterCompleteObjectUndo(itemDatabase, "Add Item To Group");
                            currentGroup.items.Add(registryItem.item.ID);
                            UpdateItemSearch();
                        }
                        else {
                            Undo.RegisterCompleteObjectUndo(registryItem.item, "Change Item Category");
                            registryItem.item.categoryID = currentCategory.ID;
                            AssetDatabase.SaveAssetIfDirty(registryItem.item);
                            UpdateItemSearch();
                        }
                    }
                );
            }


            var buttonRect = addBtn.worldBound;
            var popupPosition = new Rect(new Vector2(buttonRect.x, buttonRect.yMax), new Vector2(125, 200));
            customPickerWindow.Show(popupPosition, "Select Item Type");
        }

        #endregion

        #region Item Search

        private void UpdateItemList() {
            var itemListContainer = this.Q<VisualElement>("ItemListContainer");
            if (activeSelectionIndex < 0) {
                itemListContainer.Hide();
                return;
            }
            itemListContainer.Show();

            ClearItemSelection();
            ClearItemFilters();
        }

        private void FilterItems(string query) {
            itemListFilters.Clear();


            if (itemDatabase != null && activeSelectionIndex != -1) {

                ItemGroup currentGroup = GetCurrentGroup();
                ItemCategory currentCategory = GetCurrentCategory();

                for (int i = 0; i < itemDatabase.items.Count; i++) {
                    var item = itemDatabase.items[i].item;

                    if (item == null) {
                        continue;
                    }

                    if (inGroupsMode) {
                        if (!currentGroup.items.Contains(item.ID)) {
                            continue;
                        }

                    }
                    else if (item.categoryID != currentCategory.ID) {
                        continue;
                    }

                    if (string.IsNullOrEmpty(query)) {
                        itemListFilters.Add(i);
                        continue;
                    }

                    if (item.name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) {
                        itemListFilters.Add(i);
                        continue;
                    }

                    if (item.ID.ToString().IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) {
                        itemListFilters.Add(i);
                        continue;
                    }
                }
            }

            this.Q<TextField>("ItemListCount").value = itemListFilters.Count.ToString();
            RebuildItemListView(string.IsNullOrEmpty(query));
        }

        private void RebuildItemListView(Nullable<bool> reoderable = null) {
            var list = this.Q<ListView>("ItemListView");
            list.itemsSource = itemListFilters;
            list.reorderable = reoderable ?? list.reorderable;
            list.Rebuild();
        }

        private void ClearItemFilters() {
            FilterItems(string.Empty);
        }

        private void ClearItemSelection() {
            itemSelections.Clear();
        }

        private void UpdateItemSearch() {
            var searchField = this.Q<ToolbarSearchField>("ItemSearch");
            FilterItems(searchField.value);
        }

        private int GetActualItemIndexIndex(int listIndex) {
            if (itemListFilters != null && itemListFilters.Count > listIndex && listIndex >= 0)
                return itemListFilters[listIndex];

            return listIndex;
        }

        #endregion

    }
}
