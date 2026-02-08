using UnityEngine;

namespace Dk_Utils.UnityTools
{
    [System.Serializable]
    public class RangeFilter : ITriggerFilter, ITriggerFilter2D
    {
        public Vector3 offset;
        public float range;
        public bool insideRange = true;
        public bool useFlatDistance = false;
        public bool useClosestPoint = true;

        public bool IsValid(GameObject gameObject, Collider collider) {
            Vector3 colliderPosition = useClosestPoint ? collider.ClosestPoint(gameObject.transform.position + offset) : gameObject.transform.position;
            float distance = 0;

            if (useFlatDistance) {
                Vector3 position = gameObject.transform.position + offset;
                position.y = 0;
                distance = Vector3.Distance(position, colliderPosition);
            }
            else {
                distance = Vector3.Distance(gameObject.transform.position + offset, colliderPosition);
            }
            return insideRange ? distance <= range : distance > range;
        }

        public bool IsValid(GameObject gameObject, Collider2D collider) {
            Vector3 colliderPosition = useClosestPoint ? collider.ClosestPoint(gameObject.transform.position + offset) : gameObject.transform.position;
            float distance = 0;

            if (useFlatDistance) {
                Vector3 position = gameObject.transform.position + offset;
                position.y = 0;
                distance = Vector2.Distance(position, colliderPosition);
            }
            else {
                distance = Vector2.Distance(gameObject.transform.position + offset, colliderPosition);
            }
            return insideRange ? distance <= range : distance > range;
        }
    }
}