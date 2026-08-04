using UnityEngine;

namespace Dk_Utils.Extensions {
    public static class Vector3Extensions {
        public static float FlatDistanceSquared(this Vector3 from, Vector3 to) {
            from.y = 0;
            to.y = 0;
            return (from - to).sqrMagnitude;
        }

        public static float FlatDistance(this Vector3 from, Vector3 to) {
            from.y = 0;
            to.y = 0;
            return Vector3.Distance(from, to);
        }

        public static Vector2 FlatXZ(this Vector3 vector3) {
            return new Vector2(vector3.x, vector3.z);
        }

        public static float FlatMagnitude(this Vector3 vector3) {
            vector3.y = 0;
            return vector3.magnitude;
        }

        public static float FlatSqrMagnitude(this Vector3 vector3) {
            vector3.y = 0;
            return vector3.sqrMagnitude;
        }

        public static Vector3 DirectionNormalizedTo(this Vector3 vector3, Vector3 to) {
            return (to - vector3).normalized;
        }
    }
}