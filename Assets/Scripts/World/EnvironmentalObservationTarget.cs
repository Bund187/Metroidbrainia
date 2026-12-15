using System;
using UnityEngine;

namespace Metroidbrainia
{
    [DisallowMultipleComponent]
    public sealed class EnvironmentalObservationTarget : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float maximumDistance = 3f;
        [SerializeField, Min(0.01f)] private float observationDuration = 0.6f;
        [SerializeField] private MapDiscoveryDefinition[] discoveries = Array.Empty<MapDiscoveryDefinition>();
        [UnityEngine.Serialization.FormerlySerializedAs("normalNotes")]
        [SerializeField] private NotebookNote[] normalNotes = Array.Empty<NotebookNote>();

        private bool geometryValid;
        private bool knowledgeChecked;
        private bool knowledgeValid;

        internal float MaximumDistance => maximumDistance;
        internal float ObservationDuration => observationDuration;
        internal uint Interruption { get; private set; }

        private void Awake()
        {
            geometryValid = ValidPositive(maximumDistance) && ValidPositive(observationDuration);
            if (!geometryValid)
                Report("Maximum Distance and Observation Duration must be positive finite values.");
            if (discoveries.Length == 0 && normalNotes.Length == 0)
            {
                Report("Assign at least one Discovery or Normal Note.");
                geometryValid = false;
            }

            var colliders = GetComponentsInChildren<Collider>(true);
            foreach (var collider in colliders)
            {
                int layer = collider.gameObject.layer;
                if (collider.GetComponentInParent<EnvironmentalObservationTarget>(true) == this
                    && layer != 2 && layer != 5 && layer != LayerMask.NameToLayer("PixelArm")
                    && collider.enabled)
                    return;
            }
            Report("Add an enabled Collider on this object or a child, on a world layer included by the detector (for example Default).");
            geometryValid = false;
        }

        private void OnDisable() => Interruption++;

        internal bool HasPendingKnowledge(MapJournalState journal)
        {
            if (!geometryValid)
                return false;
            if (!knowledgeChecked)
            {
                knowledgeChecked = true;
                knowledgeValid = true;
                foreach (var discovery in discoveries)
                    knowledgeValid &= journal.CanGrantDiscovery(discovery, Report);
                foreach (var note in normalNotes)
                    knowledgeValid &= journal.Notebook.CanGrantNormalNote(note, Report);
            }
            if (!knowledgeValid)
                return false;

            foreach (var discovery in discoveries)
                if (journal.GetDiscoveryState(discovery) == MapEntryState.Undiscovered)
                    return true;
            foreach (var note in normalNotes)
                if (!journal.Notebook.IsUnlocked(note))
                    return true;
            return false;
        }

        internal void Grant(MapJournalState journal) => journal.GrantNotebookKnowledge(discoveries, normalNotes);

        private void Report(string message) => Debug.LogError($"Observation target '{name}': {message}", this);
        private static bool ValidPositive(float value) => value > 0f && !float.IsInfinity(value);
    }
}
