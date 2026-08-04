using Dk_Utils.Extensions;
using Dk_Utils.Quests;
using UnityEditor;
using UnityEngine.UIElements;

namespace Dk_Utils.Editor.Quests {
    internal class QuestHeaderView : VisualElement {

        private QuestDatabase source;
        private int activeSelectionIndex;

        public QuestHeaderView() {
            ApplyStyles();
            CreateQuestHeaderContainer();
        }

        private void ApplyStyles() {
            style.SetMargin(5, 5, 5, 5);
            style.SetPadding(5, 5, 5, 5);
            AddToClassList("dark-bg");
        }

        private void CreateQuestHeaderContainer() {
            name = "QuestHeaderContainer";

            var nameContainer = new VisualElement();
            nameContainer.style.flexGrow = 0;
            nameContainer.style.flexDirection = FlexDirection.Row;
            nameContainer.style.alignItems = Align.Center;
            Add(nameContainer);

            var label = new Label();
            label.text = "Name :";
            nameContainer.Add(label);

            var nameLabel = new Label();
            nameLabel.name = "QuestNameLabel";
            nameLabel.style.flexGrow = 1;
            nameLabel.style.flexShrink = 1;
            nameLabel.style.maxWidth = 200;
            nameContainer.Add(nameLabel);

            var nameField = new TextField();
            nameField.name = "QuestNameField";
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

            var deleteBtn = new Button();
            deleteBtn.name = "DeleteItemButton";
            deleteBtn.text = "Delete";
            deleteBtn.AddToClassList("btn");
            deleteBtn.AddToClassList("delete-btn");
            deleteBtn.clicked += () => {
                QuestEditorUtility.RemoveQuest(source, activeSelectionIndex);
            };
            nameContainer.Add(deleteBtn);

            var questIDField = new TextField();
            questIDField.name = "QuestIDField";
            questIDField.label = "Quest ID";
            questIDField.RegisterValueChangedCallback(OnQuestIDChange);
            Add(questIDField);
        }

        private QuestSO GetSelectedItem() {
            if (activeSelectionIndex < 0 || activeSelectionIndex >= source.quests.Count) {
                return null;
            }
            return source.quests[activeSelectionIndex];
        }

        private void OnQuestIDChange(ChangeEvent<string> e) {
            //-- is valid id
            if (string.IsNullOrWhiteSpace(e.newValue)) {
                RepaintHeader(WarningLevel.Error);
            }
            else if (QuestEditorUtility.HaveDuplicateIDs(source, activeSelectionIndex, e.newValue)) {
                RepaintHeader(WarningLevel.Warning);
            }
            else {
                RepaintHeader();
            }

            var questSO = source.quests[activeSelectionIndex];
            Undo.RegisterCompleteObjectUndo(questSO, "Change Quest ID");
            questSO.info.QuestID = e.newValue;
        }

        private void OnRenameStart(ClickEvent e) {
            if (e.clickCount == 2) {
                var nameField = this.Q<TextField>("QuestNameField");
                var nameLabel = this.Q<Label>("QuestNameLabel");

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

            if (QuestEditorUtility.HaveDuplicateQuestSONames(source, activeSelectionIndex, name)) {
                RepaintHeader(WarningLevel.Warning);
                return;
            }

            if (!IsValidAssetName(name)) {
                RepaintHeader(WarningLevel.Warning);
                return;
            }

            RepaintHeader();
        }

        private bool IsValidAssetName(string name) {
            if (string.IsNullOrWhiteSpace(name))
                return false;

            char[] invalid = System.IO.Path.GetInvalidFileNameChars();

            return name.IndexOfAny(invalid) < 0;
        }

        private void OnRenameEnd(FocusOutEvent e) {
            var nameField = this.Q<TextField>("QuestNameField");
            var nameLabel = this.Q<Label>("QuestNameLabel");

            var quest = GetSelectedItem();

            var name = nameField.value.Trim();
            RepaintHeader();


            if (string.IsNullOrEmpty(name)) {
                nameField.SetValueWithoutNotify(quest.name);
                return;
            }

            if (QuestEditorUtility.HaveDuplicateQuestSONames(source, activeSelectionIndex, name)) {
                nameField.SetValueWithoutNotify(quest.name);
                return;
            }

            if (!IsValidAssetName(name)) {
                nameField.SetValueWithoutNotify(quest.name);
                return;
            }

            QuestEditorUtility.Rename(quest, name);

            nameField.Hide();
            nameLabel.Show();

            nameLabel.text = quest.name;
            RepaintHeader();
        }

        private void RepaintHeader(WarningLevel? warningLevel = null) {
            var questSO = source.quests[activeSelectionIndex];
            var newWarningLevel = WarningLevel.None;
            if (warningLevel != null) {
                newWarningLevel = warningLevel.Value;
            }
            else {

                if (string.IsNullOrWhiteSpace(questSO.info.QuestName)) {
                    RepaintHeader(WarningLevel.Error);
                    return;
                }

                if (string.IsNullOrWhiteSpace(questSO.info.QuestID)) {
                    RepaintHeader(WarningLevel.Error);
                    return;
                }

                if (QuestEditorUtility.HaveDuplicateQuestSONames(source, activeSelectionIndex)
                    || QuestEditorUtility.HaveDuplicateIDs(source, activeSelectionIndex, questSO.info.QuestID)) {
                    RepaintHeader(WarningLevel.Warning);
                }
            }

            this.ToggleInClassList("dark-bg", warningLevel == WarningLevel.None);
            this.ToggleInClassList("warning-bg", warningLevel == WarningLevel.Warning);
            this.ToggleInClassList("error-bg", warningLevel == WarningLevel.Error);
        }

        private void UpdateItemHeader() {
            var item = GetSelectedItem();
            if (item == null) {
                return;
            }

            var idField = this.Q<TextField>("QuestIDField");
            var nameField = this.Q<TextField>("QuestNameField");
            var nameLabel = this.Q<Label>("QuestNameLabel");

            idField.value = item.info.QuestID;
            nameField.value = item.name;
            nameLabel.text = string.IsNullOrEmpty(item.name) ? "Unnamed" : item.name;
            RepaintHeader();
        }

        private void ClearItemHeader() {
            source = null;
            activeSelectionIndex = -1;
        }

        public void UpdateSelection(QuestDatabase questDatabase, int index) {
            activeSelectionIndex = index;
            if (index == -1) {
                ClearItemHeader();
                return;
            }

            source = questDatabase;
            UpdateItemHeader();
        }
    }
}
