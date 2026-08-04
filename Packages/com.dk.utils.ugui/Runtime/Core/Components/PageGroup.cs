using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.UGUI {
    public class PageGroup : UIContainer {

        internal PageGroupConfig config { get; set; }

        public event Action onPageOpen;
        public event Action onPageClose;

        protected List<Page> pages = new List<Page>();
        protected List<Dialog> dialogs = new List<Dialog>();

        private List<Page> activePages = new();
        private Dictionary<string, Page> pageDictionary = new Dictionary<string, Page>();

        protected PageManager pageManager;
        private bool isQutting;

        public IReadOnlyList<Page> Pages {
            get => pages.AsReadOnly();
        }

        protected override void OnInitialize() {
            isInitialized = config != null;
        }

        protected override string GetComponentType() {
            return "Group";
        }

        public void Initialize(PageManager pageManager, PageGroupConfig pageGroup) {
            if (this.config != null) {
                return;
            }

            this.pageManager = pageManager;
            this.config = pageGroup;
            name = pageGroup.groupName;
            ComponentName = name;
            trackNavigation = pageGroup.trackNavigation;

            InitializePages();
            InitializeDialogs();

            isInitialized = pageGroup != null;
        }

        private void InitializePages() {
            pages = new List<Page>();
            foreach (var page in config.pages) {
                CreatePageInstance(page);
            }
        }

        private void InitializeDialogs() {
            dialogs = new List<Dialog>();
            foreach (var dialog in config.dialogs) {
                if (dialog != null) {
                    Dialog instance = Instantiate(dialog, transform);
                    instance.name = dialog.ComponentName;
                    instance.Initialize(pageManager);
                    instance.CloseDialog();
                    dialogs.Add(instance);
                }
            }
        }

        private void CreatePageInstance(Page page) {
            if (page != null) {
                Page instance = Instantiate(page, transform);
                instance.name = page.ComponentName;

                //instance.requestAction = pageManager.HandleNavigationRequest;

                //requestFocus = pageManager.RequestFocus;

                instance.Close(); // Initially inactive
                instance.onOpened += OnPageOpen;
                instance.onClosed += OnPageClose;

                pages.Add(instance);
                pageDictionary.Add(page.ComponentName, instance);

                instance.Initialize();
            }
        }

        private void OnPageOpen(UIComponent component) {
            var page = component as Page;
            if (activePages.Contains(page)) {
                return;
            }

            activePages.Add(page);
            ClosePagesOnSameOrHigherLayer(page);
        }

        private void OnPageClose(UIComponent component) {
            var page = component as Page;
            if (activePages.Contains(page)) {
                activePages.RemoveAt(page.layer);
            }

            ValidatePages();
        }

        private void ValidatePages() {
            if (activePages.Count == 0) {
                if (isQutting || !gameObject.scene.isLoaded) {
                    return;
                }

                if (pageManager.IsDefaultPageGroup(this) && pageManager.currentPageGroup == this) {
                    OpenPage(config.defaultPageName);
                }
            }
        }

        public Dialog GetDialog(string dialogName) {
            return dialogs.Find(d => string.Equals(d.ComponentName, dialogName, StringComparison.OrdinalIgnoreCase));
        }

        #region Open & Close

        public override bool Open(params object[] args) {
            if (TryGetOrDefaultPageName(config.defaultPageName, out var validPageName)) {
                if (base.Open(args)) {
                    return OpenPage(validPageName) != null;
                }
            }
            else {
                Debug.LogError($"No pages available to open in page '{ComponentName}'.");
            }

            return false;
        }

        public void OpenOnPage(string pageName) {
            if (!TryGetOrDefaultPageName(pageName, out var validPageName)) {
                Debug.LogError($"Page '{pageName}' not found in page '{ComponentName}'.");
                return;
            }

            OpenPage(validPageName); // Open the first available page if no default is set
        }

        public bool TryGetOrDefaultPageName(string pageName, out string validPageName) {
            if (HasPage(pageName)) {
                validPageName = pageName;
                return true;
            }

            if (HasPage(config.defaultPageName)) {
                validPageName = config.defaultPageName;
                return true;
            }

            validPageName = pages.Count > 0 ? pages[0].name : string.Empty;
            return pages.Count > 0;
        }

        public bool HasPage(string pageName) {
            return pageDictionary.ContainsKey(pageName);
        }

        public Page OpenPage(string pageName, params object[] args) {
            if (!pageDictionary.TryGetValue(pageName, out var page)) {
                Debug.LogError($"Page '{pageName}' not found in page '{page}'.");
                return null;
            }

            if (page.isVisible) {
                Debug.LogWarning($"Page '{pageName}' is already open in page '{page}'.");
                return page;
            }

            if (pageManager.focusedLayer >= page.layer) {
                return null;
            }


            if (page.Open(args)) {
                activePages.Add(page);
                onPageOpen?.Invoke();

                ClosePagesOnSameOrHigherLayer(page);
            }
            else {
                ValidatePages();
            }

            return page;
        }

        private void ClosePagesOnSameOrHigherLayer(Page page) {
            for (int i = activePages.Count - 1; i >= 0; i--) {
                Page activePage = activePages[i];
                if (activePage == page)
                    continue;

                if (activePage.layer >= page.layer) {
                    activePages.Remove(activePage);
                    activePage.Close();
                }
            }
        }

        public void ClosePage(string pageName) {
            if (!pageDictionary.TryGetValue(pageName, out var page)) {
                Debug.LogWarning($"Page not found {pageName}");
            }

            if (page.layer <= pageManager.focusedLayer) {
                Debug.LogWarning($"Lower level component is focused");
                return;
            }

            ClosePagesOnSameOrHigherLayer(page);
            page.Close(page);

            ValidatePages();
        }

        protected override void OnClose() {
            foreach (var page in pages) {
                if (page.isVisible) {
                    page.Close(); // Close all pages when the page is closed
                    onPageClose?.Invoke();
                }
            }

            activePages.Clear();
        }

        internal Page GetPage(string pageName) {
            foreach (var page in pages) {
                if (page.ComponentName == pageName) {
                    return page;
                }
            }

            return null;
        }

        public bool IsDefaultPage(Page page) {
            return page && config.defaultPageName.Equals(page.ComponentName);
        }

        internal static PageGroup CreateInstance(PageManager pageManager, PageGroupConfig config) {
            PageGroupConfig instance = Instantiate(config);
            GameObject go = new GameObject(
                instance.groupName,
                typeof(RectTransform)
            );

            var rect = pageManager.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;

            // No margins
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            PageGroup group = go.AddComponent<PageGroup>();
            group.transform.SetParent(pageManager.transform);

            group.Initialize(pageManager, instance);
            return group;
        }

        protected virtual void OnApplicationQuit() {
            isQutting = true;
        }

        #endregion
    }
}