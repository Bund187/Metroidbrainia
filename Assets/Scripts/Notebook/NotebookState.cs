using System;
using System.Collections.Generic;
using System.Linq;

namespace Metroidbrainia
{
    public sealed class NotebookState
    {
        private readonly Dictionary<string, NotebookNote> notes;
        private readonly NotebookNote[] rules;
        private readonly Dictionary<string, MapDiscoveryDefinition> discoveries;
        private readonly Func<MapDiscoveryDefinition, MapEntryState> discoveryState;
        private readonly Action<string> reportError;
        private readonly Dictionary<NotebookNote, bool> validNotes = new Dictionary<NotebookNote, bool>();
        private readonly Dictionary<string, NotebookNoteProgress> unlocked = new Dictionary<string, NotebookNoteProgress>(StringComparer.Ordinal);
        private NotebookProgress progress = new NotebookProgress();

        public event Action Changed;
        public event Action NotesUnlocked;

        public NotebookState(NotebookNote[] noteDefinitions,
            MapDiscoveryDefinition[] discoveryDefinitions, Func<MapDiscoveryDefinition, MapEntryState> discoveryState,
            Action<string> reportError)
        {
            this.discoveryState = discoveryState;
            this.reportError = reportError;
            notes = Catalog(noteDefinitions, entry => entry.Id, reportError);
            discoveries = Catalog(discoveryDefinitions, entry => entry.Id, reportError);
            var path = new List<NotebookNote>();
            rules = noteDefinitions.Where(note => note != null && Registered(notes, note, note.Id)
                && ValidateNote(note, path) && note.UnlockMode == NotebookUnlockMode.Requirements).ToArray();
        }

        internal void Grant(IReadOnlyList<MapDiscoveryDefinition> newlyDiscovered, IReadOnlyList<NotebookNote> directNotes)
        {
            NotebookNote original = null;
            foreach (var note in directNotes)
            {
                if (CanGrantDirectNote(note, reportError) && Unlock(note))
                    original ??= note;
            }

            if (newlyDiscovered.Count > 0)
            {
                foreach (var note in rules)
                    if (AccompaniesDiscovery(note, newlyDiscovered) && Unlock(note))
                        original ??= note;
            }
            if (original != null || newlyDiscovered.Count > 0)
                EvaluateAndNotify(original, true);
        }

        internal bool CanGrantDiscovery(MapDiscoveryDefinition discovery, Action<string> diagnostics = null)
        {
            if (discovery != null && Registered(discoveries, discovery, discovery.Id))
                return true;
            (diagnostics ?? reportError)($"Discovery '{(discovery == null ? "(missing)" : discovery.name)}' must be registered in the save catalog.");
            return false;
        }

        internal bool CanGrantDirectNote(NotebookNote note, Action<string> diagnostics)
        {
            if (note != null && note.UnlockMode == NotebookUnlockMode.Direct
                && validNotes.TryGetValue(note, out bool valid) && valid)
                return true;
            if (note == null)
                diagnostics("Missing direct note reference.");
            else if (note.UnlockMode != NotebookUnlockMode.Direct)
                diagnostics($"Notebook note '{note.name}': only Direct notes can be granted by an interaction.");
            else
                diagnostics($"Notebook note '{note.name}' must be valid and registered in the Notebook Notes catalog.");
            return false;
        }

        internal bool IsUnlocked(NotebookNote note) => unlocked.ContainsKey(note.Id);

        internal void EvaluateRestoredRequirements() => EvaluateAndNotify(null, false);

        private bool Unlock(NotebookNote note)
        {
            if (unlocked.ContainsKey(note.Id))
                return false;
            var entry = new NotebookNoteProgress { id = note.Id };
            unlocked.Add(note.Id, entry);
            progress.notes.Add(entry);
            return true;
        }

