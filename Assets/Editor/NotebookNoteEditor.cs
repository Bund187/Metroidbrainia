using System.Linq;
using Metroidbrainia;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(NotebookNote))]
public sealed class NotebookNoteEditor : Editor
{
    private static readonly string[] TopicIds = { "veronica", "david", "morgan", "other_notes" };
    private static readonly string[] TopicLabels = TopicIds.Select(id =>
        System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(id.Replace('_', ' '))).ToArray();

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        Draw("id");
        var topic = serializedObject.FindProperty("topicId");
        int current = System.Array.IndexOf(TopicIds, topic.stringValue);
        int selected = EditorGUILayout.Popup("Topic", current, TopicLabels);
        if (selected >= 0 && selected != current)
            topic.stringValue = TopicIds[selected];
        else if (current < 0)
            EditorGUILayout.HelpBox("Select a notebook topic.", MessageType.Warning);
        Draw("text");
        Draw("unlockMode");
        bool automatic = serializedObject.FindProperty("unlockMode").intValue == (int)NotebookUnlockMode.Automatic;
        if (automatic)
        {
            DrawRequirements();
            Draw("newTopicTitle");
        }
        serializedObject.ApplyModifiedProperties();

        if (!automatic)
            return;
        var note = (NotebookNote)target;
        var catalogs = Resources.FindObjectsOfTypeAll<MapJournalState>()
            .Select(journal => new SerializedObject(journal).FindProperty("notebookNotes"))
            .Where(catalog => Contains(catalog, note)).ToArray();
        string error = note.ValidateRequirements(source => catalogs.All(catalog => Contains(catalog, source)));
        if (error != null)
            EditorGUILayout.HelpBox(error, MessageType.Error);
        else if (catalogs.Length == 0)
            EditorGUILayout.HelpBox("Register this note and its requirements in the scene's Notebook Notes catalog.", MessageType.Info);
    }

    private void DrawRequirements()
    {
        var requirements = serializedObject.FindProperty("requiredNotes");
        int previousSize = requirements.arraySize;
        EditorGUILayout.PropertyField(requirements, true);
        for (int i = previousSize; i < requirements.arraySize; i++)
        {
            var requirement = requirements.GetArrayElementAtIndex(i);
            requirement.FindPropertyRelative("note").objectReferenceValue = null;
            requirement.FindPropertyRelative("strikeThrough").boolValue = false;
        }
    }

    private static bool Contains(SerializedProperty catalog, NotebookNote note)
    {
        for (int i = 0; i < catalog.arraySize; i++)
            if (catalog.GetArrayElementAtIndex(i).objectReferenceValue == note)
                return true;
        return false;
    }

    private void Draw(string name) => EditorGUILayout.PropertyField(serializedObject.FindProperty(name), true);
}
