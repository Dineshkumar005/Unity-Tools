using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dk_Utils.UGUI
{
    [RequireComponent(typeof(CanvasScaler))]
    [RequireComponent(typeof(CanvasGroup))]
    public class PageManager : MonoBehaviour
    {
        public List<PageGroup> pageGroups;
        public List<Dialog> dialogs;
        public bool showOnAwake = false;
        public string defaultPageGroupName;

        protected List<Dialog> dialogInstances;
        protected List<PageGroup> pageGroupInstances;


        protected PageGroup currentPageGroup;
        protected bool isInitialized = false;

        public bool isVisible = false;
        internal int focusedLayer { get; private set; } = int.MinValue;

        protected SortedList<int, Dialog> activeDialogs = new SortedList<int, Dialog>();

        protected UIComponent currentFocusedComponent;
        protected CanvasGroup rootCanvasGroup;
        protected bool isFocused;

        protected void Awake() {
            rootCanvasGroup = GetComponent<CanvasGroup>();

            if (showOnAwake) {
                gameObject.SetActive(true);
            }
        }

        public void Start() {
            if (!isInitialized) {
                Initialize();
            }

            if (showOnAwake) {
                if (!string.IsNullOrEmpty(defaultPageGroupName)) {
                    OpenPageGroup(defaultPageGroupName);
                }
                else {
                    Debug.LogError("default page group is not specified.");
                }
            }
        }

        public void Initialize() {
            if (!isInitialized) {
                pageGroupInstances = new List<PageGroup>();
                foreach (var panel in pageGroups) {
                    if (panel != null) {
                        PageGroup instance = Instantiate(panel, transform);
                        instance.name = panel.groupName;
                        instance.Initialize(this);
                        pageGroupInstances.Add(instance);
                    }
                }
                dialogInstances = new List<Dialog>();
                foreach (var dialog in dialogs) {
                    if (dialog != null) {
                        Dialog instance = Instantiate(dialog, transform);
                        instance.name = dialog.dialogName;
                        instance.Initialize(this);
                        instance.CloseDialog();
                        dialogInstances.Add(instance);
                    }
                }

                isInitialized = true;
            }
        }

        public void OpenPageGroupOnPage(string pageGroupName, string pageName) {
            if(string.IsNullOrEmpty(pageGroupName)) {
                return;
            }

            PageGroup uIPageGroup = null;
            foreach (var instance in pageGroupInstances) {
                if (instance != null && string.Equals(instance.groupName, pageGroupName, StringComparison.OrdinalIgnoreCase)) {
                    uIPageGroup = instance;
                    break;
                }
            }

            if (uIPageGroup == null) {
                Debug.LogError($"Page Group '{pageGroupName}' not found'.");
                return;
            }

            if (uIPageGroup.HasPage(pageName)) {
                if (currentPageGroup != null) {
                    currentPageGroup.Close();
                }
                currentPageGroup = uIPageGroup;
                currentPageGroup.OpenOnPage(pageName);
            }
        }


        public void OpenPageGroup(string pageGroupName) {
            if (currentPageGroup != null) {
                currentPageGroup.Close();
            }

            foreach(var pageGroup in pageGroupInstances) {
                if(string.Equals(pageGroup.groupName, pageGroupName, StringComparison.OrdinalIgnoreCase)) {
                    currentPageGroup = pageGroup;
                }
            }

            currentPageGroup.Open();
        }

        public Dialog RequestDialog(string dialogName) {
            Dialog dialog = dialogInstances.Find(d => string.Equals(d.dialogName, dialogName, StringComparison.OrdinalIgnoreCase));
            if (dialog != null) {
                return dialog;
            }
            else {
                Debug.LogError($"Dialog '{dialogName}' not found in panel stack.");
                return null;
            }
        }


        public void ClosePageGroup() {
            if (currentPageGroup != null) {
                currentPageGroup.Close();
            }
            isVisible = false;
            gameObject.SetActive(false);
        }

        public bool RequestFocus(UIComponent targetComponent, bool enableFocus) {
            if(currentFocusedComponent == targetComponent && isFocused == enableFocus) {
                return false;
            }

            if(currentFocusedComponent == null && !enableFocus) {
                return false;
            }

            targetComponent.interactable = enableFocus;
            rootCanvasGroup.blocksRaycasts = !enableFocus;

            currentFocusedComponent = enableFocus ? targetComponent : null;
            isFocused = enableFocus;
            
            return true;
        }
    }
}