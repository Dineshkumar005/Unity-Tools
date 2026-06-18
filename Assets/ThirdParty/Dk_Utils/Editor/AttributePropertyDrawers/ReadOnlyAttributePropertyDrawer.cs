using Dk_Utils.Attributes;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.EditorTools {

    [CustomPropertyDrawer(typeof(ReadOnlyAttribute))]
    public class ReadOnlyAttributeEditor : PropertyDrawer {

        public override VisualElement CreatePropertyGUI(SerializedProperty property) {
            var propField = new PropertyField(property);
            propField.SetEnabled(false);

            return propField;
        }
    }
}
