using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class OctoPreview
{
    static readonly BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    public static string Set(int width, int height)
    {
        var assembly = typeof(EditorWindow).Assembly;
        var sizesType = assembly.GetType("UnityEditor.GameViewSizes");
        var instance = typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null);
        var group = sizesType.GetProperty("currentGroup", Flags).GetValue(instance);
        var groupType = group.GetType();
        var texts = (string[])groupType.GetMethod("GetDisplayTexts", Flags).Invoke(group, null);
        string name = "Octo " + width + ":" + height;
        int index = Array.FindIndex(texts, text => text.StartsWith(name, StringComparison.Ordinal));
        if (index < 0)
        {
            var type = assembly.GetType("UnityEditor.GameViewSize");
            var variant = assembly.GetType("UnityEditor.GameViewSizeType");
            var viewSize = Activator.CreateInstance(type, Flags, null,
                new[] { Enum.Parse(variant, "FixedResolution"), (object)width, height, name }, null);
            groupType.GetMethod("AddCustomSize", Flags).Invoke(group, new[] { viewSize });
            index = texts.Length;
        }
        var window = EditorWindow.GetWindow(assembly.GetType("UnityEditor.GameView"), false, "Game", false);
        window.GetType().GetProperty("selectedSizeIndex", Flags).SetValue(window, index);
        window.Repaint();
        return name;
    }
}
