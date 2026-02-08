using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Game.UI.ScrollRegion;

namespace Game.UI
{
    public class ScrollRegion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler , IPointerUpHandler
    {
        public enum EScrollDirection {
            Left, Right, Up, Down
        }

        public enum ESscrollRegionType {
            Button,
            DragHover
        }

        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private EScrollDirection scrollDirection;
        [SerializeField] private ESscrollRegionType scrollRegionType;
        [Range(.1f,10f)]
        [SerializeField] private float scrollSpeed = 1f;
        [SerializeField] private Image image;

        [SerializeField] private Color normalColor;
        [SerializeField] private Color activeColor;
        [SerializeField] private Color hoverColor;

        private int multiplier = 1;

        private bool _isScrolling;
        private Coroutine coroutine;

        private bool isScrolling {
            get => _isScrolling;
            set {
                if (value) {
                    image.color = activeColor;
                }
                else {
                    image.color = normalColor;
                    if (coroutine != null) {
                        StopCoroutine(coroutine);
                    }
                }
                _isScrolling = value;
            }
        }

        private void Awake() {
            image.color = normalColor;
        }

        private void InvokeScroll(PointerEventData eventData) {
            if (!isScrolling && eventData.dragging && eventData.pointerDrag.gameObject != null) {
                coroutine = StartCoroutine(ScrollCoroutine(eventData));

                if (scrollDirection == EScrollDirection.Left || scrollDirection == EScrollDirection.Down) {
                    multiplier = -1;
                }
                else {
                    multiplier = 1;
                }

                Mask mask = GetComponent<Mask>();
                isScrolling = true;
            }
            else {
                isScrolling = false;
            }
        }

        public void OnPointerEnter(PointerEventData eventData) {
            if (scrollRegionType != ESscrollRegionType.DragHover) return;

            InvokeScroll(eventData);
        }

        public void OnPointerExit(PointerEventData eventData) {
            if (scrollRegionType != ESscrollRegionType.DragHover) return;

            isScrolling = false;
        }

        private IEnumerator ScrollCoroutine(PointerEventData eventData) {
            bool isHorizontal = scrollDirection == EScrollDirection.Left || scrollDirection == EScrollDirection.Right;
            float scrollDelta = (10 / (isHorizontal ? scrollRect.viewport.rect.width : scrollRect.viewport.rect.height)) * scrollSpeed * multiplier;
            


            while (true) {
                if (_isScrolling) {

                    if (isHorizontal) {
                        scrollRect.horizontalNormalizedPosition = Mathf.Lerp(scrollRect.horizontalNormalizedPosition, scrollRect.horizontalNormalizedPosition + scrollDelta, Time.deltaTime * 10);
                        Vector2 mousePositionDelta = new Vector2(Input.mousePositionDelta.x, Input.mousePositionDelta.y);

                        if (scrollRect.horizontalNormalizedPosition < 0 || scrollRect.horizontalNormalizedPosition > 1) {
                            scrollRect.horizontalNormalizedPosition = Mathf.Clamp(scrollRect.horizontalNormalizedPosition, 0, 1);
                            isScrolling = false;
                        }
                    }
                    else {
                        scrollRect.verticalNormalizedPosition = Mathf.Lerp(scrollRect.verticalNormalizedPosition, scrollRect.verticalNormalizedPosition + scrollDelta, Time.deltaTime * 10);
                        Vector2 mousePositionDelta = new Vector2(Input.mousePositionDelta.x, Input.mousePositionDelta.y);

                        if (scrollRect.verticalNormalizedPosition < 0 || scrollRect.verticalNormalizedPosition > 1) {
                            scrollRect.verticalNormalizedPosition = Mathf.Clamp(scrollRect.verticalNormalizedPosition, 0, 1);
                            isScrolling = false;
                        }
                    }

                    yield return null;
                }
                else {
                    yield return new WaitForSeconds(0.1f);
                }
            }
        }

        public void OnPointerDown(PointerEventData eventData) {
            if (scrollRegionType != ESscrollRegionType.Button) return;

            InvokeScroll(eventData);
        }

        public void OnPointerUp(PointerEventData eventData) {
            if (scrollRegionType != ESscrollRegionType.Button) return;

            isScrolling = false;
        }
    }
}
