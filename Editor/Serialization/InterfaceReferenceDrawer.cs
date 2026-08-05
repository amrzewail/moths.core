using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Moths.Serialization
{
    [CustomPropertyDrawer(typeof(InterfaceReference<>), true)]
    public class InterfaceReferenceDrawer : PropertyDrawer
    {
        private Type _interfaceType;
        private List<Type> _implementedTypes;
        private string[] _implementedTypesPaths;

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            CheckAndFixDuplicateReference(property);
            return EditorGUI.GetPropertyHeight(property.FindPropertyRelative("_object"), true);
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            CheckAndFixDuplicateReference(property);

            if (_interfaceType == null) BuildTypes(property);

            EditorGUI.BeginChangeCheck();

            DrawProperty(position, property.FindPropertyRelative("_object"), label);

            if (EditorGUI.EndChangeCheck())
            {
                property.serializedObject.ApplyModifiedProperties();
            }
        }

        private void CheckAndFixDuplicateReference(SerializedProperty property)
        {
            SerializedProperty objectProp = property.FindPropertyRelative("_object");
            if (objectProp == null || objectProp.managedReferenceValue == null) return;

            string path = property.propertyPath;
            int lastIndex = path.LastIndexOf(".Array.data[");
            if (lastIndex < 0) return;

            string arrayPath = path.Substring(0, lastIndex);
            SerializedProperty arrayProp = property.serializedObject.FindProperty(arrayPath);
            if (arrayProp == null || !arrayProp.isArray) return;

            string indexStr = path.Substring(lastIndex + ".Array.data[".Length);
            int closeBracket = indexStr.IndexOf(']');
            if (closeBracket < 0) return;

            if (!int.TryParse(indexStr.Substring(0, closeBracket), out int currentIndex)) return;

            object currentVal = objectProp.managedReferenceValue;

            for (int i = 0; i < currentIndex; i++)
            {
                SerializedProperty elementProp = arrayProp.GetArrayElementAtIndex(i);
                SerializedProperty elementObjProp = elementProp.FindPropertyRelative("_object");
                if (elementObjProp != null && elementObjProp.managedReferenceValue != null)
                {
                    bool isDuplicate = ReferenceEquals(currentVal, elementObjProp.managedReferenceValue) ||
                                       (objectProp.managedReferenceId != -2L && objectProp.managedReferenceId != 0L && objectProp.managedReferenceId == elementObjProp.managedReferenceId);

                    if (isDuplicate)
                    {
                        object cloned = DuplicateObject(currentVal);
                        objectProp.managedReferenceValue = cloned;
                        property.serializedObject.ApplyModifiedProperties();
                        property.serializedObject.Update();
                        break;
                    }
                }
            }
        }

        private static object DuplicateObject(object source, HashSet<object> visited = null)
        {
            if (source == null) return null;
            visited ??= new HashSet<object>();
            if (visited.Contains(source)) return source;
            visited.Add(source);

            Type type = source.GetType();
            try
            {
                object newInstance = null;
                try
                {
                    newInstance = Activator.CreateInstance(type, true);
                }
                catch
                {
                    newInstance = System.Runtime.Serialization.FormatterServices.GetUninitializedObject(type);
                }

                if (newInstance != null)
                {
                    string json = JsonUtility.ToJson(source);
                    if (!string.IsNullOrEmpty(json) && json != "{}")
                    {
                        JsonUtility.FromJsonOverwrite(json, newInstance);
                    }

                    CopySerializeReferenceFields(source, newInstance, type, visited);
                }
                return newInstance;
            }
            catch
            {
                return null;
            }
        }

        private static void CopySerializeReferenceFields(object source, object target, Type type, HashSet<object> visited)
        {
            if (source == null || target == null || type == null) return;

            FieldInfo[] fields = type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            foreach (var field in fields)
            {
                if (Attribute.IsDefined(field, typeof(SerializeReference)))
                {
                    object val = field.GetValue(source);
                    if (val != null)
                    {
                        field.SetValue(target, DuplicateObject(val, visited));
                    }
                }
                else if (!field.FieldType.IsPrimitive && !field.FieldType.IsEnum && field.FieldType.IsValueType)
                {
                    object structSource = field.GetValue(source);
                    object structTarget = field.GetValue(target);
                    CopySerializeReferenceFields(structSource, structTarget, field.FieldType, visited);
                    field.SetValue(target, structTarget);
                }
            }

            if (type.BaseType != null && type.BaseType != typeof(object))
            {
                CopySerializeReferenceFields(source, target, type.BaseType, visited);
            }
        }


        private void BuildTypes(SerializedProperty property)
        {
            if (property.boxedValue == null) return;

            Type actualType = property.boxedValue.GetType();
            MethodInfo getInterfaceMethod = actualType.GetMethod("GetInterfaceType", BindingFlags.Public | BindingFlags.Instance);

            _interfaceType = (Type)getInterfaceMethod.Invoke(property.boxedValue, null);

            var type = _interfaceType;
            var types = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(s => s.GetTypes())
                .Where(p => !p.IsInterface && !p.IsAbstract && p != type && type.IsAssignableFrom(p));

            _implementedTypes = types.ToList();
            _implementedTypesPaths = _implementedTypes.Select(t =>
            {
                // 1. Try to get the attribute from the class type
                // (Note: If your attribute class is named 'InterfaceReferenceAttribute', use that instead)
                var interfaceAttr = t.GetCustomAttribute<InterfaceReferenceAttribute>();

                // 2. If the attribute exists, return its Path. Otherwise, fall back to the class Name.
                if (interfaceAttr != null)
                {
                    return interfaceAttr.path; // Replace .Path with the actual property name in your attribute
                }
                else
                {
                    return t.Name;
                }

            }).Prepend("Null").ToArray();
        }

        private void DrawProperty(Rect position, SerializedProperty property, GUIContent label)
        {
            int selected = -1;

            if (property.managedReferenceValue == null)
            {
                selected = 0;
            }
            else
            {
                selected = _implementedTypes.IndexOf(property.managedReferenceValue.GetType()) + 1;
            }

            int newSelected = EditorGUI.Popup(new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight), label.text, selected, _implementedTypesPaths);

            if (newSelected > 0 && newSelected != selected)
            {
                selected = newSelected;
                property.managedReferenceValue = Activator.CreateInstance(_implementedTypes[selected - 1]);
            }
            else if (newSelected == 0)
            {
                property.managedReferenceValue = null;
            }

            if (property.managedReferenceValue != null)
            {
                EditorGUI.PropertyField(position, property, new GUIContent(""), true);
            }
        }
    }
}