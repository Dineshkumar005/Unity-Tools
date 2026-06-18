using UnityEngine;
using UnityEditor;
using Dk_Utils.Attributes;
using UnityEngine.UIElements;
using UnityEditor.UIElements;

namespace Dk_Utils.EditorTools {

    [CustomPropertyDrawer(typeof(HorizontalLayoutAttribute))]
    public class HorizontalLayoutAttributeDrawer : PropertyDrawer {
        public override VisualElement CreatePropertyGUI(SerializedProperty property) {
            var element = new VisualElement();
            var container = element;

            var prop = property.Copy();
            var end = property.GetEndProperty();

            if (prop.NextVisible(true)) {
                var label = new Label(property.displayName);
                element.Add(label);

                container = new VisualElement();
                container.style.flexDirection = FlexDirection.Row;
                container.style.alignItems = Align.Center;
                element.Add(container);
            }

            while (!SerializedProperty.EqualContents(prop, end)) {

                var field = new PropertyField(prop.Copy());
                field.style.flexGrow = 1;

                container.Add(field);
                if (!prop.NextVisible(false))
                    break;
            }

            return element;
        }
    }
}
