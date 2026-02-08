using UnityEngine;

namespace Dk_Utils.Extensions {
    public static class RandomExtensions {
        public static bool Bool(float probability = 0.5f) {
            return Random.value < Mathf.Clamp01(probability);
        }
    }
}