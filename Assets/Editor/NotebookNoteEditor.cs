using Metroidbrainia;
using UnityEditor;

[CustomEditor(typeof(NotebookNote))]
public sealed class NotebookNoteEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUI.BeginDisabledGroup(true);
        Draw("m_Script");
        EditorGUI.EndDisabledGroup();
        Draw("id");
        Draw("topicId");
        Draw("text");
        Draw("original");
        Draw("unlockMode");
        if (serializedObject.FindProperty("unlockMode").intValue == (int)NotebookUnlockMode.Requirements)
        {
            DrawGroup("discoveries", "discoveryMode", "discoveryMinimum", "Discoveries");
            DrawGroup("prerequisites", "noteMode", "noteMinimum", "Notebook Notes");
        }
        Draw("strikeThrough");
        Draw("condense");
        Draw("newTopicTitle");
        serializedObject.ApplyModifiedProperties();

        var note = (NotebookNote)target;
        if (note.UnlockMode == NotebookUnlockMode.Direct && (note.Discoveries.Length > 0 || note.Prerequisites.Length > 0))
            EditorGUILayout.HelpBox("Switch to Requirements to clear the existing lists before using Direct.", MessageType.Error);
    }

    private void DrawGroup(string references, string mode, string minimum, string label)
    {
        EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
        Draw(references);
        Draw(mode);
        if (serializedObject.FindProperty(mode).intValue == (int)NotebookRequirementMode.AtLeastN)
            Draw(minimum);
    }

    private void Draw(string name) => EditorGUILayout.PropertyField(serializedObject.FindProperty(name), true);
}
