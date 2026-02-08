using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;

namespace Dk_Utils.UGUI
{
    public class UIListView : MonoBehaviour
    {
        public GameObject elementTemplate;
        public GameObject emptyListTemplate;
        public Transform parent;
        public GameObject dragElementTemplate = null;

        public Action<UIListElement, int> bindElement;
        public Action<UIListElement> resetElement;
        public Action<GameObject, int> bindDragElement;

        public bool dragAndDropEnabled = true;

        public IList source;
        public bool isFixed;
        public int fixedCount = 0;

        [HideInInspector] private List<UIListElement> uiListElementInstances = new List<UIListElement>();
        [HideInInspector] private GameObject emptyListInstance;
        [HideInInspector] private GameObject dragElementInstance;

        [HideInInspector] public CanvasGroup dragParent;


        [SerializeField] private int currentPage = 1;
        public int CurrentPage {
            get => isFixed ? currentPage : 1;
            set {
                currentPage = Mathf.Clamp(value, 1, MaxPage);
            }
        }

        public int MaxPage {
            get {
                if (!isFixed) {
                    return 1;
                }
                return source == null || fixedCount <= 0 ? 1 : (source.Count / fixedCount);
            }
        }

        private void Awake() {
            if (emptyListTemplate != null) {
                emptyListInstance = Instantiate(emptyListTemplate);
                emptyListInstance.transform.SetParent(parent, false);
                emptyListInstance.SetActive(false);
            }

            if (parent == null) {
                parent = transform;
            }

            SetUpDragging();

            if (isFixed) {
                CreateElements(fixedCount);

            }
        }

        public void SetUpDragging() {
            Canvas canvas = new GameObject("_dragElementParent").AddComponent<Canvas>();

            RectTransform rectTransform = canvas.GetComponent<RectTransform>();
            rectTransform.SetParent(transform);
            // Set width and height to zero for the drag parent RectTransform
            rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 0f);
            rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 0f);

            dragParent = canvas.gameObject.AddComponent<CanvasGroup>();
            dragParent.blocksRaycasts = false;
            dragParent.interactable = false;

            canvas.overrideSorting = true;
            canvas.sortingOrder = 100;

            if (dragElementTemplate != null) {
                dragElementInstance = Instantiate(dragElementTemplate);
            }
            else {
                var item = Instantiate(elementTemplate).GetComponent<UIListElement>();
                item.enabled = false;
                dragElementInstance = item.gameObject;
            }
            dragElementInstance.transform.SetParent(canvas.transform, false);
            dragElementInstance.gameObject.SetActive(false);
            canvas.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        }

        public bool MoveToNextPage() {
            if (currentPage + 1 >= MaxPage) {
                return false;
            }
            currentPage++;
            Rebuild();
            return true;
        }

        public bool MoveToPreviousPage() {
            if (currentPage - 1 < 0) {
                return false;
            }
            currentPage--;
            Rebuild();
            return true;
        }

        public bool MoveToPage(int pageNo) {
            if (pageNo < 0 || pageNo >= MaxPage) {
                return false;
            }
            currentPage = pageNo;
            Rebuild();
            return true;
        }

        public void Rebuild() {
            if (source == null || source.Count <= 0) {
                if (emptyListInstance != null) {
                    emptyListInstance.SetActive(true);
                }

                for (int i = 0; i < uiListElementInstances.Count; i++) {
                    var element = uiListElementInstances[i];
                    element.data = null;
                    resetElement?.Invoke(element);
                    element.gameObject.SetActive(false);
                }

                Debug.LogWarning("Source is null or empty. Cannot rebuild the list view.");
                return;
            }

            if (isFixed && fixedCount <= 0) {
                Debug.LogWarning("Fixed count is set to zero or less. Cannot rebuild the list view.");
                return;
            }

            if (currentPage <= 0 || currentPage > MaxPage) {
                Debug.LogWarning($"Current page {currentPage} is out of bounds.");
                return;
            }

            if (emptyListInstance != null)
                emptyListInstance.SetActive(false);

            int requiredElements = isFixed ? fixedCount : source.Count;
            int elementCount = uiListElementInstances.Count;
            if (elementCount < requiredElements) {
                CreateElements(requiredElements - elementCount);
                elementCount = uiListElementInstances.Count;
            }

            int activeElementCount = isFixed ? Mathf.Min(fixedCount, source.Count) : source.Count;
            int startIdx = isFixed ? (CurrentPage - 1) * fixedCount : 0;

            for (int j = 0, i = startIdx; j < elementCount; i++, j++) {
                var element = uiListElementInstances[j];
                element.data = null;
                resetElement?.Invoke(element);

                if (!isFixed || j < activeElementCount) {
                    element.gameObject.SetActive(true);
                    bindElement?.Invoke(element, i);
                }
                else {
                    element.gameObject.SetActive(false);
                }
            }
        }

        protected void CreateElements(int count) {
            Transform parentTransform = parent == null ? transform : parent;
            for (int i = 0; i < count; i++) {
                var item = Instantiate(elementTemplate).GetComponent<UIListElement>();
                item.transform.SetParent(parentTransform, false);
                item.gameObject.SetActive(false);
                item.dragAndDropEnabled = dragAndDropEnabled;
                item.listView = this;
                uiListElementInstances.Add(item);
            }
        }

        public void Swap(UIListElement elementX, UIListElement elementY) {
            if (elementX == null || elementY == null || elementX == elementY) return;
            int idxX = elementX.index;
            int idxY = elementY.index;
            if (idxX < 0 || idxY < 0 || idxX >= source.Count || idxY >= source.Count) return;

            object temp = source[idxX];
            source[idxX] = source[idxY];
            source[idxY] = temp;

            RefreshElement(idxX);
            RefreshElement(idxY);
        }

        public void RefreshElement(int index) {
            var element = uiListElementInstances[index];
            resetElement?.Invoke(element);
            bindElement?.Invoke(element, index);
        }

        public GameObject GetDragElement(UIListElement element) {
            dragElementInstance.SetActive(true);
            if (dragElementTemplate != null) {
                bindDragElement?.Invoke(dragElementInstance, element.index);
            }
            else {
                var dragElement = dragElementInstance.GetComponent<UIListElement>();
                resetElement?.Invoke(dragElement);
                bindElement?.Invoke(dragElement, element.index);
            }
            return dragElementInstance;
        }
    }
}