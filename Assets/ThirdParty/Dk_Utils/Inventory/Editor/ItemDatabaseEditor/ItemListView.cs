using Dk_Utils.EditorTools;
using Dk_Utils.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.Inventory.Editor {
    internal class ItemListView : VisualElement{

        public Action<int> OnItemSelect;

        private List<Type> itemTypes;
        private ItemDatabase itemDatabase;
        private readonly List<int> filters = new List<int>();
        private bool ignoreSelection;


        public ItemListView() {
            ApplyStyles();
            CreateItemList();
            InitializeTypes();
        }

        private void InitializeTypes() {
            itemTypes = TypeCache.GetTypesDerivedFrom<Item>().
                Where(t => !t.IsAbstract).ToList();
        }

        private void ApplyStyles() {
            style.flexGrow = 2;
            style.flexShrink = 1;
            style.maxWidth = 250;
            style.minWidth = 250;
            style.flexBasis = 250;
            style.SetMargin(5, 5, 8, 8);
        }


        private void CreateItemList() {
            var listView = new ListView();
            listView.name = "ItemList";
            Add(listView);


            listView.makeHeader = CreateHeader;
            listView.makeItem = CreateElement;
            listView.bindItem = BindElement;
            listView.unbindItem = UnbindElement;

            var scrollView = listView.Q<ScrollView>();
            scrollView.AddToClassList("dark-bg");
            scrollView.style.SetPadding(2, 2, 2, 2);

            listView.showAddRemoveFooter = false;
            listView.style.marginTop = 2;
            listView.style.marginBottom = 2;
            listView.virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight;
            listView.reorderable = true;
            listView.style.flexGrow = 1;
            listView.style.flexShrink = 1;
            listView.itemIndexChanged += OnReorder;
            listView.selectedIndicesChanged += (e) => {
                if (!ignoreSelection) {
                    int selectedIndex = GetActualIndex(listView.selectedIndex);
                    OnItemSelect?.Invoke(selectedIndex);
                }
            };

            style.flexGrow = 1;
        }

        private VisualElement CreateHeader() {
            VisualElement headerContainer = new VisualElement();

            VisualElement header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            header.style.SetMargin(2, 0, 2, 0);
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
            count.name = "ItemCount";
            count.style.maxWidth = 30;
            count.style.minWidth = 18;
            count.style.marginRight = 2;
            count.SetEnabled(false);
            header.Add(count);

            Button addButton = EditorTools.VisualElementExtensions.CreateButton("AddButton", "d_CreateAddNew");
            addButton.clicked += OnAdd;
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

        private VisualElement CreateElement() {
            var element = new VisualElement();
            element.style.SetMargin(1, 2, 1, 2);
            element.style.flexDirection = FlexDirection.Row;
            element.style.flexGrow = 1;
            element.style.height = 20;
            element.style.justifyContent = Justify.Center;

            Label label = new Label();
            label.name = "ItemLabel";
            label.style.flexGrow = 1;
            label.style.flexShrink = 1;
            label.style.SetPadding(1, 1, 1, 2);
            label.style.height = 18;
            label.style.SetMargin(1, 0, 1, 0);
            label.style.overflow = Overflow.Hidden;
            element.Add(label);

            var itemField = new ObjectField();
            itemField.name = "ItemField";
            itemField.label = "Select";
            itemField.objectType = typeof(Item);
            itemField.style.flexGrow = 1;
            itemField.style.flexShrink = 1;
            itemField.labelElement.style.width = Length.Percent(38);
            itemField.labelElement.style.minWidth = Length.Percent(38);
            element.Add(itemField);

            Button createBtn = EditorTools.VisualElementExtensions.CreateButton("CreateNewItemButton", "CreateAddNew@2x");
            element.Add(createBtn);

            Button removeBtn = EditorTools.VisualElementExtensions.CreateButton("RemoveButton", "CrossIcon");
            element.Add(removeBtn);
            return element;
        }

        private void BindElement(VisualElement element, int listIndex) {
            var label = element.Q<Label>("ItemLabel");
            var itemField = element.Q<ObjectField>("ItemField");
            var createBtn = element.Q<Button>("CreateNewItemButton");
            var removeBtn = element.Q<Button>("RemoveButton");

            removeBtn.Hide();
            createBtn.Hide();
            label.Hide();
            itemField.Hide();

            int index = GetActualIndex(listIndex);
            var registryItem = itemDatabase.items[index];
            var expectedItemType = Type.GetType(registryItem.itemTypeName);

            VisualElement activeField = null;
            bool haveError = false;
            bool haveWarnings = false;
            string toolTipText = string.Empty;

            EventCallback<ClickEvent> selectCallback = e => {
                OnItemSelect?.Invoke(GetActualIndex(index));
            };
            element.RegisterCallback(selectCallback);
            element.userData = selectCallback;

            EventCallback<ClickEvent> removeCallback = e => {
                if(ItemAssetUtility.RemoveItem(itemDatabase, GetActualIndex(index))){
                    UpdateSearch();
                }
            };
            removeBtn.RegisterCallback(removeCallback);
            removeBtn.userData = removeCallback;


            EventCallback<ClickEvent> createCallback = e => {
                if(ItemAssetUtility.AddNewItem(itemDatabase, expectedItemType, index)) {
                    OnItemSelect?.Invoke(itemDatabase.items.Count-1);
                    RebuildListView();
                }
            };
            createBtn.RegisterCallback(createCallback);
            createBtn.userData = createCallback;

            EventCallback<ChangeEvent<UnityEngine.Object>> selectItemCallBack = e => {
                AddItem(index, e.newValue as Item);
            };
            itemField.RegisterCallback(selectItemCallBack);
            itemField.userData = selectItemCallBack;

            if (registryItem.item == null) {
                haveError = true;
                activeField = itemField;

                if (registryItem.id != 0 || expectedItemType != null) {
                    label.text = $"Missing ({expectedItemType.Name})";
                    toolTipText += $"Item Missing of Type {expectedItemType.Name}\n";
                }
                else {
                    label.text = $"Item Not Found)";
                }

                if (expectedItemType != null) {
                    createBtn.Show();
                }

                removeBtn.Show();
            }
            else if (registryItem.item.ID != registryItem.id) {
                itemField.SetValueWithoutNotify(registryItem.item);
                toolTipText += "Id is not matching\n";
                haveError = true;
            }
            else {
                activeField = label;
                toolTipText += $"Name: {registryItem.item.name}\nType: {expectedItemType?.Name}\n";

                label.text = registryItem.item.name;
                if (ItemDatabaseUtility.HaveDuplicateItemNames(itemDatabase, index)) {
                    toolTipText += "Duplicate Names Found\n";
                    haveWarnings = true;
                }
            }

            activeField.Show();
            activeField.ToggleInClassList("waring-bg", haveWarnings);
            activeField.ToggleInClassList("error-bg", haveError);
            activeField.tooltip = toolTipText.Trim();
        }

        private void UnbindElement(VisualElement element, int index) {
            var removeBtn = element.Q<Button>("RemoveButton");
            if (removeBtn.userData is EventCallback<ClickEvent> removeCallback) {
                removeBtn.UnregisterCallback(removeCallback);
                removeBtn.userData = null;
            }

            var createBtn = element.Q<Button>("CreateNewItemButton");
            if (createBtn.userData is EventCallback<ClickEvent> createCalback) {
                createBtn.UnregisterCallback(createCalback);
                createBtn.userData = null;
            }

            if (element.userData is EventCallback<ClickEvent> selectCallback) {
                element.UnregisterCallback(selectCallback);
                element.userData = null;
            }

            var itemField = element.Q<ObjectField>("ItemField");
            itemField.SetValueWithoutNotify(null);
            if (itemField.userData is EventCallback<ChangeEvent<UnityEngine.Object>> selectItemCallback) {
                itemField.UnregisterCallback(selectItemCallback);
            }
        }

        #region Seacrch

        private void Filter(string query) {
            filters.Clear();

            if (itemDatabase != null) {

                for (int i = 0; i < itemDatabase.items.Count; i++) {
                    var item = itemDatabase.items[i].item;
                    if (string.IsNullOrEmpty(query)) {
                        filters.Add(i);
                        continue;
                    }

                    if (item == null) {
                        continue;
                    }

                    if (item.name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) {
                        filters.Add(i);
                        continue;
                    }

                    if (item.ID.ToString().IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) {
                        filters.Add(i);
                        continue;
                    }
                }
            }

            this.Q<TextField>("ItemCount").value = filters.Count.ToString();
            RebuildListView(string.IsNullOrEmpty(query));
        }

        private void RebuildListView(Nullable<bool> reoderable = null) {
            var list = this.Q<ListView>("ItemList");
            list.itemsSource = filters;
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
            if (filters != null && filters.Count > listIndex && listIndex >= 0)
                return filters[listIndex];

            return listIndex;
        }

        #endregion

        private void AddItem(int listIndex, Item item) {
            if (item == null) return;

            int index = GetActualIndex(listIndex);
            if (index == -1) {
                for (int i = 0; i < itemDatabase.items.Count; i++) {
                    if (itemDatabase.items[i].item == item) {

                        EditorUtility.DisplayDialog(
                            "Info",
                            "Item Already Exist.",
                            "OK"
                        );

                        RebuildListView(item);
                        return;
                    }
                }

                using (new UndoScope("Add Item")) {
                    Undo.RegisterCompleteObjectUndo(itemDatabase, "Add Missing Object");

                    var registryItem = new ItemDatabase.RegistryItem() {
                        item = item,
                        id = item.ID,
                        itemTypeName = item.GetType().AssemblyQualifiedName
                    };
                    itemDatabase.items.Add(registryItem);

                    ClearFilter();
                    OnItemSelect?.Invoke(itemDatabase.items.Count - 1);
                }
                return;
            }

            if (index < 0 || index >= itemDatabase.items.Count) {
                RebuildListView();
                return;
            }

            using (new UndoScope("Add Item")) {
                var registryItem = itemDatabase.items[index];
                if (registryItem.id == item.ID) {
                    Undo.RegisterCompleteObjectUndo(itemDatabase, "Add Missing Object");
                    registryItem.item = item;
                    registryItem.itemTypeName = item.GetType().AssemblyQualifiedName;
                }
                else {
                    if (registryItem.id == 0 || string.IsNullOrEmpty(registryItem.itemTypeName)) {
                        Undo.RegisterCompleteObjectUndo(itemDatabase, "Add Missing Object");
                        registryItem.item = item;
                        registryItem.id = item.ID;
                        registryItem.itemTypeName = item.GetType().AssemblyQualifiedName;
                    }
                    else {
                        RebuildListView();
                        return;
                    }
                }

                OnItemSelect?.Invoke(listIndex);
            }
        }


        private void OnReorder(int oldIndex, int newIndex) {
            Undo.RegisterCompleteObjectUndo(itemDatabase, "Reorder Items");

            var item = itemDatabase.items[oldIndex];
            itemDatabase.items.RemoveAt(oldIndex);
            itemDatabase.items.Insert(newIndex, item);

            EditorUtility.SetDirty(itemDatabase);

            ClearFilter();
            OnItemSelect?.Invoke(newIndex);
        }

        public void Select(int index) {
            var itemList = this.Q<ListView>("ItemList");

            var filterIndex = filters.IndexOf(index);
            if (filterIndex == -1) {
                filterIndex = index;
                ClearFilter();
            }

            ignoreSelection = true;
            itemList.SetSelection(-1);
            itemList.SetSelection(filterIndex);
            itemList.ScrollToItem(filterIndex);
            ignoreSelection = false;
        }


        private void OnAdd() {
            var customPickerWindow = CustomPickerWindow.GetInstance();
            var addBtn = this.Q<Button>("AddButton");

            customPickerWindow.AddItem(
                "Add Existing Item",
                SelectExistingItem
            );

            foreach (var type in itemTypes) {
                customPickerWindow.AddItem(
                    ObjectNames.NicifyVariableName(type.Name),
                    () => {
                        if (ItemAssetUtility.AddNewItem(itemDatabase, type)) {
                            OnItemSelect?.Invoke(itemDatabase.items.Count - 1);
                        }
                    });
            }

            var buttonRect = addBtn.worldBound;
            var popupPosition = new Rect(new Vector2(buttonRect.x, buttonRect.yMax), new Vector2(125, 200));
            customPickerWindow.Show(popupPosition, "Select Item Type");
        }

        private void SelectExistingItem() {
            var addBtn = this.Q<Button>("AddButton");
            var customPickerWindow = CustomPickerWindow.GetInstance();

            string[] guids = AssetDatabase.FindAssets("t:Item");

            foreach (var guid in guids) {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = System.IO.Path.GetFileNameWithoutExtension(path);

                customPickerWindow.AddItem(
                    $"{name} <color=#888888>({path})</color>",
                    () => {
                        var item = AssetDatabase.LoadAssetAtPath<Item>(path);
                        AddItem(-1, item);
                    },
                    icon: AssetDatabase.GetCachedIcon(path) as Texture2D
                );
            }

            var buttonRect = addBtn.worldBound;
            var popupPosition = new Rect(new Vector2(buttonRect.x, buttonRect.yMax), new Vector2(125, 200));
            customPickerWindow.Show(popupPosition, "Select Item");
        }

        #region Bind/Unbind

        public void Bind(ItemDatabase itemDatabase) {
            this.itemDatabase = itemDatabase;
            ClearFilter();
        }

        public void Unbind() {
            itemDatabase = null;
            ClearFilter();
        }


        public void Refresh() {
            UpdateSearch();
        }

        #endregion
    }
}
