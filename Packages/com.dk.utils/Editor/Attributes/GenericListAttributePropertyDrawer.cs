using Dk_Utils.Editor;
using UnityEditor;
using UnityEngine.UIElements;


namespace Dk_Utils.Attributes.Editor {
    [CustomPropertyDrawer(typeof(GenericListAttribute))]
    public class GenericListAttributePropertyDrawer : PropertyDrawer {
        public override VisualElement CreatePropertyGUI(SerializedProperty property) {
            var attr = attribute as GenericListAttribute;
            var list = new GenericListField();
            list.allowAddOrRemove = attr.allowAddOrRemove;
            list.BindProperty(property, attr.baseType);
            return list;
        }
    }
}