using Dk_Utils.EditorTools;
using System;
using System.Collections.Generic;
using System.Configuration;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.Quests.Editor {
    internal class QuestListView : VisualElement {

        public Action<int> OnItemSelect;

        private List<Type> itemTypes;
        private QuestDatabase questDatabase;
        private readonly List<int> filters = new List<int>();
        private bool ignoreSelection;

        public QuestListView() {
            ApplyStyles();
            CreateItemList();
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
            count.name = "QuestsCount";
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
            label.name = "QuestLabel";
            label.style.flexGrow = 1;
            label.style.flexShrink = 1;
            label.style.SetPadding(1, 1, 1, 2);
            label.style.height = 18;
            label.style.SetMargin(1, 0, 1, 0);
            label.style.overflow = Overflow.Hidden;
            element.Add(label);


            Button createBtn = EditorTools.VisualElementExtensions.CreateButton("CreateNewQuestButton", "CreateAddNew@2x");
            element.Add(createBtn);

            Button chooseBtn = EditorTools.VisualElementExtensions.CreateButton("SelectExistingQuest", "Selectable Icon");
            element.Add(chooseBtn);

            Button removeBtn = EditorTools.VisualElementExtensions.CreateButton("RemoveButton", "CrossIcon");
            element.Add(removeBtn);

            return element;
        }

        private void BindElement(VisualElement element, int listIndex) {
            var label = element.Q<Label>("QuestLabel");
            var removeBtn = element.Q<Button>("RemoveButton");
            var createBtn = element.Q<Button>("CreateNewQuestButton");
            var chooseBtn = element.Q<Button>("SelectExistingQuest");

            removeBtn.Hide();
            createBtn.Hide();
            chooseBtn.Hide();

            int index = GetActualIndex(listIndex);
            var questSO = questDatabase.quests[index];

            bool haveError = false;
            bool haveWarnings = false;
            string toolTipText = string.Empty;


            EventCallback<ClickEvent> selectCallback = e => {
                OnItemSelect?.Invoke(GetActualIndex(index));
            };
            element.RegisterCallbackSafe(selectCallback);

            EventCallback<ClickEvent> chooseCallback = e => {
                var customPickerWindow = CustomPickerWindow.GetInstance();

                AddExistingQuests(customPickerWindow, index, 
                    () => RefreshItem(listIndex));

                var buttonRect = chooseBtn.worldBound;
                var popupPosition = new Rect(new Vector2(buttonRect.x, buttonRect.yMax), new Vector2(125, 200));
                customPickerWindow.Show(popupPosition, "Select Quest");
            };
            chooseBtn.RegisterCallbackSafe(chooseCallback);

            EventCallback<ClickEvent> removeCallback = e => {
                if (QuestEditorUtility.RemoveQuest(questDatabase, index)) {
                    UpdateSearch();
                }
            };
            removeBtn.RegisterCallbackSafe(removeCallback);

            EventCallback<ClickEvent> createCallback = e => {
                if (QuestEditorUtility.AddNewItem(questDatabase, index)) {
                    OnItemSelect?.Invoke(questDatabase.quests.Count - 1);
                    RebuildListView();
                }
            };
            createBtn.RegisterCallbackSafe(createCallback);


            if(questSO == null) {
                haveError = true;
                label.text = $"Quest Missing";
                toolTipText += $"Quest Missing\n";

                removeBtn.Show();
                createBtn.Show();
                chooseBtn.Show();
            } else {
                toolTipText += $"Name: {questSO.info.QuestName}\n";

                label.text = questSO.info.QuestName;
                if (QuestEditorUtility.HaveDuplicateQuestSONames(questDatabase, index)) {
                    toolTipText += "Duplicate Names Found\n";
                    haveWarnings = true;
                }
            }

            label.ToggleInClassList("waring-bg", haveWarnings);
            label.ToggleInClassList("error-bg", haveError);
            label.tooltip = toolTipText.Trim();
        }

        private void UnbindElement(VisualElement element, int index) {
            var removeBtn = element.Q<Button>("RemoveButton");
            removeBtn.UnregisterCallbackSafe<ClickEvent>();

            var chooseBtn = element.Q<Button>("SelectExistingQuest");
            chooseBtn.UnregisterCallbackSafe<ClickEvent>();

            var createBtn = element.Q<Button>("CreateNewQuestButton");
            createBtn.UnregisterCallbackSafe<ClickEvent>();

            element.UnregisterCallbackSafe<ClickEvent>();
        }

        #region Search

        private void Filter(string query) {
            filters.Clear();

            if (questDatabase != null) {

                for (int i = 0; i < questDatabase.quests.Count; i++) {
                    var questSO = questDatabase.quests[i];
                    if (string.IsNullOrEmpty(query)) {
                        filters.Add(i);
                        continue;
                    }

                    if (questSO == null) {
                        continue;
                    }

                    if (questSO.name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) {
                        filters.Add(i);
                        continue;
                    }

                    if (questSO.info.QuestName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) {
                        filters.Add(i);
                        continue;
                    }

                    if (questSO.info.QuestID.ToString().IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) {
                        filters.Add(i);
                        continue;
                    }
                }
            }

            this.Q<TextField>("QuestsCount").value = filters.Count.ToString();
            RebuildListView(string.IsNullOrEmpty(query));
        }

        private void RebuildListView(bool? reoderable = null) {
            var list = this.Q<ListView>("ItemList");
            list.itemsSource = filters;
            list.reorderable = reoderable ?? list.reorderable;
            list.Rebuild();
        }

        private void RefreshItem(int index) {
            var list = this.Q<ListView>("ItemList");
            list.RefreshItem(index);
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


        #region Bind/Unbind

        public void Bind(QuestDatabase questDatabase) {
            this.questDatabase = questDatabase;
            ClearFilter();
        }

        public void Unbind() {
            questDatabase = null;
            ClearFilter();
        }


        public void Refresh() {
            UpdateSearch();
        }

        #endregion

        #region List Actions

        private bool AddItem(int listIndex, QuestSO questSO) {
            if (questSO == null) return false;

            int index = GetActualIndex(listIndex);
            if (index == -1) {
                for (int i = 0; i < questDatabase.quests.Count; i++) {
                    if (questDatabase.quests[i] == questSO) {

                        EditorUtility.DisplayDialog(
                            "Info",
                            "Quest Already Exist.",
                            "OK"
                        );

                        RebuildListView(questSO);
                        return true;
                    }
                }

                using (new UndoScope("Add Quest")) {
                    Undo.RegisterCompleteObjectUndo(questDatabase, "Add Missing Object");

                    questDatabase.quests.Add(questSO);

                    ClearFilter();
                    OnItemSelect?.Invoke(questDatabase.quests.Count - 1);
                }
                return true;
            }

            if (index < 0 || index >= questDatabase.quests.Count) {
                RebuildListView();
                return false;
            }

            using (new UndoScope("Add Quests")) {
                Undo.RegisterCompleteObjectUndo(questDatabase, "Add Missing Object");
                questDatabase.quests[index] = questSO;
                OnItemSelect?.Invoke(listIndex);
                return true;
            }
        }

        private void OnReorder(int oldIndex, int newIndex) {
            Undo.RegisterCompleteObjectUndo(questDatabase, "Reorder Quests");

            var item = questDatabase.quests[oldIndex];
            questDatabase.quests.RemoveAt(oldIndex);
            questDatabase.quests.Insert(newIndex, item);

            EditorUtility.SetDirty(questDatabase);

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
            var addBtn = this.Q<Button>("AddButton");
            var customPickerWindow = CustomPickerWindow.GetInstance();

            customPickerWindow.AddItem(
                "Create New Quest",
                () => {
                    if (QuestEditorUtility.AddNewItem(questDatabase)) {
                        OnItemSelect?.Invoke(questDatabase.quests.Count - 1);
                    }
                }
            );

            AddExistingQuests(customPickerWindow, -1);

            var buttonRect = addBtn.worldBound;
            var popupPosition = new Rect(new Vector2(buttonRect.x, buttonRect.yMax), new Vector2(125, 200));
            customPickerWindow.Show(popupPosition, "Select Quest");
        }


        private void AddExistingQuests(CustomPickerWindow window, int index, Action onComplete = null) {
            string[] guids = AssetDatabase.FindAssets("t:QuestSO");
            var existing = new HashSet<string>();
            foreach (var questSO in questDatabase.quests) {
                if (questSO != null) {
                    existing.Add(AssetDatabase.GUIDFromAssetPath(AssetDatabase.GetAssetPath(questSO)).ToString());
                }
            }

            foreach (var guid in guids) {
                if (existing.Contains(guid)) {
                    continue;
                }

                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = System.IO.Path.GetFileNameWithoutExtension(path);

                window.AddItem(
                    $"{name} <color=#888888>({path})</color>",
                    () => {
                        var item = AssetDatabase.LoadAssetAtPath<QuestSO>(path);
                        AddItem(index, item);
                        onComplete?.Invoke();
                    },
                    icon: AssetDatabase.GetCachedIcon(path) as Texture2D
                );
            }
        }

        #endregion
    }
}
