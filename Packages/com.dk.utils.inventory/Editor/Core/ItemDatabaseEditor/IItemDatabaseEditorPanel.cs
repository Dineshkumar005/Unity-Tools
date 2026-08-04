using Dk_Utils.Inventory;
using UnityEngine.UIElements;

namespace Dk_Utils.Editor.Inventory {
    internal abstract class IItemDatabaseEditorPanel : VisualElement {

        public string panelName;

        public abstract void Bind(ItemDatabase itemDatabase);

        public abstract void Unbind();

        public abstract void Refresh();
    }
}
