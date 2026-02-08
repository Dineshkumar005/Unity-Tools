using Dk_Utils.EditorTools;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace Dk_Utils.UGUI
{
    [RequireComponent(typeof(Canvas))]
    [RequireComponent(typeof(GraphicRaycaster))]
    public class Page : UIComponent
    {
        public string pageName = "Page";
        public bool isPersistent = false;

        public bool isVisible { get; protected set; } = false;
        public bool isInitialized { get; protected set; } = false;


        public Action onPageOpen;
        public Action onPageClose;

        internal Action<Page, string> requestAction;
        internal Func<string, Dialog> requestDialog;

        public GameObject target { get; set; }


        protected override void Awake() {
            base.Awake();

            Canvas canvas = GetComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = layer;
        }

        public virtual void Initialize() {
        }

        public virtual bool OpenPage(params object[] args) {
            isVisible = true;
            gameObject.SetActive(true);
            isInitialized = true;

            onPageOpen?.Invoke();

            return true;
        }

        public virtual bool ClosePage() {
            if (isVisible && isFocused) {
                return false;
            }

            isVisible = false;
            gameObject.SetActive(false);

            onPageClose?.Invoke();
            return true;
        }

        public virtual void GoToPage(string pageName) {
            requestAction?.Invoke(this, $"Open:Page:{pageName}");
        }

        public Dialog RequestDialog(string dialogName, bool open = true) {
            if (requestDialog != null) {
                Dialog dialog = requestDialog(dialogName);
                if (dialog != null) {
                    if (open) {
                        dialog.OpenDialog(this);
                    }
                    return dialog;
                } else {
                    Debug.LogError($"Dialog '{dialogName}' not found.");
                }
            } else {
                Debug.LogError("RequestDialog function is not set.");
            }

            return null;
        }

        public virtual void PageRequest(string request) {
            requestAction?.Invoke(this, request);
        }
    }
}