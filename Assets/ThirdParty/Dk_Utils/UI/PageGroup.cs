using UnityEngine;
using System.Collections.Generic;
using System;
//using System.Linq;

namespace Dk_Utils.UGUI
{
    [CreateAssetMenu(fileName = "New Page Group", menuName = "UGUI/Page Group", order = 1)]
    public class PageGroup : ScriptableObject
    {
        public string groupName = "page";
        [SerializeField] protected List<Page> pages = new List<Page>();
        public string defaultPageName = "DefaultPage"; // Name of the default page to open when the page is opened
        protected List<Page> pageInstances = new List<Page>();

        public SortedList<int, Page> activePages = new SortedList<int, Page>();

        public bool isModal = false; // If true, this page will block interaction with other pages/pages
        
        public bool isInitialized = false;
        public bool isVisible = false;

        public Action OnPageOpen;
        public Action OnPageClose;

        protected PageManager pageManager; // Reference to the pageViewController that manages this page

        public void Initialize(PageManager pageManager) {
            this.pageManager = pageManager;

            pageInstances = new List<Page>();
            foreach (var page in pages) {
                if (page != null) {
                    Page instance = Instantiate(page, this.pageManager.transform);
                    instance.name = page.pageName;
                    
                    instance.requestDialog += pageManager.RequestDialog;
                    instance.requestAction = HandlePageRequest;


                    foreach(var component in instance.GetComponentsInChildren<UIComponent>()) {
                        component.requestFocus = this.pageManager.RequestFocus; // last return is used
                    }
                    
                    instance.ClosePage(); // Initially inactive
                    pageInstances.Add(instance);

                    instance.Initialize();
                }
            }

            isInitialized = true;
        }

        public void Open(params object[] args) {
            isVisible = true;

            if (!string.IsNullOrEmpty(defaultPageName)) {
                OpenPage(defaultPageName); // Open the default page if specified
            }
            else if (pageInstances.Count > 0) {
                OpenPage(pageInstances[0].pageName); // Open the first available page if no default is set
            }
            else {
                Debug.LogError($"No pages available to open in page '{groupName}'.");
            }

            OnPageOpen?.Invoke();
        }

        public void OpenOnPage(string pageName) {
            isVisible = true;

            if (string.IsNullOrEmpty(pageName) || !HasPage(pageName)) {
                Debug.LogError($"Page '{pageName}' not found in page '{groupName}'.");
                return;
            }

            OpenPage(pageInstances[0].pageName); // Open the first available page if no default is set
            OnPageOpen?.Invoke();
        }

        public void HandlePageRequest(Page page, string action) {
            string[] parts = action.Split(':');

            switch (parts[0]) {
                case "Open": {
                        switch (parts[1]) {
                            case "Page":
                                if (parts.Length > 2) {
                                    OpenPage(parts[2]);
                                }
                                else {
                                    Debug.LogError($"Invalid open request: {action} in page '{groupName}'.");
                                }
                                break;
                            case "Group":
                                if (parts.Length > 2) {
                                    if(parts.Length > 3) {
                                        pageManager.OpenPageGroupOnPage(parts[2], parts[3]);
                                    }
                                    else {
                                        pageManager.OpenPageGroup(parts[2]);
                                    }
                                }
                                else {
                                    Debug.LogError($"Invalid open request: {action} in page '{groupName}'.");
                                }
                                break;
                            case "Dialog":
                                if (parts.Length > 2) {
                                    Dialog dialog = pageManager.RequestDialog(parts[2]);
                                    if (dialog != null) {
                                        dialog.OpenDialog(page);
                                    }
                                    else {
                                        Debug.LogError($"Dialog '{parts[2]}' not found in page '{groupName}'.");
                                    }
                                }
                                else {
                                    Debug.LogError($"Invalid open request: {action} in page '{groupName}'.");
                                }
                                break;
                            default:
                                Debug.LogError($"Unknown open target: {action} in page '{groupName}'.");
                                break;
                        }
                        break;
                    }
                case "Close": {
                        switch (parts[1]) {
                            case "Page":
                                if (parts.Length > 2) {
                                    ClosePage(parts[2]);
                                }
                                else {
                                    Debug.LogError($"Invalid close request: {action} in page '{groupName}'.");
                                }
                                break;
                            case "Group":
                                // Handle group close request if needed
                                Debug.LogWarning($"Group close request '{action}' not implemented in page '{groupName}'.");
                                break;
                            case "Dialog":
                                if (parts.Length > 2) {
                                    Dialog dialog = pageManager.RequestDialog(parts[2]);
                                    if (dialog != null) {
                                        dialog.CloseDialog();
                                    }
                                    else {
                                        Debug.LogError($"Dialog '{parts[2]}' not found in page '{groupName}'.");
                                    }
                                }
                                else {
                                    Debug.LogError($"Invalid close request: {action} in page '{groupName}'.");
                                }
                                break;
                            default:
                                Debug.LogError($"Unknown action '{parts[1]}' in close request: {action} in page '{groupName}'.");
                                break;
                        }
                        break;
                    }
                default:
                    Debug.LogError($"Unknown request type: {action} in page '{groupName}'.");
                    break;
            }
        }

        public void OpenPage(string pageName) {
            Page page = null;
            foreach (var pageInstance in pageInstances) {
                if (pageInstance.pageName == pageName) {
                    page = pageInstance;
                }
            }

            if (page != null) {
                if (page.isVisible) {
                    Debug.LogWarning($"Page '{pageName}' is already open in page '{groupName}'.");
                    return;
                }

                if (pageManager.focusedLayer >= page.layer) {
                    return;
                }

                for (int i = activePages.Count - 1; i >= 0; i--) {
                    if (activePages[i].layer >= page.layer) {
                        activePages[i].ClosePage(); // Close all pages with the same or higher layer
                        activePages.RemoveAt(i); // Remove them from the active pages list
                    }
                }

                activePages.Add(page.layer, page); // Add the new page to the active pages list
                page.OpenPage();

            }
            else {
                Debug.LogError($"Page '{pageName}' not found in page '{groupName}'.");
            }
        }

        public bool HasPage(string pageName) {
            foreach(var page in pageInstances) {
                if(page.pageName == pageName) {
                    return true;
                }
            }

            return false;
        }

        public void ClosePage(string pageName) {
            if (activePages.Count == 0) {
                Debug.LogWarning($"No pages to close in page '{groupName}'.");
                return;
            }

            Page page = null;
            foreach (var pageInstance in pageInstances) {
                if (pageInstance.pageName == pageName) {
                    page = pageInstance;
                }
            }

            if (page == null) {
                Debug.LogWarning($"Page not found {pageName}");
            }

            if(page.layer <= pageManager.focusedLayer) {
                Debug.LogWarning($"Lower level component is focused");
                return;
            }

            for (int i = activePages.Count - 1; i >= 0; i--) {
                if (activePages[i].layer >= page.layer) {
                    activePages[i].ClosePage(); // Close all pages with the same or higher layer
                    activePages.RemoveAt(i); // Remove them from the active pages list
                }
            }


            if (activePages.Count == 0) {
                pageManager.ClosePageGroup();
            }
        }

        public void Close() {
            isVisible = false;

            foreach (var page in pageInstances) {
                if (page.isVisible) {
                    page.ClosePage(); // Close all pages when the page is closed
                }
            }
            activePages.Clear(); // Clear the active pages list
            isInitialized = false;

            OnPageClose?.Invoke();
        }
    }
}