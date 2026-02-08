using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;


namespace Dk_Utils.StateMachine.Editor {

    [CustomPropertyDrawer(typeof(BlackBoardVariableReference<>))]
    public class PropertyReferencePropertyDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property) {
            return new();
        }
    }
}