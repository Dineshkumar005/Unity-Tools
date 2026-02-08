using Dk_Utils.EditorTool;
using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.UI;

namespace Dk_Utils.UGUI
{

    public class FlexLayout : LayoutGroup
    {
        public enum GrowAxis
        {
            Horizontal,
            Vertical
        }

        public enum ChildSizeMode
        {
            Fixed,
            Flex,
        }

        public enum ConstraintMode
        {
            None,
            Auto,
            Fixed,
        }

        public enum ScaleReference
        {
            ScreenWidth,
            ScreenHeight,
        }

        public enum FlexLayoutMode
        {
            Grid,
            Compact
        }

        public FlexLayoutMode layoutMode = FlexLayoutMode.Grid;

        [SerializeField]
        private GrowAxis primaryAxis = GrowAxis.Horizontal;

        [SerializeField]
        private ConstraintMode primaryAxisConstraint = ConstraintMode.Auto;

        [ShowIf(nameof(primaryAxisConstraint), ConstraintMode.Fixed)]
        [SerializeField]
        private int primaryAxisFixedCount = 2;

        [SerializeField]
        private ConstraintMode secondaryAxisConstraint = ConstraintMode.Auto;

        [ShowIf(nameof(secondaryAxisConstraint), ConstraintMode.Fixed)]
        [SerializeField]
        private int secondaryAxisFixedCount = 2;

        [SerializeField]
        private ChildSizeMode childWidthMode = ChildSizeMode.Flex;

        [ShowIf(nameof(childWidthMode), ChildSizeMode.Fixed)]
        [SerializeField]
        private float childWidth = 5;

        [SerializeField]
        private ChildSizeMode childHeightMode = ChildSizeMode.Flex;

        [ShowIf(nameof(childHeightMode), ChildSizeMode.Fixed)]
        [SerializeField]
        private float childHeight = 5;

        [SerializeField]
        private RectOffset margin;

        [SerializeField]
        private bool usePercentageSizing = true;

        [ShowIf(nameof(usePercentageSizing))]
        [SerializeField]
        private ScaleReference scaleReference = ScaleReference.ScreenWidth;

        [SerializeField]
        private Vector2 minSize = Vector2.zero;

        private Vector2 cellSize = Vector2.zero;

        private int referenceSize => scaleReference == ScaleReference.ScreenWidth ? Screen.width : Screen.height;

        private RectOffset PaddingValue => usePercentageSizing
            ? new RectOffset(
                Mathf.CeilToInt((referenceSize / 100f) * padding.left),
                Mathf.CeilToInt((referenceSize / 100f) * padding.right),
                Mathf.CeilToInt((referenceSize / 100f) * padding.top),
                Mathf.CeilToInt((referenceSize / 100f) * padding.bottom))
            : padding;

        private Vector2 FixedChildSize => usePercentageSizing
            ? new Vector2(
                (referenceSize / 100f) * childWidth,
                (referenceSize / 100f) * childHeight)
            : new Vector2(childWidth, childHeight);

        private RectOffset MarginValue => usePercentageSizing
            ? new RectOffset(
                Mathf.CeilToInt((referenceSize / 100f) * margin.left),
                Mathf.CeilToInt((referenceSize / 100f) * margin.right),
                Mathf.CeilToInt((referenceSize / 100f) * margin.top),
                Mathf.CeilToInt((referenceSize / 100f) * margin.bottom))
            : margin;

        private Vector2 MinChildSize => usePercentageSizing
            ? new Vector2(
                (referenceSize / 100f) * minSize.x,
                (referenceSize / 100f) * minSize.y)
            : minSize;

