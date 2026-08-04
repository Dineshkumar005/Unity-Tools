using UnityEngine;
using UnityEngine.InputSystem;

namespace Dk_Utils.Tools {
    public class MouseUtility {
        private static Camera _camera;
        private static Camera camera {
            get {
                if (_camera == null) {
                    _camera = Camera.main;
                }
                return _camera;
            }
        }


        public static Vector3 GetMouseToWorldPosition() {
            var mousePos = Mouse.current.position.ReadValue();
            var ray = camera.ScreenPointToRay(mousePos);

            if (Physics.Raycast(ray, out RaycastHit hit, 999f)) {
                Debug.DrawLine(ray.origin, hit.point, Color.aliceBlue, 3);
                return hit.point;
            }

            return Vector3.zero;
        }
    }
}
