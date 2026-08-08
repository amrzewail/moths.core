using UnityEditor;
using UnityEngine;

namespace Moths.Collections
{
    [CustomPropertyDrawer(typeof(OptionalProperty<>), true)]
    public class OptionalPropertyDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);

            var isEnabled = property.FindPropertyRelative("_isEnabled");
            var value = property.FindPropertyRelative("_value");

            // Draw prefix and get remaining rect
            var newPosition = EditorGUI.PrefixLabel(position, label);

            int indentLevel = EditorGUI.indentLevel;

            EditorGUI.indentLevel -= indentLevel;

            float toggleWidth = 18f;
            float spacing = 4f;

            Rect toggleRect = new Rect(position.xMax - toggleWidth, position.y, toggleWidth, EditorGUIUtility.singleLineHeight);
            Rect valueRect = new Rect(
                newPosition.x,
                newPosition.y,
                newPosition.width - toggleWidth - spacing,
                newPosition.height
            );

            EditorGUI.BeginChangeCheck();
            EditorGUI.showMixedValue = isEnabled.hasMultipleDifferentValues;
            bool newIsEnabled = EditorGUI.Toggle(toggleRect, GUIContent.none, isEnabled.boolValue);
            if (EditorGUI.EndChangeCheck())
            {
                isEnabled.boolValue = newIsEnabled;
            }
            EditorGUI.showMixedValue = false;

            if (value.isExpanded)
            {
                EditorGUI.indentLevel = indentLevel;
                valueRect = position;
            }

            using (new EditorGUI.DisabledScope(!isEnabled.boolValue))
            {
                EditorGUI.PropertyField(valueRect, value, GUIContent.none, true);
            }

            EditorGUI.indentLevel = indentLevel;

            EditorGUI.EndProperty();
        }


        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            var isOverriden = property.FindPropertyRelative("_isEnabled");
            var valueProp = property.FindPropertyRelative("_value");
            return EditorGUI.GetPropertyHeight(valueProp, GUIContent.none, true);
        }
    }
}