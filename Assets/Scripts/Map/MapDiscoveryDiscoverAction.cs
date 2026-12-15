using UnityEngine;

namespace Metroidbrainia
{
    [DisallowMultipleComponent]
    public sealed class MapDiscoveryDiscoverAction : MonoBehaviour
    {
        [SerializeField] private MapJournalState journalState;
        [SerializeField] private MapDiscoveryDefinition[] discoveries = new MapDiscoveryDefinition[0];

        [SerializeField] private NotebookNote[] normalNotes = new NotebookNote[0];

        public void Discover()
        {
            if (journalState == null || discoveries == null)
                return;
            if (normalNotes.Length == 0)
                journalState.DiscoverDiscoveries(discoveries);
            else
                journalState.GrantNotebookKnowledge(discoveries, normalNotes);
        }
    }
}
