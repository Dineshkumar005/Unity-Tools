using UnityEngine;

namespace Dk_Utils.Tools.GameObjectQueries {

    public class RangeFilter : GameObjectFilter {

        [System.Serializable]
        public class Axis {
            public bool x = true;
            public bool y = true;
            public bool z = true;

            public float GetSquaredDistance(Vector3 from, Vector3 to) {

                float dx = x ? (from.x - to.x) : 0f;
                float dy = y ? (from.y - to.y) : 0f;
                float dz = z ? (from.z - to.z) : 0f;

                return dx * dx + dy * dy + dz * dz;
            }
        }


        public Vector3 offset;
        public float range;
        public bool insideRange = true;
        public bool is2D = false;
        public bool useColliderClosestPoint = true;



        [Header("Advanced")]
        public Axis allowedAxis = new();

        public override bool IsValid(params GameObject[] gameObjects) {
            if(gameObjects.Length < 2 || !gameObjects[0] || !gameObjects[1]) return false;

            var target = gameObjects[0];
            var source = gameObjects[1];

            var distanceSqr = GetSquaredDistance(source, target);
            var rangeSqr = range * range;

            return insideRange ? 
                distanceSqr <= rangeSqr : 
                distanceSqr >= rangeSqr;
        }

        protected Vector3 GetOrigin(GameObject source) {
            if (!source) {
                return Vector3.zero;
            }

            return source.transform.position +
                source.transform.right * offset.x +
                source.transform.up * offset.y +
                source.transform.forward * offset.z;
        }

        protected float GetSquaredDistance(GameObject from, GameObject to) {
            var origin = GetOrigin(from);

            if (useColliderClosestPoint) {
                if (is2D) {
                    if (to.TryGetComponent(out Collider2D collider2D)) {
                        allowedAxis.z = false;
                        return allowedAxis.GetSquaredDistance(origin, collider2D.ClosestPoint(origin));
                    }
                }
                else if (to.TryGetComponent(out Collider collider)) {
                    return allowedAxis.GetSquaredDistance(origin, collider.ClosestPoint(origin));
                }
            }

            return allowedAxis.GetSquaredDistance(origin, to.transform.position);
        }
    }
}
