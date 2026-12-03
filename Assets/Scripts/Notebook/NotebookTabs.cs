using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Metroidbrainia
{
    [Serializable]
    public sealed class NotebookTabs
    {
        [SerializeField] private MapJournalState journal;
        [SerializeField] private Button tabButton;
        [SerializeField] private TMP_Text tabLabel;
        [SerializeField] private GameObject indexPage;
        [SerializeField] private TMP_Text indexTitle;
        [SerializeField] private NotebookTopicPage[] topics = new NotebookTopicPage[0];
        [SerializeField, Min(1f)] private float charactersPerSecond = 45f;

        private NotebookTopicPage selected;
        private NotebookState state;
        private Action unbindTab;
        private Action unbindIndex;
        private UnityAction showIndex;
        private bool dirty = true;

        public bool Available => journal != null && tabButton != null && indexPage != null;

        public void Initialize(UnityAction selectNotes, UnityAction openIndex)
        {
            if (!Available)
                return;
            state = journal.Notebook;
            showIndex = selectNotes;
            tabButton.onClick.AddListener(showIndex);
            unbindTab = NotebookTopicPage.BindString("notes.tab", value => tabLabel.text = value, tabLabel);
            unbindIndex = NotebookTopicPage.BindString("notes.index", value => indexTitle.text = value, indexTitle);
            foreach (var topic in topics)
                topic.Initialize(state, () => Select(topic), openIndex);
            state.Changed += OnChanged;
        }

        private void OnChanged() => dirty = true;

        public NotebookNote ConsumePending() => state?.ConsumePendingOpen();

        public void OpenContext(NotebookNote note)
        {
            if (note == null)
                return;
            foreach (var topic in topics)
            {
                if (topic.Id != note.TopicId || !topic.Ready)
                    continue;
                Select(topic, note);
                return;
            }
        }

        private void Select(NotebookTopicPage topic, NotebookNote focus = null)
        {
            selected?.Hide();
            selected = topic;
            indexPage.SetActive(false);
            selected.Show(focus);
        }

        public void ResetToIndex()
        {
            selected?.Hide();
            selected = null;
        }

        public void Apply(bool visible)
        {
            if (!Available)
                return;
            bool showIndexPage = visible && selected == null;
            if (showIndexPage)
                RefreshTopicsIfDirty();
            indexPage.SetActive(showIndexPage);
            foreach (var topic in topics)
                if (topic != selected || !visible)
                    topic.Hide();
        }

        public void Tick(float deltaTime, float scroll)
        {
            RefreshTopicsIfDirty();
            selected?.Tick(deltaTime, Mathf.Max(1f, charactersPerSecond), scroll);
        }

        private void RefreshTopicsIfDirty()
        {
            if (!dirty)
                return;
            dirty = false;
            foreach (var topic in topics)
                topic.Refresh();
        }

        public void SetInteractable(bool value)
        {
            if (tabButton != null)
                tabButton.interactable = value;
        }

        public bool IsInteractable => tabButton != null && tabButton.interactable;

        public void Dispose()
        {
            if (state == null)
                return;
            state.Changed -= OnChanged;
            if (tabButton != null)
                tabButton.onClick.RemoveListener(showIndex);
            unbindTab?.Invoke();
            unbindIndex?.Invoke();
            foreach (var topic in topics)
                topic.Dispose();
        }
    }
}
