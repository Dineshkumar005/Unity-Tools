using Dk_Utils.EditorTools;
using UnityEditor;
using UnityEngine.UIElements;

namespace Dk_Utils.Quests.Editor {
    internal class QuestInfoPanel : VisualElement {
        private QuestHeaderView headerView;
        private QuestView questView;
        private QuestActionsPanel actionsPanel;

        private QuestDatabase questDatabase;
        private int activeSelectionIndex;

        private QuestSO activeItem;
        private SerializedObject serializedObject;
        private VisualElement container;

        public QuestInfoPanel() {
            ApplyStyles();
            CreateViews();
        }

        private void CreateViews() {
            container = new VisualElement();
            container.style.flexDirection = FlexDirection.Row;

            container.style.flexGrow = 1;
            container.style.flexShrink = 1;

            var itemInfoContainer = new VisualElement();
            itemInfoContainer.style.flexGrow = 1;
            itemInfoContainer.style.flexShrink = 1;

            itemInfoContainer.Add(headerView = new QuestHeaderView());
            itemInfoContainer.Add(questView = new QuestView());

            container.Add(itemInfoContainer);
            container.Add(actionsPanel = new QuestActionsPanel());
            Add(container);
        }

        private void ApplyStyles() {
            style.flexGrow = 1;
            style.flexShrink = 1;
        }

        private QuestSO GetSelectedItem() {
            if (IsSelectionValid()) {
                return questDatabase.quests[activeSelectionIndex];
            }
            return null;
        }

        private bool IsSelectionValid() {
            if (questDatabase == null) {
                return false;
            }

            if (activeSelectionIndex < 0 || activeSelectionIndex >= questDatabase.quests.Count) {
                return false;
            }

            return questDatabase.quests[activeSelectionIndex] != null;
        }

        public void SetSelection(int index) {
            activeSelectionIndex = index;
            var newActiveItem = GetSelectedItem();
            if (newActiveItem && newActiveItem != activeItem) {
                serializedObject?.Dispose();
            }

            activeItem = newActiveItem;

            if (!IsSelectionValid()) {
                serializedObject?.Dispose();
                headerView.UpdateSelection(null, -1);
                questView.UpdateSelection(null, null);
                container.Hide();
                return;
            }

            container.Show();
            serializedObject = new SerializedObject(activeItem);

            headerView.UpdateSelection(questDatabase, activeSelectionIndex);
            questView.UpdateSelection(activeItem, serializedObject);
            actionsPanel.UpdateSelection(activeItem, serializedObject);
        }

        public void Bind(QuestDatabase database) {
            this.questDatabase = database;
            actionsPanel.BindItemDatabase(database);
        }

        public void Unbind() {
            questDatabase = null;
            actionsPanel.UnbindItemDatabase();
            SetSelection(-1);
        }
    }
}
