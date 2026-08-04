using UnityEngine;

namespace Dk_Utils.UGUI {

    public class Page : UIContainer {
        protected override void OnInitialize() {
            Canvas canvas = GetComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = layer;
        }

        public virtual void Initialize() {
            isInitialized = true;
        }

        protected override string GetComponentType() {
            return "Page";
        }

        public virtual void GoToPage(string pageName) {
            SendNavigationRequest($"Open:Page:{pageName}");
        }

        private void OnDialogClose(UIComponent component) {
            component.onClosed -= OnDialogClose;
        }

    }
}