using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(ShowIfAttribute))]
public class ShowIfDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        if (ShouldShow(property))
        {
            EditorGUI.PropertyField(position, property, label, true);
        }
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        return ShouldShow(property)
            ? EditorGUI.GetPropertyHeight(property, label, true)
            : -EditorGUIUtility.standardVerticalSpacing;
    }

    private bool ShouldShow(SerializedProperty property)
    {
        ShowIfAttribute showIf = (ShowIfAttribute)attribute;
        string path = property.propertyPath.Replace(property.name, showIf.ConditionFieldName);
        SerializedProperty conditionProperty = property.serializedObject.FindProperty(path);

        if (conditionProperty == null)
        {
            return true;
        }

        // Handle Enum comparison
        if (conditionProperty.propertyType == SerializedPropertyType.Enum && showIf.HasExpectedValue)
        {
            return conditionProperty.intValue == (int)showIf.ExpectedValue;
        }

        // Handle Boolean comparison
        if (conditionProperty.propertyType == SerializedPropertyType.Boolean)
        {
            bool expectedBool = showIf.HasExpectedValue ? (bool)showIf.ExpectedValue : true;
            return conditionProperty.boolValue == expectedBool;
        }

        return true;
    }
}