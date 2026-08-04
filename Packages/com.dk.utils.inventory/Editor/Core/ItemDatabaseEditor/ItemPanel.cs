using Dk_Utils.Inventory;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.Editor.Inventory {
    internal class ItemPanel : IItemDatabaseEditorPanel {
        private ItemDatabase source;
        private int activeTargetIndex = -1;

        private ItemListView itemListView;
        private ItemInfoPanel itemInfoPanel;

        public ItemPanel() {
            panelName = "Item";

            UpdateStyle();

            Add(itemListView = new ItemListView());
            Add(itemInfoPanel = new ItemInfoPanel());
        }


        private void UpdateStyle() {
            style.flexDirection = FlexDirection.Row;
            style.flexGrow = 1;
        }

        private EditorWindow GetEditorWindow() {
            ItemDatabaseEditorWindow[] windows = Resources.FindObjectsOfTypeAll<ItemDatabaseEditorWindow>();
            foreach (var window in windows) {
                if (window.itemDatabase == source) {
                    return window;
                }
            }
            return null;
        }


        #region Bind/Unbind
        public override void Bind(ItemDatabase database) {
            source = database;

            BindPanels();
            SetActiveSelection(-1);
        }

        public override void Unbind() {
            source = null;

            UnbindPanels();
        }


        private void BindPanels() {
            itemListView.Bind(source);
            itemInfoPanel.Bind(source);
            itemListView.OnItemSelect += SetActiveSelection;
        }

        private void UnbindPanels() {
            itemListView.Unbind();
            itemInfoPanel.Unbind();
            itemListView.OnItemSelect -= SetActiveSelection;
        }

        #endregion

        #region Item Selection

        private void SetActiveSelection(int index) {

            if (index < 0 ||
                index >= source.items.Count ||
                source.items[index].item == null
                ) {
                activeTargetIndex = -1;
            }
            else {
                activeTargetIndex = index;
            }

            itemListView.Select(activeTargetIndex);
            itemInfoPanel.SetSelection(activeTargetIndex);
        }

        #endregion

        #region Refresh

        public override void Refresh() {
            itemListView.Refresh();
            SetActiveSelection(activeTargetIndex);
        }


        #endregion
    }
}
