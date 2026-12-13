using System;
using UnityEngine;

namespace Metroidbrainia
{
    [DisallowMultipleComponent]
    public sealed class NotebookNoteAction : MonoBehaviour
    {
        [SerializeField] private MapJournalState journal;
        [Tooltip("Only notes with Unlock Mode set to Normal can be granted here.")]
        [UnityEngine.Serialization.FormerlySerializedAs("directNotes")]
        [SerializeField] private NotebookNote[] normalNotes = Array.Empty<NotebookNote>();
        [Tooltip("Optional discoveries from the same interaction.")]
        [SerializeField] private MapDiscoveryDefinition[] discoveries = Array.Empty<MapDiscoveryDefinition>();

        public void Grant()
        {
            if (journal == null)
            {
                Debug.LogError("Assign the Map Journal State for this Notebook Note Action.", this);
                return;
            }
            journal.GrantNotebookKnowledge(discoveries, normalNotes);
        }
    }
}
