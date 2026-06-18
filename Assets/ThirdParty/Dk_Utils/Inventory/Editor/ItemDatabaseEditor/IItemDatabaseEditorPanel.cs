using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine.UIElements;

namespace Dk_Utils.Inventory.Editor {
    internal abstract class IItemDatabaseEditorPanel : VisualElement{

        public string panelName;

        public abstract void Bind(ItemDatabase itemDatabase);

        public abstract void Unbind();

        public abstract void Refresh();
    }
}