        private int PrimaryAxisCount {
            get {
                switch (primaryAxisConstraint) {
                    case ConstraintMode.Fixed:
                        return Mathf.Max(1, primaryAxisFixedCount);
                    case ConstraintMode.None:
                        return rectChildren.Count;
                    case ConstraintMode.Auto:
                        var pad = PaddingValue;
                        var marg = MarginValue;
                        float sizeX = childWidthMode == ChildSizeMode.Fixed ? FixedChildSize.x : MinChildSize.x;
                        float sizeY = childHeightMode == ChildSizeMode.Fixed ? FixedChildSize.y : MinChildSize.y;
                        float axisLength = primaryAxis == GrowAxis.Horizontal
                            ? pad.horizontal + sizeX
                            : pad.vertical + sizeY;
                        float available = primaryAxis == GrowAxis.Horizontal
                            ? rectTransform.rect.width - marg.horizontal
                            : rectTransform.rect.height - marg.vertical;
                        return Mathf.Max(1, Mathf.FloorToInt(available / axisLength));
                    default:
                        return 1;
                }
            }
        }

        private int SecondaryAxisCount {
            get {
                if (secondaryAxisConstraint == ConstraintMode.Fixed)
                    return Mathf.Max(1, secondaryAxisFixedCount);
                return Mathf.Max(1, Mathf.CeilToInt((float)rectChildren.Count / PrimaryAxisCount));
            }
        }

        #region overrides
        public override float minWidth => GetAxisSize(isWidth: true, isMin: true);
        public override float preferredWidth => GetAxisSize(isWidth: true, isMin: false);
        public override float minHeight => GetAxisSize(isWidth: false, isMin: true);
        public override float preferredHeight => GetAxisSize(isWidth: false, isMin: false);
        public override float flexibleHeight => -1;
        #endregion

        private float GetAxisSize(bool isWidth, bool isMin) {
            var mode = isWidth ? childWidthMode : childHeightMode;
            var value = isWidth ? childWidth : childHeight;
            var axisCount = isWidth
                ? (primaryAxis == GrowAxis.Horizontal ? SecondaryAxisCount : PrimaryAxisCount)
                : (primaryAxis == GrowAxis.Horizontal ? PrimaryAxisCount : SecondaryAxisCount);
            var pad = isWidth ? PaddingValue.horizontal : PaddingValue.vertical;
            var marg = isWidth ? margin.horizontal : margin.vertical;
            if (mode == ChildSizeMode.Fixed)
                return axisCount * (value + pad) - pad + marg;
            return isWidth ? rectTransform.rect.width : rectTransform.rect.height;
        }

        protected override void Awake() {
            base.Awake();
        }

        public override void CalculateLayoutInputVertical() => UpdateLayout();
        public override void SetLayoutHorizontal() { }
        public override void SetLayoutVertical() { }

        public void UpdateLayout() {
            if (rectChildren.Count == 0) return;

            if (layoutMode == FlexLayoutMode.Grid)
                UpdateLayoutGrid();
            else if (layoutMode == FlexLayoutMode.Compact)
                UpdateLayoutCompact();
            else
                Debug.LogWarning($"FlexLayout: Unsupported layout mode {layoutMode}");
        }

