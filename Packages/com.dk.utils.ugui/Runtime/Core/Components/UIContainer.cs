using UnityEngine;
using UnityEngine.UI;

namespace Dk_Utils.UGUI {

    [RequireComponent(typeof(Canvas))]
    [RequireComponent(typeof(GraphicRaycaster))]
    public class UIContainer : UIComponent {

        private CanvasGroup parentCanvasGroup;

        internal override void Awake() {
            base.Awake();
            RefreshParent();
        }

        protected override void OnTransformParentChanged() {
            base.OnTransformParentChanged();
            RefreshParent();
        }

        protected virtual void OnCanvasGroupChanged() {
            ApplyParentState();
        }

        private void RefreshParent() {
            parentCanvasGroup = transform.parent
                ? transform.parent.GetComponentInParent<CanvasGroup>()
                : null;

            ApplyParentState();
        }

        private void ApplyParentState() {
            if (!parentCanvasGroup || !canvasGroup || canvasGroup.ignoreParentGroups) {
                return;
            }

            // Prevents unnecessary C++ interop and UI dirtying
            if (canvasGroup.blocksRaycasts != parentCanvasGroup.blocksRaycasts) {
                canvasGroup.blocksRaycasts = parentCanvasGroup.blocksRaycasts;
            }
        }
    }
}
