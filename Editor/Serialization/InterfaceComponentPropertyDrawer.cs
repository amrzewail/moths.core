using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Moths.Serialization
{
    [CustomPropertyDrawer(typeof(InterfaceComponent<>), true)]
    public class InterfaceComponentPropertyDrawer : PropertyDrawer
    {
        // public override VisualElement CreatePropertyGUI(SerializedProperty property)
        // {
        //     
        //     return base.CreatePropertyGUI(property);
        // }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            // Get the backing MonoBehaviour field
            var objProp = property.FindPropertyRelative("_object");

            EditorGUI.BeginProperty(position, label, property);

            Type fieldType = fieldInfo.FieldType;

            if (fieldInfo.FieldType.IsArray)
            {
                fieldType = fieldType.GetElementType();
            }

            var targetType = fieldType.GetGenericArguments()[0];

            var newObj = EditorGUI.ObjectField(position, label, objProp.objectReferenceValue, typeof(Object), true);

            if (!newObj)
            {
                // Draw object field, but restrict to MonoBehaviours
                newObj = EditorGUI.ObjectField(position, label, objProp.objectReferenceValue, targetType, true);
            }

            if (newObj != objProp.objectReferenceValue)
            {
                // Validate: only accept if it implements the generic interface
                if (newObj == null || targetType.IsAssignableFrom(newObj.GetType()))
                {
                    objProp.objectReferenceValue = newObj;
                }
                else if (newObj is GameObject gameObject && gameObject.TryGetComponent(targetType, out Component component))
                {
                    objProp.objectReferenceValue = component;
                }
                else
                {
                    Debug.LogWarning($"Assigned object does not implement {targetType.Name}");
                }
            }

            EditorGUI.EndProperty();
        }

    }
}