        private void UpdateLayoutGrid() {
            var pad = PaddingValue;
            var marg = MarginValue;
            var fixedSize = FixedChildSize;
            var minSize = MinChildSize;

            int primaryCount = PrimaryAxisCount;
            int secondaryCount = SecondaryAxisCount;

            float totalWidth, totalHeight;
            if (primaryAxis == GrowAxis.Horizontal) {
                totalWidth = Math.Max(0, rectTransform.rect.width - marg.horizontal - (primaryCount) * pad.horizontal);
                totalHeight = Math.Max(0, rectTransform.rect.height - marg.vertical - (secondaryCount) * pad.vertical);
            }
            else {
                totalWidth = Math.Max(0, rectTransform.rect.width - marg.horizontal - (secondaryCount) * pad.horizontal);
                totalHeight = Math.Max(0, rectTransform.rect.height - marg.vertical - (primaryCount) * pad.vertical);
            }

            cellSize.x = totalWidth / (primaryAxis == GrowAxis.Horizontal ? primaryCount : secondaryCount);
            cellSize.y = totalHeight / (primaryAxis == GrowAxis.Horizontal ? secondaryCount : primaryCount);

            Vector2 elementSize = new Vector2(
                childWidthMode == ChildSizeMode.Fixed ? fixedSize.x : Mathf.Max(minSize.x, cellSize.x),
                childHeightMode == ChildSizeMode.Fixed ? fixedSize.y : Mathf.Max(minSize.y, cellSize.y)
            );

            // Ensure cell size is at least as large as the element size
            cellSize.x = Mathf.Max(elementSize.x, cellSize.x);
            cellSize.y = Mathf.Max(elementSize.y, cellSize.y);

            float alignX = 0f, alignY = 0f;
            switch (childAlignment) {
                case TextAnchor.UpperLeft: alignX = 0f; alignY = 1f; break;
                case TextAnchor.UpperCenter: alignX = 0.5f; alignY = 1f; break;
                case TextAnchor.UpperRight: alignX = 1f; alignY = 1f; break;
                case TextAnchor.MiddleLeft: alignX = 0f; alignY = 0.5f; break;
                case TextAnchor.MiddleCenter: alignX = 0.5f; alignY = 0.5f; break;
                case TextAnchor.MiddleRight: alignX = 1f; alignY = 0.5f; break;
                case TextAnchor.LowerLeft: alignX = 0f; alignY = 0f; break;
                case TextAnchor.LowerCenter: alignX = 0.5f; alignY = 0f; break;
                case TextAnchor.LowerRight: alignX = 1f; alignY = 0f; break;
            }
            Vector2 childAlignOffset = new Vector2(
                (cellSize.x + pad.horizontal - elementSize.x) * alignX,
                (cellSize.y + pad.vertical - elementSize.y) * (1f - alignY)
            );

            SetChildren(primaryCount, secondaryCount, elementSize, pad, marg, childAlignOffset);
        }

        private void UpdateLayoutCompact() {
            var pad = PaddingValue;
            var marg = MarginValue;
            var fixedSize = FixedChildSize;

            int primaryCount = PrimaryAxisCount;
            int secondaryCount = SecondaryAxisCount;

            Vector2 elementSize = new Vector2(
                childWidthMode == ChildSizeMode.Fixed ? fixedSize.x : 0f,
                childHeightMode == ChildSizeMode.Fixed ? fixedSize.y : 0f
            );

            cellSize.x = elementSize.x;
            cellSize.y = elementSize.y;

            SetChildren(primaryCount, secondaryCount, elementSize, pad, marg, Vector2.zero);
        }

        private void SetChildren(int primaryCount, int secondaryCount, Vector2 elementSize, RectOffset pad, RectOffset marg, Vector2 childAlignOffset) {
            for (int i = 0; i < secondaryCount; i++) {
                for (int j = 0; j < primaryCount; j++) {
                    int index = i * primaryCount + j;
                    if (index >= rectChildren.Count)
                        continue;
                    var child = rectChildren[index];
                    float xPos, yPos;
                    if (primaryAxis == GrowAxis.Horizontal) {
                        xPos = marg.left + pad.left + childAlignOffset.x + j * (cellSize.x + pad.horizontal);
                        yPos = marg.top + pad.top + childAlignOffset.y + i * (cellSize.y + pad.vertical);
                    }
                    else {
                        xPos = marg.left + pad.left + childAlignOffset.x + i * (cellSize.x + pad.horizontal);
                        yPos = marg.top + pad.top + childAlignOffset.y + j * (cellSize.y + pad.vertical);
                    }
                    SetChildAlongAxis(child, 0, xPos, elementSize.x);
                    SetChildAlongAxis(child, 1, yPos, elementSize.y);
                }
            }
        }

        public void SetElementRect(Rect rect) {
            childWidth = rect.width;
            childHeight = rect.height;
            usePercentageSizing = false;
            childWidthMode = ChildSizeMode.Fixed;
            childHeightMode = ChildSizeMode.Fixed;
        }
    }
}