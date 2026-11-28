using UnityEditor;
using UnityEngine;

public static class W11ImpactTags
{
    public const string Bullet = "W11_Bullet_Impact";
    public const string Bolt = "W11_Bolt_Impact";

    [InitializeOnLoadMethod]
    private static void AfterImport()
    {
        EditorApplication.delayCall += Ensure;
    }

    public static void Ensure()
    {
        var targets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (targets.Length == 0)
            return;

        var settings = new SerializedObject(targets[0]);
        var tags = settings.FindProperty("tags");
        AddIfMissing(tags, Bullet);
        AddIfMissing(tags, Bolt);
        if (settings.ApplyModifiedPropertiesWithoutUndo())
            AssetDatabase.SaveAssets();
    }

    private static void AddIfMissing(SerializedProperty tags, string value)
    {
        for (int index = 0; index < tags.arraySize; index++)
            if (tags.GetArrayElementAtIndex(index).stringValue == value)
                return;

        tags.InsertArrayElementAtIndex(tags.arraySize);
        tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = value;
    }
}
