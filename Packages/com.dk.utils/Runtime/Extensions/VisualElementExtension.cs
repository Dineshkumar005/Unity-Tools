using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.Extensions {
    public static class VisualElementExtension {
        public static void SetPadding(this IStyle style, StyleLength top, StyleLength right, StyleLength bottom, StyleLength left)
        {
            if (style == null)
            {
                return;
            }
            style.paddingTop = top;
            style.paddingRight = right;
            style.paddingBottom = bottom;
            style.paddingLeft = left;
        }

        public static void SetMargin(this IStyle style, StyleLength top, StyleLength right, StyleLength bottom, StyleLength left)
        {
            if (style == null)
            {
                return;
            }

            style.marginTop = top;
            style.marginRight = right;
            style.marginLeft = left;
            style.marginBottom = bottom;
        }

        public static void SetBorder(this IStyle style, StyleFloat top, StyleFloat right, StyleFloat bottom, StyleFloat left)
        {
            if (style == null)
            {
                return;
            }
            style.borderTopWidth = top;
            style.borderRightWidth = right;
            style.borderBottomWidth = bottom;
            style.borderLeftWidth = left;
        }
        public static void SetBorderRadius(this IStyle style, StyleLength topRight, StyleLength bottomRight, StyleLength bottomLeft, StyleLength topLeft)
        {
            if (style == null)
            {
                return;
            }

            style.borderTopRightRadius = topRight;
            style.borderBottomRightRadius = bottomRight;
            style.borderBottomLeftRadius = bottomLeft;
            style.borderTopLeftRadius = topLeft;
        }

        public static void SetBorderColor(this IStyle style, StyleColor top, StyleColor right, StyleColor bottom, StyleColor left)
        {
            if (style == null)
            {
                return;
            }
            style.borderTopColor = top;
            style.borderRightColor = right;
            style.borderBottomColor = bottom;
            style.borderLeftColor = left;
        }

        public static void SetEditorIconBG(this VisualElement element, string iconName)
        {
            element.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent(iconName).image as Texture2D);
        }

        public static void SetCustomButtonBG(this Button button, string iconName)
        {
            SetEditorIconBG(button.Q<VisualElement>("BG"), iconName);
        }
    }
}