        private void EvaluateAndNotify(NotebookNote original, bool notify)
        {
            NotebookNote latestDeduction = null;
            bool advanced;
            do
            {
                advanced = false;
                foreach (var note in rules)
                {
                    if (unlocked.ContainsKey(note.Id) || !RequirementsMet(note) || !Unlock(note))
                        continue;
                    advanced = true;
                    latestDeduction = note;
                }
            } while (advanced);

            if (!notify)
                return;
            NotebookNote destination = original ?? latestDeduction;
            if (destination != null)
                progress.pendingOpenNoteId = destination.Id;
            if (destination == null)
                return;
            Changed?.Invoke();
            NotesUnlocked?.Invoke();
        }

        private static bool AccompaniesDiscovery(NotebookNote note, IReadOnlyList<MapDiscoveryDefinition> newlyDiscovered)
        {
            if (note.Prerequisites.Length > 0)
                return false;
            return note.Discoveries.Length == 1 && newlyDiscovered.Contains(note.Discoveries[0]);
        }


        public IEnumerable<NotebookNote> NotesInOrder()
        {
            foreach (var entry in progress.notes)
            {
                if (notes.TryGetValue(entry.id, out var note))
                    yield return note;
            }
        }

        public bool IsRead(NotebookNote note) => unlocked.TryGetValue(note.Id, out var entry) && entry.read;

        public void MarkRead(NotebookNote note)
        {
            if (!unlocked.TryGetValue(note.Id, out var entry) || entry.read)
                return;
            entry.read = true;
            Changed?.Invoke();
        }

        public NotebookNote ConsumePendingOpen()
        {
            var id = progress.pendingOpenNoteId;
            if (string.IsNullOrEmpty(id))
                return null;
            progress.pendingOpenNoteId = null;
            Changed?.Invoke();
            return notes.TryGetValue(id, out var note) ? note : null;
        }

        public NotebookProgress Capture() => Copy(progress);

        public void Restore(NotebookProgress saved)
        {
            progress = saved == null ? new NotebookProgress() : Copy(saved);
            if (!string.IsNullOrEmpty(progress.pendingOpenNoteId) && !notes.ContainsKey(progress.pendingOpenNoteId))
                progress.pendingOpenNoteId = null;
            unlocked.Clear();
            foreach (var entry in progress.notes)
                unlocked.Add(entry.id, entry);
        }

        private static NotebookProgress Copy(NotebookProgress source) => new NotebookProgress
        {
            notes = source.notes.Select(note => new NotebookNoteProgress { id = note.id, read = note.read }).ToList(),
            pendingOpenNoteId = source.pendingOpenNoteId
        };

        private bool RequirementsMet(NotebookNote note) =>
            MeetsGroup(note.Discoveries, note.DiscoveryMode, note.DiscoveryMinimum, entry =>
                discoveryState(entry) is MapEntryState.PendingReveal or MapEntryState.Revealed)
            && MeetsGroup(note.Prerequisites, note.NoteMode, note.NoteMinimum, entry => unlocked.ContainsKey(entry.Id));

        private static bool MeetsGroup<T>(T[] entries, NotebookRequirementMode mode, int minimum, Func<T, bool> hasKnowledge) =>
            entries.Length == 0 || (mode == NotebookRequirementMode.All
                ? entries.All(hasKnowledge) : entries.Count(hasKnowledge) >= minimum);

        private bool ValidateNote(NotebookNote note, List<NotebookNote> path)
        {
            if (validNotes.TryGetValue(note, out bool valid))
                return valid;
            if (path.Contains(note))
                return Error(note, "Notebook Notes", $"Circular dependency: {string.Join(" -> ", path.Select(entry => entry.name).Append(note.name))}.");

            path.Add(note);
            valid = ValidateFields(note);
            foreach (var prerequisite in note.Prerequisites)
            {
                if (prerequisite == null || prerequisite == note || !Registered(notes, prerequisite, prerequisite.Id))
                    continue;
                if (!ValidateNote(prerequisite, path))
                    valid &= Error(note, "Notebook Notes", $"Prerequisite '{prerequisite.name}' has invalid requirements.");
            }
            path.RemoveAt(path.Count - 1);
            validNotes.Add(note, valid);
            return valid;
        }

