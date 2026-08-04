using Dk_Utils.Quests;
using UnityEngine.UIElements;

namespace Dk_Utils.Editor.Quests {
    internal class QuestsPanel : VisualElement {
        private QuestDatabase questDatabase;
        private int activeTargetIndex = -1;

        private QuestListView questListView;
        private QuestInfoPanel questInfoPanel;


        public QuestsPanel() {
            UpdateStyle();

            Add(questListView = new QuestListView());
            Add(questInfoPanel = new QuestInfoPanel());
        }

        private void UpdateStyle() {
            style.flexDirection = FlexDirection.Row;
            style.flexGrow = 1;
        }

        #region Bind/Unbind
        public void Bind(QuestDatabase database) {
            questDatabase = database;

            BindPanels();
            SetActiveSelection(-1);
        }

        public void Unbind(QuestDatabase questDatabase) {
            questDatabase = null;
            UnbindPanels();
        }

        private void BindPanels() {
            questListView.Bind(questDatabase);
            questInfoPanel.Bind(questDatabase);
            questListView.OnItemSelect += SetActiveSelection;
        }

        private void UnbindPanels() {
            questListView.Unbind();
            questInfoPanel.Unbind();
            questListView.OnItemSelect -= SetActiveSelection;
        }

        #endregion

        #region Item Selection

        private void SetActiveSelection(int index) {

            if (index < 0 ||
                index >= questDatabase.quests.Count ||
                questDatabase.quests[index] == null
                ) {
                activeTargetIndex = -1;
            }
            else {
                activeTargetIndex = index;
            }

            questListView.Select(activeTargetIndex);
            questInfoPanel.SetSelection(activeTargetIndex);
        }

        #endregion

        #region Refresh

        public void Refresh() {
            questListView.Refresh();
            SetActiveSelection(activeTargetIndex);
        }

        #endregion
    }
}
