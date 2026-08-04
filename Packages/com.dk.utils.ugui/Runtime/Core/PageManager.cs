using Dk_Utils.UGUI.Navigation;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dk_Utils.UGUI {
    [RequireComponent(typeof(CanvasScaler))]
    [RequireComponent(typeof(CanvasGroup))]
    public class PageManager : MonoBehaviour {

        public List<PageGroupConfig> pageGroupConfigs;
        public List<Dialog> dialogPrefabs;
        public bool showOnAwake = false;
        public string defaultPageGroupName;

        protected List<Dialog> dialogs;
        protected List<PageGroup> pageGroups;

        public PageGroup currentPageGroup { get; protected set; }
        protected bool isInitialized = false;


        public event Action<string, string> onPageGroupChange;

        public bool isVisible { get; private set; } = false;
        internal int focusedLayer { get; private set; } = int.MinValue;
        public UINavigationHandler navigationHandler { get; private set; }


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

        internal void Initialize() {
            if (!isInitialized) {
                navigationHandler = new(this);

                InitializePageGroups();
                InitializeDialogs();

                isInitialized = true;
                OnInitialize();
            }
        }

        private void InitializePageGroups() {
            pageGroups = new List<PageGroup>();
            foreach (var config in pageGroupConfigs) {
                var pageGroup = PageGroup.CreateInstance(this, config);
                pageGroup.onOpened += OnPageGroupOpened;
                pageGroup.onClosed += OnPageGroupClosed;
                pageGroups.Add(pageGroup);
            }
        }
        private void OnPageGroupOpened(UIComponent obj) {
            if (currentPageGroup != obj) {
                var lastPageGroup = currentPageGroup;
                currentPageGroup = obj as PageGroup;
                lastPageGroup.Close();
            }
        }

        private void OnPageGroupClosed(UIComponent component) {
            if (currentPageGroup == null) {
                OpenPageGroup(defaultPageGroupName);
            }
        }


        private void InitializeDialogs() {
            dialogs = new List<Dialog>();
            foreach (var dialog in dialogPrefabs) {
                Dialog instance = Instantiate(dialog, transform);
                instance.name = dialog.ComponentName;
                instance.Initialize(this);
                instance.CloseDialog();
                dialogs.Add(instance);
            }
        }

        protected virtual void OnInitialize() { }


        #region Open/Close Page Group

        public void OpenPageGroupOnPage(string pageGroupName, string pageName) {
            if (string.IsNullOrEmpty(pageGroupName)) {
                return;
            }

            PageGroup pageController = null;
            foreach (var instance in pageGroups) {
                if (instance != null && string.Equals(instance.config.name, pageGroupName, StringComparison.OrdinalIgnoreCase)) {
                    pageController = instance;
                    break;
                }
            }

            if (pageController == null) {
                Debug.LogError($"Page Group '{pageGroupName}' not found'.");
                return;
            }

            if (pageController.HasPage(pageName)) {
                if (currentPageGroup != null) {
                    currentPageGroup.Close();
                }
                currentPageGroup = pageController;
                currentPageGroup.OpenOnPage(pageName);
            }
        }


        public void OpenPageGroup(string pageGroupName) {
            string lastGroupPageName = string.Empty;
            if (currentPageGroup != null) {
                lastGroupPageName = currentPageGroup.ComponentName;
                currentPageGroup.Close();
            }

            foreach (var controller in pageGroups) {
                if (string.Equals(controller.ComponentName, pageGroupName, StringComparison.OrdinalIgnoreCase)) {
                    currentPageGroup = controller;
                }
            }

            currentPageGroup.Open();
            onPageGroupChange?.Invoke(lastGroupPageName, pageGroupName);
            currentPageGroup.onClosed -= OnActivePageGroupClose;
        }

        public bool IsDefaultPageGroup(PageGroup pageGroup) {
            return pageGroup && defaultPageGroupName.Equals(pageGroup.ComponentName);
        }


        #endregion
        public Dialog RequestDialog(string dialogName, bool force) {
            Dialog dialog = currentPageGroup?.GetDialog(dialogName) ??
                dialogs.Find(d => string.Equals(d.ComponentName, dialogName, StringComparison.OrdinalIgnoreCase));

            if (dialog != null) {
                if (dialog.InUse()) {
                    if (force) {
                        dialog.CloseDialog();
                    }
                    else
                        return null;
                }
                return dialog;
            }
            else {
                Debug.LogError($"Dialog '{dialogName}' not found in panel stack.");
                return null;
            }
        }


        public void OnActivePageGroupClose(UIComponent uIComponent) {
            if (currentPageGroup != null) {
                currentPageGroup.onClosed -= OnActivePageGroupClose;
                currentPageGroup = null;
            }
            isVisible = false;
            gameObject.SetActive(false);
        }

        public bool RequestFocus(UIComponent targetComponent, bool enableFocus) {
            if (currentFocusedComponent == targetComponent && isFocused == enableFocus) {
                return false;
            }

            if (currentFocusedComponent == null && !enableFocus) {
                return false;
            }

            targetComponent.canvasGroup.ignoreParentGroups = enableFocus;
            rootCanvasGroup.blocksRaycasts = !enableFocus;

            currentFocusedComponent = enableFocus ? targetComponent : null;
            isFocused = enableFocus;

            return true;
        }

        public UIComponent HandleNavigationRequest(UIComponent source, string command) {
            return navigationHandler.HandleNavigationRequest(source, command);
        }
    }
}