        private bool ValidateFields(NotebookNote note)
        {
            bool valid = true;
            if (string.IsNullOrWhiteSpace(note.TopicId))
                valid &= Error(note, "Topic Id", "Assign a topic ID.");
            if (note.Text.IsEmpty)
                valid &= Error(note, "Text", "Assign a localized string.");

            bool hasRequirements = note.Discoveries.Length > 0 || note.Prerequisites.Length > 0;
            if (note.UnlockMode == NotebookUnlockMode.Direct)
                return (!hasRequirements
                    || Error(note, "Unlock Mode", "Direct notes must have empty requirement lists.")) && valid;
            if (note.UnlockMode != NotebookUnlockMode.Requirements)
                return Error(note, "Unlock Mode", "Unknown unlock mode.");
            if (!hasRequirements)
                return Error(note, "Requirements", "Assign at least one Discovery or Notebook Note.");

            valid &= ValidateGroup(note, "Discoveries", note.Discoveries, note.DiscoveryMode, note.DiscoveryMinimum,
                entry => Registered(discoveries, entry, entry.Id));
            valid &= ValidateGroup(note, "Notebook Notes", note.Prerequisites, note.NoteMode, note.NoteMinimum,
                entry => Registered(notes, entry, entry.Id));
            return valid;
        }

        private bool ValidateGroup<T>(NotebookNote note, string field, T[] entries, NotebookRequirementMode mode,
            int minimum, Func<T, bool> registered) where T : UnityEngine.Object
        {
            if (entries.Length == 0)
                return true;
            bool valid = true;
            var distinct = new HashSet<T>();
            for (int i = 0; i < entries.Length; i++)
            {
                T entry = entries[i];
                string item = $"{field} [{i}]";
                if (entry == null)
                    valid &= Error(note, item, "Missing reference.");
                else if (entry == (UnityEngine.Object)note)
                    valid &= Error(note, item, "A note cannot require itself.");
                else if (!registered(entry))
                    valid &= Error(note, item, $"'{entry.name}' is outside its catalog or has a conflicting ID.");
                else if (!distinct.Add(entry))
                    valid &= Error(note, item, $"Duplicate reference to '{entry.name}'.");
            }
            if (mode == NotebookRequirementMode.AtLeastN && (minimum < 1 || minimum > distinct.Count))
                valid &= Error(note, field, $"Minimum {minimum} must be between 1 and {distinct.Count} distinct valid references.");
            else if (mode != NotebookRequirementMode.All && mode != NotebookRequirementMode.AtLeastN)
                valid &= Error(note, field, "Unknown requirement mode.");
            return valid;
        }

        private bool Error(NotebookNote note, string field, string message)
        {
            reportError($"Notebook note '{note.name}' ({note.Id}), {field}: {message}");
            return false;
        }


        private static bool Registered<T>(Dictionary<string, T> catalog, T entry, string id) =>
            !string.IsNullOrWhiteSpace(id) && catalog.TryGetValue(id, out var registered)
            && EqualityComparer<T>.Default.Equals(registered, entry);

        private static Dictionary<string, T> Catalog<T>(T[] definitions, Func<T, string> id, Action<string> reportError)
            where T : UnityEngine.Object
        {
            var catalog = new Dictionary<string, T>(StringComparer.Ordinal);
            var duplicates = new HashSet<string>(StringComparer.Ordinal);
            foreach (var definition in definitions)
            {
                if (definition == null)
                    continue;
                string key = id(definition);
                if (string.IsNullOrWhiteSpace(key) || duplicates.Contains(key))
                {
                    reportError($"Empty or duplicate notebook ID '{key}' on {definition.name}.");
                    continue;
                }
                if (catalog.TryAdd(key, definition))
                    continue;
                catalog.Remove(key);
                duplicates.Add(key);
                reportError($"Duplicate notebook ID '{key}' on {definition.name}.");
            }
            return catalog;
        }
    }
}
