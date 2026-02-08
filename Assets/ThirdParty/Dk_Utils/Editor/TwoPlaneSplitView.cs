using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.Editor {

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
                if(length.value == value.value) {
                    if(length.unit == value.unit) {
                        return;
                    }

                    length = value.unit == LengthUnit.Pixel ? GetLengthInPixels(value.value) : GetLengthInPercent(value.value);
                }
                else {
                    length = value;
                }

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
        }

        private void UpdateDivider() {
            // Update divider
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

            style.alignItems = Align.Stretch;

            targetPlane.style.flexShrink = 0;
            targetPlane.style.flexGrow = 0;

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

            otherPlane.style.width = Length.Percent(100);
            otherPlane.style.height = Length.Percent(100);
        }

        private Length GetLengthInPixels(float percent) {
            var currentLength = orientation == Orientation.Horizontal ? resolvedStyle.width : resolvedStyle.height;
            return Length.Pixels(percent * currentLength / 100);
        }

        private Length GetLengthInPercent(float pixels) {
            var currentLength = orientation == Orientation.Horizontal ? resolvedStyle.width : resolvedStyle.height;
            return Length.Percent(pixels * 100 / currentLength);
        }

        // drag

        private void OnPointerDown(PointerDownEvent evt) {
            divider.CapturePointer(evt.pointerId);
            startMousePos = orientation == Orientation.Horizontal ? evt.position.x : evt.position.y;

            startLength = length;
            evt.StopPropagation();
        }

        private void OnPointerMove(PointerMoveEvent evt) {
            if (!divider.HasPointerCapture(evt.pointerId))
                return;

            float delta = (orientation == Orientation.Horizontal ? evt.position.x : evt.position.y) - startMousePos;
            float maxLength = (orientation == Orientation.Horizontal ? resolvedStyle.width : resolvedStyle.height) - dividerWidth;

            if (reverse) {
                delta = -delta;
            }

            if(startLength.unit == LengthUnit.Percent) {
                var newLength = Mathf.Min(GetLengthInPixels(startLength.value).value + delta, maxLength);
                Length = GetLengthInPercent(newLength);
            }
            else {
                var newLength = Mathf.Min(startLength.value + delta, maxLength);
                Length = newLength;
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