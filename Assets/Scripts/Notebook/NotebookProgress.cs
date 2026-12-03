using System;
using System.Collections.Generic;

namespace Metroidbrainia
{
    [Serializable]
    public sealed class NotebookProgress
    {
        public List<NotebookNoteProgress> notes = new List<NotebookNoteProgress>();
        public string pendingOpenNoteId;
    }

    [Serializable]
    public sealed class NotebookNoteProgress
    {
        public string id;
        public bool read;
    }
}
