using Dk_Utils.Extensions;
using Dk_Utils.Inventory;
using UnityEditor;
using UnityEngine.UIElements;

namespace Dk_Utils.Editor.Inventory {
    internal class ItemInfoPanel : VisualElement {

        private ItemHeaderView headerView;
        private ItemView itemView;
        private ItemActionsPanel actionsPanel;

        private ItemDatabase itemDatabase;
        private int activeSelectionIndex;

        private Item activeItem;
        private SerializedObject serializedObject;
        private VisualElement container;

        public ItemInfoPanel() {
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

            itemInfoContainer.Add(headerView = new ItemHeaderView());
            itemInfoContainer.Add(itemView = new ItemView());

            container.Add(itemInfoContainer);
            container.Add(actionsPanel = new ItemActionsPanel());
            Add(container);
        }

        private void ApplyStyles() {
            style.flexGrow = 1;
            style.flexShrink = 1;
        }

        private Item GetSelectedItem() {
            if (IsSelectionValid()) {
                return itemDatabase.items[activeSelectionIndex].item;
            }
            return null;
        }


        private bool IsSelectionValid() {
            if (itemDatabase == null) {
                return false;
            }

            if (activeSelectionIndex < 0 || activeSelectionIndex >= itemDatabase.items.Count) {
                return false;
            }

            return itemDatabase.items[activeSelectionIndex] != null;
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
                itemView.UpdateSelection(null, null);
                container.Hide();
                return;
            }

            container.Show();
            serializedObject = new SerializedObject(activeItem);

            headerView.UpdateSelection(itemDatabase, activeSelectionIndex);
            itemView.UpdateSelection(activeItem, serializedObject);
            actionsPanel.UpdateSelection(activeItem, serializedObject);
        }

        public void Bind(ItemDatabase database) {
            this.itemDatabase = database;
            actionsPanel.BindItemDatabase(database);
        }

        public void Unbind() {
            itemDatabase = null;
            actionsPanel.UnbindItemDatabase();
            SetSelection(-1);
        }
    }
}
