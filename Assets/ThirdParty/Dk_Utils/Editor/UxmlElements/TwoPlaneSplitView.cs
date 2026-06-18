using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.UIElements;

namespace Dk_Utils.EditorTools {

    [MovedFrom("Dk_Utils")]
    [System.Serializable, UxmlElement]
    public partial class TwoPlaneSplitView : VisualElement {

        public VisualTreeAsset visualTreeAsset;

        public enum Orientation {
            Horizontal,
            Vertical,
        }

        [UxmlAttribute("Orientation")]
        public Orientation orientation {
            get => style.flexDirection == FlexDirection.Row ? Orientation.Horizontal : Orientation.Vertical;
            set => UpdateOrientation(value);
        }

        [SerializeField]
        private Length length = new Length(50, LengthUnit.Percent);

        [UxmlAttribute("Length")]
        public Length Length {
            get => length;
            set {
                // Check equality to prevent redundant layout passes
                if (length.value == value.value && length.unit == value.unit)
                    return;

                length = value;
                ApplyStyle();
            }
        }

        [SerializeField]
        private bool reverse;

        [UxmlAttribute("reverse")]
        public bool Reverse {
            get => reverse;
            set {
                reverse = value;
                ApplyStyle();
            }
        }

        [SerializeField]
        public int dividerWidth = 5;

        [UxmlAttribute]
        public int DividerWidth {
            get => dividerWidth;
            set {
                dividerWidth = value;
                UpdateDivider();
            }
        }

        private Color dividerColor = new Color(0.35f, 0.35f, 0.35f);

        [UxmlAttribute]
        public Color DividerColor {
            get => dividerColor;
            set {
                dividerColor = value;
                divider.style.backgroundColor = new StyleColor(dividerColor);
            }
        }

        public override VisualElement contentContainer => reverse ? primary : secondary;

        public VisualElement primary => this.Q<VisualElement>("PrimaryPlane");
        public VisualElement secondary => this.Q<VisualElement>("SecondaryPlane");
        public VisualElement divider => this.Q<VisualElement>("Divider");

        private float startMousePos;
        private Length startLength;
        private float cachedTotalSize; // To avoid calling resolvedStyle in loops

        public TwoPlaneSplitView() {
            AddElements();
            RegisterCallback<AttachToPanelEvent>(e => Initialize());
        }

        private void AddElements() {
            hierarchy.Add(new VisualElement() { name = "PrimaryPlane" });
            hierarchy.Add(new VisualElement() { name = "Divider" });
            hierarchy.Add(new VisualElement() { name = "SecondaryPlane" });
        }

        private void Initialize() {
            SetupPlane(primary);
            SetupPlane(secondary);

            SetupDivider();
            ApplyStyle();
        }

        private void SetupPlane(VisualElement plane) {
            plane.style.flexGrow = 1;
            plane.style.flexShrink = 1;
            plane.style.width = Length.Percent(100);
            plane.style.height = Length.Percent(100);
            plane.pickingMode = PickingMode.Position;
        }

        private void SetupDivider() {
            divider.style.flexGrow = 0;
            divider.style.flexShrink = 0;

            DividerColor = dividerColor;

            divider.RegisterCallback<PointerDownEvent>(OnPointerDown);
            divider.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            divider.RegisterCallback<PointerUpEvent>(OnPointerUp);

            UpdateDivider();
        }

        private void UpdateOrientation(Orientation value) {
            style.flexDirection = value == Orientation.Horizontal ? FlexDirection.Row : FlexDirection.Column;
            UpdateDivider();
            ApplyStyle(); // Ensure style updates when orientation flips
        }

        private void UpdateDivider() {
            if (orientation == Orientation.Horizontal) {
                divider.style.width = Length.Pixels(dividerWidth);
                divider.style.height = Length.Percent(100);
            }
            else {
                divider.style.width = Length.Percent(100);
                divider.style.height = Length.Pixels(dividerWidth);
            }
        }

        private void ApplyStyle() {
            var (targetPlane, otherPlane) = reverse ? (secondary, primary) : (primary, secondary);

            // Set fixed sizing for target
            targetPlane.style.flexShrink = 0;
            targetPlane.style.flexGrow = 0;

            // Set flexible sizing for other
            otherPlane.style.flexShrink = 1;
            otherPlane.style.flexGrow = 1;

            if (orientation == Orientation.Horizontal) {
                targetPlane.style.width = length;
                targetPlane.style.height = Length.Percent(100);
            }
            else {
                targetPlane.style.width = Length.Percent(100);
                targetPlane.style.height = length;
            }
        }

        // Drag logic

        private void OnPointerDown(PointerDownEvent evt) {
            divider.CapturePointer(evt.pointerId);
            startMousePos = orientation == Orientation.Horizontal ? evt.position.x : evt.position.y;
            startLength = length;

            // Cache current dimensions once to avoid recursion in PointerMove
            cachedTotalSize = orientation == Orientation.Horizontal ? resolvedStyle.width : resolvedStyle.height;

            evt.StopPropagation();
        }

        private void OnPointerMove(PointerMoveEvent evt) {
            if (!divider.HasPointerCapture(evt.pointerId))
                return;

            float currentPos = orientation == Orientation.Horizontal ? evt.position.x : evt.position.y;
            float delta = currentPos - startMousePos;
            float maxLength = cachedTotalSize - dividerWidth;

            if (reverse) delta = -delta;

            if (startLength.unit == LengthUnit.Percent) {
                // Convert start percent to pixels, add delta, then back to percent
                float startPixels = (startLength.value / 100f) * cachedTotalSize;
                float newPixels = Mathf.Clamp(startPixels + delta, 0, maxLength);
                Length = Length.Percent((newPixels / cachedTotalSize) * 100f);
            }
            else {
                float newPixels = Mathf.Clamp(startLength.value + delta, 0, maxLength);
                Length = Length.Pixels(newPixels);
            }

            evt.StopPropagation();
        }

        private void OnPointerUp(PointerUpEvent evt) {
            if (divider.HasPointerCapture(evt.pointerId))
                divider.ReleasePointer(evt.pointerId);

            evt.StopPropagation();
        }
    }
}