using Dk_Utils.Editor;
using UnityEditor;
using UnityEngine.UIElements;


namespace Dk_Utils.Attributes.Editor {
    [CustomPropertyDrawer(typeof(GenericAttribute))]
    public class GenericAttributePropertyDrawer : PropertyDrawer {
        public override VisualElement CreatePropertyGUI(SerializedProperty property) {

            var genericField = new GenericField();
            genericField.BindProperty(property);

            return genericField;
        }
    }
}