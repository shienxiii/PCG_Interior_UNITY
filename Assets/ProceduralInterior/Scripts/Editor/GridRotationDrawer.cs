using UnityEngine;
using UnityEditor;

[CustomPropertyDrawer(typeof(GridRotationAttribute))]
public class GridRotationDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        if (property.propertyType != SerializedPropertyType.Integer)
        {
            EditorGUI.LabelField(position, label.text, "Use with int only.");
            return;
        }

        GridRotationAttribute dropdown = (GridRotationAttribute)attribute;

        // Draws the dropdown and assigns the selected integer value back to the property
        property.intValue = EditorGUI.IntPopup(
            position,
            label.text,
            property.intValue,
            dropdown.DisplayNames,
            dropdown.Values
        );
    }
}