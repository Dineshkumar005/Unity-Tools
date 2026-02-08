using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Dk_Utils.UGUI
{

    [RequireComponent(typeof(CanvasGroup))]
    public class UIComponent : MonoBehaviour
    {
        public enum NavigationLayer {
            None,
            UpperOnly,
        }

        public int layer = 0; // Layer for sorting panels, can be used for z-ordering in UI

        internal Func<UIComponent, bool, bool> requestFocus;
        internal CanvasGroup canvasGroup;

        [SerializeField] private bool isFocusable = true;
        public NavigationLayer focusNavigation;

        public bool isFocused { get; private set; } = false;

        public bool interactable {
            get => canvasGroup.blocksRaycasts;
            set => canvasGroup.blocksRaycasts = value;
        }



        protected virtual void Awake() {
            canvasGroup = GetComponent<CanvasGroup>();
        }

        public void RequestFocus() {
            if(isFocusable && requestFocus != null && requestFocus.Invoke(this, true)) {
                canvasGroup.ignoreParentGroups = true;
                isFocused = true;
            }
        }

        public void ReleaseFocus() {
            if (isFocusable && requestFocus != null && requestFocus.Invoke(this, false)) {
                canvasGroup.ignoreParentGroups = false;
                isFocused = true;
            }
        }
    }
}