using UnityEditor;

namespace Metroidbrainia.Hand3DExperiment.Editor
{
    [CustomEditor(typeof(Hand3DOKRevealable))]
    public sealed class Hand3DOKRevealableEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var revealable = (Hand3DOKRevealable)target;
            if (revealable.HasObservationColliderConflict)
                EditorGUILayout.HelpBox("The same collider is assigned to Physical Colliders and Observation Surfaces. It will not be synchronized. Use a separate observation trigger so hidden objects remain observable.", MessageType.Warning);
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.Toggle("Is Permanently Resolved", revealable.IsPermanentlyResolved);
                EditorGUILayout.FloatField("Observation Progress", revealable.ObservationProgress);
            }
            EditorGUILayout.HelpBox("Permanent modes require Observation Surfaces: assign a Renderer from the list and a collider matching its visible geometry. Obstacles need colliders. Configure mode and surfaces before Play.", MessageType.Info);
            EditorGUILayout.HelpBox("Follow Visibility is recommended for objects that become solid/intangible. Assign only physical colliders here; keep observation triggers separate. Keep Original preserves existing collision behavior. Configure before Play.", MessageType.Info);
        }
    }
}
