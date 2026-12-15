using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;

namespace Metroidbrainia
{
    public enum NotebookUnlockMode { Automatic = 0, Normal = 1 }

    [CreateAssetMenu(menuName = "Metroidbrainia/Notebook/Note")]
    public sealed class NotebookNote : ScriptableObject
    {
        [Serializable]
        public sealed class RequiredNote
        {
            [SerializeField] private NotebookNote note;
            [SerializeField] private bool strikeThrough;

            public NotebookNote Note => note;
            public bool StrikeThrough => strikeThrough;
        }

        [SerializeField] private string id;
        [SerializeField] private string topicId;
        [SerializeField] private LocalizedString text = new LocalizedString();
        [SerializeField] private NotebookUnlockMode unlockMode = NotebookUnlockMode.Normal;
        [SerializeField] private RequiredNote[] requiredNotes = Array.Empty<RequiredNote>();
        [SerializeField] private LocalizedString newTopicTitle = new LocalizedString();

        public string Id => id;
        public string TopicId => topicId;
        public LocalizedString Text => text;
        public NotebookUnlockMode UnlockMode => unlockMode;
        public IReadOnlyList<RequiredNote> RequiredNotes => requiredNotes ?? Array.Empty<RequiredNote>();
        public LocalizedString NewTopicTitle => newTopicTitle;

        public string ValidateRequirements(Func<NotebookNote, bool> isRegistered)
        {
            if (unlockMode != NotebookUnlockMode.Automatic)
                return null;
            if (requiredNotes == null || requiredNotes.Length == 0)
                return "Assign at least one required note.";
            var seen = new HashSet<NotebookNote>();
            foreach (var requirement in requiredNotes)
            {
                var source = requirement?.Note;
                if (source == null)
                    return "A required note is missing.";
                if (source == this)
                    return "A note cannot require itself.";
                if (source.UnlockMode != NotebookUnlockMode.Normal)
                    return $"'{source.name}' must be a Normal note.";
                if (!seen.Add(source))
                    return $"'{source.name}' is listed more than once.";
                if (!isRegistered(source))
                    return $"'{source.name}' is outside the Notebook Notes catalog.";
            }
            return null;
        }
    }
}
