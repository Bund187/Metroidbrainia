using System;
using UnityEngine;
using UnityEngine.Localization;

namespace Metroidbrainia
{
    public enum NotebookUnlockMode { Requirements, Direct }
    public enum NotebookRequirementMode { All, AtLeastN }

    [CreateAssetMenu(menuName = "Metroidbrainia/Notebook/Note")]
    public sealed class NotebookNote : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string topicId;
        [SerializeField] private LocalizedString text = new LocalizedString();
        [SerializeField] private UnityEngine.Object original;

        [SerializeField] private NotebookUnlockMode unlockMode;
        [SerializeField] private MapDiscoveryDefinition[] discoveries = new MapDiscoveryDefinition[0];
        [SerializeField] private NotebookRequirementMode discoveryMode;
        [SerializeField, Min(1)] private int discoveryMinimum = 1;
        [SerializeField] private NotebookNote[] prerequisites = new NotebookNote[0];
        [SerializeField] private NotebookRequirementMode noteMode;
        [SerializeField, Min(1)] private int noteMinimum = 1;

        [Header("Optional effects")]
        [SerializeField] private NotebookNote[] strikeThrough = new NotebookNote[0];
        [SerializeField] private NotebookNote[] condense = new NotebookNote[0];
        [SerializeField] private LocalizedString newTopicTitle = new LocalizedString();

        public string Id => id;
        public string TopicId => topicId;
        public LocalizedString Text => text;
        public UnityEngine.Object Original => original;
        public NotebookUnlockMode UnlockMode => unlockMode;
        public MapDiscoveryDefinition[] Discoveries => discoveries;
        public NotebookRequirementMode DiscoveryMode => discoveryMode;
        public int DiscoveryMinimum => discoveryMinimum;
        public NotebookRequirementMode NoteMode => noteMode;
        public int NoteMinimum => noteMinimum;
        public NotebookNote[] Prerequisites => prerequisites;
        public NotebookNote[] StrikeThrough => strikeThrough;
        public NotebookNote[] Condense => condense;
        public LocalizedString NewTopicTitle => newTopicTitle;
    }
}
