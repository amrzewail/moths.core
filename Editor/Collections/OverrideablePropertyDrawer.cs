using UnityEditor;
using UnityEngine;

namespace Moths.Collections
{
    [CustomPropertyDrawer(typeof(OverrideableProperty<>), true)]
    public class OverrideablePropertyDrawer : PropertyDrawer
    {
        private const float ToggleWidth = 18f;
        private const float Spacing = 2f;

        public override void OnGUI(
            Rect position,
            SerializedProperty property,
            GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);

            var isOverriden = property.FindPropertyRelative("_isOverriden");
            var @override = property.FindPropertyRelative("_override");
            var value = property.FindPropertyRelative("_value");

            // Draw prefix and get remaining rect
            var newPosition = EditorGUI.PrefixLabel(position, new GUIContent(label + (isOverriden.boolValue ? " (Overriden)" : "")));

            int indentLevel = EditorGUI.indentLevel;

            EditorGUI.indentLevel -= indentLevel;

            Rect toggleRect = new Rect(
                position.xMax - ToggleWidth,
                position.y,
                ToggleWidth,
                EditorGUIUtility.singleLineHeight
            );

            Rect valueRect = new Rect(
                newPosition.x,
                newPosition.y,
                newPosition.width - ToggleWidth - Spacing,
                newPosition.height
            );

            EditorGUI.BeginChangeCheck();
            EditorGUI.showMixedValue = isOverriden.hasMultipleDifferentValues;

            bool newIsOverriden = EditorGUI.Toggle(
                toggleRect,
                GUIContent.none,
                isOverriden.boolValue
            );

            if (EditorGUI.EndChangeCheck())
            {
                isOverriden.boolValue = newIsOverriden;
            }

            EditorGUI.showMixedValue = false;

            var propertyToDraw = isOverriden.boolValue
                ? @override
                : value;

            if (propertyToDraw.isExpanded)
            {
                EditorGUI.indentLevel = indentLevel;
                valueRect = position;
            }

            EditorGUI.PropertyField(
                valueRect,
                propertyToDraw,
                GUIContent.none,
                true
            );

            EditorGUI.indentLevel = indentLevel;

            EditorGUI.EndProperty();
        }

        public override float GetPropertyHeight(
            SerializedProperty property,
            GUIContent label)
        {
            var isOverriden = property.FindPropertyRelative("_isOverriden");
            var value = property.FindPropertyRelative("_value");
            var @override = property.FindPropertyRelative("_override");

            return EditorGUI.GetPropertyHeight(
                isOverriden.boolValue ? @override : value,
                GUIContent.none,
                true
            );
        }
    }
}