using Dk_Utils.EditorTools;
using Dk_Utils.Extensions;
using System.Xml;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static UnityEngine.Audio.ProcessorInstance.AvailableData;

namespace Dk_Utils.Inventory.Editor {
    internal class ItemHeaderView : VisualElement{

        private ItemDatabase source;
        private int activeSelectionIndex;

        public ItemHeaderView() {
            ApplyStyles();
            CreateItemHeaderContainer();
        }

        private void ApplyStyles() {
            style.SetMargin(5, 5, 5, 5);
            style.SetPadding(5, 5, 5, 5);
            AddToClassList("dark-bg");
        }

        private void CreateItemHeaderContainer() {
            name = "ItemHeaderContainer";

            var nameContainer = new VisualElement();
            nameContainer.style.flexGrow = 0;
            nameContainer.style.flexDirection = FlexDirection.Row;
            nameContainer.style.alignItems = Align.Center;
            Add(nameContainer);

            var label = new Label();
            label.text = "Name :";
            nameContainer.Add(label);

            var nameLabel = new Label();
            nameLabel.name = "ItemNameLabel";
            nameLabel.style.flexGrow = 1;
            nameLabel.style.flexShrink = 1;
            nameLabel.style.maxWidth = 200;
            nameContainer.Add(nameLabel);

            var nameField = new TextField();
            nameField.name = "ItemNameField";
            nameField.label = "";
            nameField.style.flexGrow = 1;
            nameField.style.flexShrink = 1;
            nameField.style.maxWidth = 200;
            nameField.labelElement.style.width = 40;
            nameField.labelElement.style.minWidth = 40;
            nameField.selectAllOnFocus = true;

            nameField.Hide();
            nameContainer.Add(nameField);

            nameLabel.RegisterCallback<ClickEvent>(OnRenameStart);
            nameField.RegisterValueChangedCallback(OnRename);
            nameField.RegisterCallback<FocusOutEvent>(OnRenameEnd);

            var nameContainerFiller = new VisualElement();
            nameContainerFiller.style.flexGrow = 1;
            nameContainerFiller.style.flexShrink = 1;
            nameContainer.Add(nameContainerFiller);

            var idLabel = new Label();
            idLabel.name = "ItemIDLabel";
            idLabel.text = "itemId";
            idLabel.RegisterCallback<MouseDownEvent>(CopyItemID);
            nameContainer.Add(idLabel);

            var deleteBtn = new Button();
            deleteBtn.name = "DeleteItemButton";
            deleteBtn.text = "Delete";
            deleteBtn.AddToClassList("btn");
            deleteBtn.AddToClassList("delete-btn");
            deleteBtn.clicked += () => {
                ItemAssetUtility.RemoveItem(source, activeSelectionIndex);
            };
            nameContainer.Add(deleteBtn);

            var categoryField = new DropdownField();
            categoryField.name = "ItemCategory";
            categoryField.label = "Category";
            categoryField.RegisterCallback<ClickEvent>(OnSelectCategory);
            Add(categoryField);
        }

        private Item GetSelectedItem() {
            if (activeSelectionIndex < 0 || activeSelectionIndex >= source.items.Count) {
                return null;
            }
            return source.items[activeSelectionIndex].item;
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

        private void OnSelectCategory(ClickEvent e) {
            var categoryField = this.Q<DropdownField>("ItemCategory");

            var picker = CustomPickerWindow.GetInstance();
            var window = ItemAssetUtility.GetEditorWindow(source);

            foreach (var category in source.itemCategories) {
                picker.AddItem(
                    category.name,
                    () => {
                        var item = GetSelectedItem();
                        if (item == null) {
                            return;
                        }

                        Undo.RegisterCompleteObjectUndo(item, "Change Item Category");
                        item.categoryID = category.ID;
                        AssetDatabase.SaveAssetIfDirty(item);
                        categoryField.value = category.name;
                        window.Focus();
                    }
                );
            }

            picker.Show(categoryField.worldBound, "Select Category", parentWindow: window);
        }

        private void OnRenameStart(ClickEvent e) {
            if (e.clickCount == 2) {
                var nameField = this.Q<TextField>("ItemNameField");
                var nameLabel = this.Q<Label>("ItemNameLabel");

                nameField.userData = nameField.value;
                nameLabel.Hide();
                nameField.Show();
                nameField.Focus();
            }
        }

        private void OnRename(ChangeEvent<string> e) {
            var name = e.newValue.Trim();

            if (string.IsNullOrEmpty(name)) {
                RepaintHeader(WarningLevel.Error);
                return;
            }

            if (ItemDatabaseUtility.HaveDuplicateItemNames(source, activeSelectionIndex, name)) {
                RepaintHeader(WarningLevel.Warning);
                return;
            }

            if (!IsValidAssetName(name)) {
                RepaintHeader(WarningLevel.Warning);
                return;
            }

            RepaintHeader(WarningLevel.None);
        }

        private bool IsValidAssetName(string name) {
            if (string.IsNullOrWhiteSpace(name))
                return false;

            char[] invalid = System.IO.Path.GetInvalidFileNameChars();

            return name.IndexOfAny(invalid) < 0;
        }

        private void OnRenameEnd(FocusOutEvent e) {
            var nameField = this.Q<TextField>("ItemNameField");
            var nameLabel = this.Q<Label>("ItemNameLabel");

            var item = GetSelectedItem();

            var name = nameField.value.Trim();
            RepaintHeader(WarningLevel.None);


            if (string.IsNullOrEmpty(name)) {
                nameField.SetValueWithoutNotify(item.name);
                return;
            }

            if (ItemDatabaseUtility.HaveDuplicateItemNames(source, activeSelectionIndex, name)) {
                nameField.SetValueWithoutNotify(item.name);
                return;
            }

            if (!IsValidAssetName(name)) {
                nameField.SetValueWithoutNotify(item.name);
                return;
            }

            ItemAssetUtility.Rename(item, name);

            nameField.Hide();
            nameLabel.Show();

            nameLabel.text = item.name;
            RepaintHeader(WarningLevel.None);
        }


        private void RepaintHeader(WarningLevel warningLevel) {
            this.ToggleInClassList("dark-bg", warningLevel == WarningLevel.None);
            this.ToggleInClassList("warning-bg", warningLevel == WarningLevel.Warning);
            this.ToggleInClassList("error-bg", warningLevel == WarningLevel.Error);
        }

        private void UpdateItemHeader() {
            var item = GetSelectedItem();
            if (item == null) {
                return;
            }

            var idLabel = this.Q<Label>("ItemIDLabel");
            var nameField = this.Q<TextField>("ItemNameField");
            var nameLabel = this.Q<Label>("ItemNameLabel");
            var itemCategory = this.Q<DropdownField>("ItemCategory");

            idLabel.text = item.ID.ToString();
            nameField.value = item.name;
            nameLabel.text = string.IsNullOrEmpty(item.name) ? "Unnamed" : item.name;
            itemCategory.value = ItemDatabaseUtility.GetCategory(source, item.categoryID)?.name ?? "Uncategorized";
            RepaintHeader(WarningLevel.None);
        }

        private void ClearItemHeader() {
            source = null;
            activeSelectionIndex = -1;
        }


        public void UpdateSelection(ItemDatabase itemDatabase, int index) {
            activeSelectionIndex = index;
            if(index == -1) {
                ClearItemHeader();
                return;
            }

            source = itemDatabase;
            UpdateItemHeader();
        }
    }
}
