using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Dk_Utils.UGUI
{
    public class UIListElement : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
    {
        public enum DragOptions
        {
            Disabled,
            Isolated,
            Preserved,
            Remove
        }

        public enum DropOptions
        {
            Disabled,
            Isolated,
        }

        public int index;
        public object data;
        public bool isSelected = false;
        public bool dragAndDropEnabled = true;
        public UIListView listView;

        public DragOptions dragOption = DragOptions.Isolated; // Options for how dragging behaves
        public DropOptions dropOption = DropOptions.Isolated; // Options for how dropping behaves

        public PointerEventData eventData;

        public Action<UIListElement> clicked;
        public Action<UIListElement> dropped;
        public Action<UIListElement> pointerEnter;
        public Action<UIListElement> pointerExit;
        public Action<UIListElement> pointerDown;
        public Action<UIListElement> pointerUp;

        public Action<UIListElement> beginDrag;
        public Action<UIListElement> drag;
        public Action<UIListElement> endDrag;


        private Transform dragInstance;

        public void OnPointerClick(PointerEventData eventData) {
            this.eventData = eventData;
            clicked?.Invoke(this);
        }

        public void OnPointerEnter(PointerEventData eventData) {
            this.eventData = eventData;
            pointerEnter?.Invoke(this);
        }

        public void OnPointerExit(PointerEventData eventData) {
            this.eventData = eventData;
            pointerExit?.Invoke(this);
        }

        public void OnPointerDown(PointerEventData eventData) {
            this.eventData = eventData;
            pointerDown?.Invoke(this);
        }

        public void OnPointerUp(PointerEventData eventData) {
            this.eventData = eventData;
            pointerUp?.Invoke(this);
        }

        public void OnBeginDrag(PointerEventData eventData) {
            if (dragAndDropEnabled) {
                if (data == null) {
                    eventData.dragging = false;
                }

                this.eventData = eventData;

                dragInstance = listView.GetDragElement(this).transform;
            }
        }

        public void OnDrag(PointerEventData eventData) {
            if (dragAndDropEnabled) {
                this.eventData = eventData;
                dragInstance.position = eventData.position; // Update the position of the element to follow the drag
            }
        }

        public void OnEndDrag(PointerEventData eventData) {
            if (dragAndDropEnabled) {
                this.eventData = eventData;
                dragInstance.gameObject.SetActive(false);
            }
        }

        public void OnDrop(PointerEventData eventData) {
            if (dragAndDropEnabled) {
                if (eventData.pointerDrag == gameObject) {
                    return;
                }

                this.eventData = eventData;
                dropped?.Invoke(this);

                var newElement = eventData.pointerDrag?.GetComponent<UIListElement>();
                if (newElement != null) {
                    listView?.Swap(this, newElement);
                }
            }
        }
    }
}