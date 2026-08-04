using Dk_Utils.Attributes;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Dk_Utils.Attributes.Editor {

    [CustomPropertyDrawer(typeof(ReadOnlyAttribute))]
    public class ReadOnlyAttributeEditor : PropertyDrawer {

        public override VisualElement CreatePropertyGUI(SerializedProperty property) {
            var readOnlyAttribute = attribute as ReadOnlyAttribute;

            if (!readOnlyAttribute.nested) {
                using (new EditorGUI.DisabledScope()) {
                    var propField = new PropertyField(property);
                    propField.SetEnabled(false);

                    return propField;
                }
            }
            else {
                var propField = new PropertyField(property);
                propField.SetEnabled(false);

                return propField;
            }
        }
    }
}
