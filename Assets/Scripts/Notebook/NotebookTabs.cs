using System;
using System.Linq;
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

        [SerializeField, Min(0f)] private float deductionTransitionDelay = 1f;

        private NotebookTopicPage selected;
        private NotebookNote transitionNote;
        private float transitionAt;
        private int transitionFrame;
        private bool movingToDeduction;
        private Action<bool> blockInteraction;
        private NotebookState state;
        private Action unbindTab;
        private Action unbindIndex;
        private Action unbindOldTitles;
        private TMP_Text titleToggle;
        private bool showPreviousTitles = true;
        private UnityAction showIndex;
        private bool dirty = true;

        public bool Available => journal != null && tabButton != null && indexPage != null;

        public void Initialize(UnityAction selectNotes, UnityAction openIndex, Action<bool> blockInteraction)
        {
            if (!Available)
                return;
            state = journal.Notebook;
            this.blockInteraction = blockInteraction;
            showIndex = selectNotes;
            tabButton.onClick.AddListener(showIndex);
            unbindTab = NotebookTopicPage.BindString("notes.tab", value => tabLabel.text = value, tabLabel);
            unbindIndex = NotebookTopicPage.BindString("notes.index", value => indexTitle.text = value, indexTitle);
            BuildTitleToggle();
            foreach (var topic in topics)
                topic.Initialize(state, () =>
                {
                    if (transitionNote == null)
                        Select(topic);
                }, openIndex, BeginDeductionTransition, id => topics.FirstOrDefault(topic => topic.Id == id));
            state.Changed += OnChanged;
        }

        private void BuildTitleToggle()
        {
            if (indexTitle == null)
                return;
            titleToggle = UnityEngine.Object.Instantiate(indexTitle, indexTitle.transform.parent);
            titleToggle.name = "Toggle previous topic titles";
            var rect = titleToggle.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(50f, 100f);
            rect.sizeDelta = new Vector2(700f, 50f);
            titleToggle.alignment = TextAlignmentOptions.Left;
            titleToggle.raycastTarget = true;
            NotebookTopicPage.FitSingleLine(titleToggle);
            var button = titleToggle.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() =>
            {
                showPreviousTitles = !showPreviousTitles;
                foreach (var topic in topics)
                    topic.ShowPreviousTitle(showPreviousTitles);
                BindTitleToggle();
            });
            titleToggle.gameObject.SetActive(false);
            BindTitleToggle();
        }

        private void BindTitleToggle()
        {
            unbindOldTitles?.Invoke();
            unbindOldTitles = NotebookTopicPage.BindString(showPreviousTitles ? "notes.hideOldTitles" : "notes.showOldTitles",
                value => titleToggle.text = value, titleToggle);
        }

        private void OnChanged() => dirty = true;

        internal Button TabButton => tabButton;
        public NotebookNote PendingOpen => state?.PendingOpen;
        internal NotebookTopicPage TopicFor(NotebookNote note) =>
            topics.FirstOrDefault(topic => topic.Ready && topic.Id == note.TopicId);
        public void ClearPendingOpen() => state?.ClearPendingOpen();

        public void OpenContext(NotebookNote note)
        {
            if (note == null)
                return;
            var topic = TopicFor(note);
            if (topic != null)
                Select(topic, note);
        }

        private void Select(NotebookTopicPage topic, NotebookNote focus = null)
        {
            if (topic == selected)
            {
                selected.Focus(focus);
                return;
            }
            selected?.Hide();
            selected = topic;
            indexPage.SetActive(false);
            selected.Show(focus);
        }

        public void ResetToIndex()
        {
            EndDeductionTransition();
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

        private void BeginDeductionTransition(NotebookNote note)
        {
            if (transitionNote != null || selected?.IsVisible != true
                || !topics.Any(topic => topic.Ready && topic.Id == note.TopicId))
                return;

            transitionNote = note;
            transitionAt = Time.unscaledTime + Mathf.Max(0f, deductionTransitionDelay);
            transitionFrame = Time.frameCount;
            selected.HoldPosition();
            blockInteraction(true);
        }

        private void EndDeductionTransition()
        {
            if (transitionNote == null)
                return;
            transitionNote = null;
            movingToDeduction = false;
            blockInteraction(false);
        }

        public void Tick(float deltaTime, float scroll)
        {
            if (transitionNote != null)
            {
                if (selected?.IsVisible != true)
                {
                    ResetToIndex();
                    Apply(true);
                    return;
                }
                // Keep the completed row and its layout in place until the delay expires.
                if (Time.frameCount == transitionFrame || Time.unscaledTime < transitionAt)
                    return;
                if (!movingToDeduction)
                {
                    movingToDeduction = true;
                    selected.ReleasePosition();
                    OpenContext(transitionNote);
                }
                selected.Tick(deltaTime, Mathf.Max(1f, charactersPerSecond), 0f);
                if (!selected.IsWaitingForFocus)
                    EndDeductionTransition();
                return;
            }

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
            if (titleToggle != null)
                titleToggle.gameObject.SetActive(topics.Any(topic => topic.HasRenamedTitle));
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
            EndDeductionTransition();
            if (tabButton != null)
                tabButton.onClick.RemoveListener(showIndex);
            unbindTab?.Invoke();
            unbindIndex?.Invoke();
            unbindOldTitles?.Invoke();
            foreach (var topic in topics)
                topic.Dispose();
        }
    }
}
