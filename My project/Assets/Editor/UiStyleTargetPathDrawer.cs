using System.Collections.Generic;
using PickleVerse.Settings;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

[CustomEditor(typeof(UiStyleBindings)), CanEditMultipleObjects]
sealed class UiStyleBindingsEditor : Editor
{
    public override VisualElement CreateInspectorGUI()
    {
        var inspector = new VisualElement();
        InspectorElement.FillDefaultInspector(inspector, serializedObject, this);
        return inspector;
    }
}

[CustomPropertyDrawer(typeof(UiStyleTargetPathAttribute))]
sealed class UiStyleTargetPathDrawer : PropertyDrawer
{
    const string StylePath = "Assets/Editor/UiStyleTargetPathDrawer.uss";
    static StyleSheet rowStyles;

    public override VisualElement CreatePropertyGUI(SerializedProperty property)
    {
        var row = new VisualElement();
        if (!rowStyles)
            rowStyles = AssetDatabase.LoadAssetAtPath<StyleSheet>(StylePath);
        if (rowStyles)
            row.styleSheets.Add(rowStyles);

        var target = new ObjectField(property.displayName)
        {
            bindingPath = property.propertyPath,
            objectType = fieldInfo.FieldType.GetElementType(),
            allowSceneObjects = true
        };
        var path = new Label();
        path.AddToClassList("ui-style-target-path");
        row.Add(target);
        row.Add(path);

        void ShowPath(Object value)
        {
            path.text = value is Component component && component ? HierarchyPath(component.transform) : string.Empty;
            path.tooltip = path.text;
            path.EnableInClassList("ui-style-target-path--empty", path.text.Length == 0);
        }

        void RefreshHierarchy() => ShowPath(target.showMixedValue ? null : target.value);

        ShowPath(property.hasMultipleDifferentValues ? null : property.objectReferenceValue);
        row.TrackPropertyValue(property, changed =>
            ShowPath(changed.hasMultipleDifferentValues ? null : changed.objectReferenceValue));
        row.RegisterCallback<AttachToPanelEvent>(_ => EditorApplication.hierarchyChanged += RefreshHierarchy);
        row.RegisterCallback<DetachFromPanelEvent>(_ => EditorApplication.hierarchyChanged -= RefreshHierarchy);

        return row;
    }

    static string HierarchyPath(Transform target)
    {
        var names = new Stack<string>();
        for (var current = target; current; current = current.parent)
            names.Push(current.name);

        return string.Join(" › ", names);
    }
}
