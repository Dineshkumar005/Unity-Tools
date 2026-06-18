using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.EditorTools {

    public static class ScriptableObjectNameBinding {
        public static void BindName(TextField field, ScriptableObject so) {
            // Clean previous binding (VERY IMPORTANT)
            UnbindName(field);

            field.isDelayed = true;
            field.SetValueWithoutNotify(so.name);

            // Store callback so we can remove it later
            EventCallback<ChangeEvent<string>> callback = evt => {
                if (so == null)
                    return;

                if (evt.newValue == so.name)
                    return;

                Undo.RecordObject(so, "Rename ScriptableObject");

                so.name = evt.newValue;

                EditorUtility.SetDirty(so);
            };

            // Attach callback
            field.RegisterValueChangedCallback(callback);

            // Store callback reference on the element
            field.userData = callback;
        }

        public static void UnbindName(TextField field) {
            if (field.userData is EventCallback<ChangeEvent<string>> callback) {
                field.UnregisterValueChangedCallback(callback);
                field.userData = null;
            }
        }
    }
}