using Dk_Utils.Editor;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Dk_Utils.Attributes.Editor {

    [CustomPropertyDrawer(typeof(SelectFromAttribute))]
    public class SelectFromAttributeDrawer : PropertyDrawer {
        public override VisualElement CreatePropertyGUI(SerializedProperty property) {
            var attr = attribute as SelectFromAttribute;
            
            if(property.propertyType != SerializedPropertyType.Integer) {
                if (property.isArray && property.arrayElementType != "int") {
                    return new PropertyField(property);
                }
            }

            string path = GetBasePath(property);

            var sourceProp = property.serializedObject.FindProperty($"{path}{attr.sourceFieldName}") ??
                property.serializedObject.FindProperty($"{path}<{attr.sourceFieldName}>K__BackingField");

            if (sourceProp == null || !sourceProp.isArray) {
                return new PropertyField(property);
            }

            var field = new SelectFromField();
            field.Bind(property, sourceProp);
            return field;
        }

        private string GetBasePath(SerializedProperty property) {
            var path = property.propertyPath;
            if (path.EndsWith(".Array")) {
                path = path.Substring(0, path.Length - 7);
            }

            int baseEndIndex = path.LastIndexOf('.');
            if(baseEndIndex == -1) {
                return string.Empty;
            }

            return path.Substring(0, baseEndIndex) + ".";
        }
    }
}
