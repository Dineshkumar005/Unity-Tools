using UnityEngine;

namespace Dk_Utils.Extensions {
    public static class ColorExtensions {
        public static Color Hex(string hex) {
            ColorUtility.TryParseHtmlString(hex, out var color);
            return color;
        }
    }
}
