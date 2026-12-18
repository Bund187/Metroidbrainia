using System;
using System.Collections.Generic;
using System.Linq;

namespace Metroidbrainia
{
    public sealed class NotebookState
    {
        private readonly Dictionary<string, NotebookNote> notes = new Dictionary<string, NotebookNote>(StringComparer.Ordinal);
        private readonly NotebookNote[] automatic;
        private readonly Action<string> reportError;
        private readonly Dictionary<string, NotebookNoteProgress> unlocked = new Dictionary<string, NotebookNoteProgress>(StringComparer.Ordinal);
        private NotebookProgress progress = new NotebookProgress();

        public event Action Changed;
        public event Action NotesUnlocked;

        public NotebookState(NotebookNote[] definitions, Action<string> reportError)
        {
            this.reportError = reportError;
            var catalog = new List<NotebookNote>();
            foreach (var note in definitions)
            {
                if (note == null || string.IsNullOrWhiteSpace(note.Id) || !notes.TryAdd(note.Id, note))
                {
                    reportError("The Notebook Notes catalog contains a missing note or an empty or duplicate ID.");
                    continue;
                }
                catalog.Add(note);
            }

            var validAutomatic = new List<NotebookNote>();
            foreach (var note in catalog.Where(note => note.UnlockMode == NotebookUnlockMode.Automatic))
            {
                string error = note.ValidateRequirements(IsRegistered);
                if (error == null)
                    validAutomatic.Add(note);
                else
                    reportError($"Notebook note '{note.name}': {error}");
            }
            automatic = validAutomatic.ToArray();
        }

        private bool IsRegistered(NotebookNote note) =>
            !string.IsNullOrWhiteSpace(note.Id) && notes.TryGetValue(note.Id, out var registered) && registered == note;

        internal bool CanGrantNormalNote(NotebookNote note, Action<string> diagnostics)
        {
            if (note != null && note.UnlockMode == NotebookUnlockMode.Normal && IsRegistered(note))
                return true;
            diagnostics($"Notebook note '{(note == null ? "(missing)" : note.name)}' must be Normal and registered in the Notebook Notes catalog.");
            return false;
        }

        internal void Grant(IReadOnlyList<NotebookNote> normalNotes)
        {
            NotebookNote first = null;
            foreach (var note in normalNotes)
                if (CanGrantNormalNote(note, reportError) && Unlock(note))
                    first ??= note;

            if (first != null)
            {
                progress.pendingOpenNoteId = first.Id;
                Changed?.Invoke();
                NotesUnlocked?.Invoke();
            }
        }

        private bool Unlock(NotebookNote note)
        {
            if (IsUnlocked(note))
                return false;
            var entry = new NotebookNoteProgress { id = note.Id };
            unlocked.Add(note.Id, entry);
            progress.notes.Add(entry);
            return true;
        }

        internal bool IsUnlocked(NotebookNote note) => unlocked.ContainsKey(note.Id);

        internal HashSet<NotebookNote> StruckNotes() => automatic.Where(IsUnlocked)
            .SelectMany(note => note.RequiredNotes)
            .Where(requirement => requirement.StrikeThrough)
            .Select(requirement => requirement.Note).ToHashSet();

        public IEnumerable<NotebookNote> NotesInOrder() => progress.notes.Select(entry => notes[entry.id]);
        public bool HasUnreadNotes => progress.notes.Exists(entry => !entry.read);

        public bool IsRead(NotebookNote note) => unlocked.TryGetValue(note.Id, out var entry) && entry.read;

        public NotebookNote MarkRead(NotebookNote note)
        {
            if (!unlocked.TryGetValue(note.Id, out var entry) || entry.read)
                return null;

            entry.read = true;
            if (progress.pendingOpenNoteId == note.Id)
                progress.pendingOpenNoteId = null;

            NotebookNote first = null;
            if (note.UnlockMode == NotebookUnlockMode.Normal)
            {
                foreach (var deduction in automatic)
                {
                    if (IsUnlocked(deduction) || !deduction.RequiredNotes.Any(requirement => requirement.Note == note)
                        || !deduction.RequiredNotes.All(requirement => IsRead(requirement.Note)))
                        continue;
                    Unlock(deduction);
                    first ??= deduction;
                }
            }

            if (first != null)
                progress.pendingOpenNoteId = first.Id;
            Changed?.Invoke();
            if (first != null)
                NotesUnlocked?.Invoke();
            return first;
        }

        public NotebookNote PendingOpen => !string.IsNullOrEmpty(progress.pendingOpenNoteId)
            && notes.TryGetValue(progress.pendingOpenNoteId, out var note) ? note : null;

        public void ClearPendingOpen()
        {
            if (progress.pendingOpenNoteId == null)
                return;
            progress.pendingOpenNoteId = null;
            Changed?.Invoke();
        }

        public NotebookProgress Capture() => new NotebookProgress
        {
            notes = progress.notes.Select(entry => new NotebookNoteProgress { id = entry.id, read = entry.read }).ToList(),
            pendingOpenNoteId = progress.pendingOpenNoteId
        };

        public void Restore(NotebookProgress saved)
        {
            progress = new NotebookProgress();
            unlocked.Clear();
            if (saved == null)
                return;
            foreach (var entry in saved.notes)
            {
                if (!notes.TryGetValue(entry.id, out var note) || !Unlock(note))
                    continue;
                unlocked[entry.id].read = entry.read;
            }

            if (!string.IsNullOrEmpty(saved.pendingOpenNoteId) && unlocked.ContainsKey(saved.pendingOpenNoteId))
                progress.pendingOpenNoteId = saved.pendingOpenNoteId;
            else
                progress.pendingOpenNoteId = progress.notes.FirstOrDefault(entry => !entry.read
                    && notes[entry.id].UnlockMode == NotebookUnlockMode.Automatic)?.id;
        }
    }
}
