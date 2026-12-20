using System;
using System.Reflection;
using UnityEditor;

/// <summary>Game View size used by the in-Editor interface checks.</summary>
public static class ProgressionUiValidation
{
    /// <summary>Set the Game View to the requested dimensions for the UI validation.</summary>
    public static void Resolution(int width,int height)
    {
        var assembly=typeof(Editor).Assembly; const BindingFlags flags=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
        var sizes=assembly.GetType("UnityEditor.GameViewSizes"); var instance=sizes.BaseType.GetProperty("instance",flags).GetValue(null);
        var group=sizes.GetProperty("currentGroup",flags).GetValue(instance);
        var size=Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"),Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),width,height,"Progression "+width+"x"+height);
        int index=(int)group.GetType().GetMethod("GetBuiltinCount",flags).Invoke(group,null)+(int)group.GetType().GetMethod("GetCustomCount",flags).Invoke(group,null);
        group.GetType().GetMethod("AddCustomSize",flags).Invoke(group,new[]{size});
        var viewType=assembly.GetType("UnityEditor.GameView"); var window=EditorWindow.GetWindow(viewType);
        viewType.GetProperty("selectedSizeIndex",flags).SetValue(window,index); window.Focus(); window.Repaint();
    }
}
