using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace Metroidbrainia
{
    [Serializable]
    public sealed class NotebookTopicPage
    {
        [SerializeField] private string id;
        [SerializeField] private string initialTitleKey;
        [SerializeField] private bool allowTitleChange = true;
        [SerializeField] private GameObject page;
        [SerializeField] private Button indexButton;
        [SerializeField] private TMP_Text indexLabel;
        [SerializeField] private Button returnButton;
        [SerializeField] private TMP_Text returnLabel;
        [SerializeField] private TMP_Text title;
        [SerializeField] private RectTransform content;
        [SerializeField] private TMP_Text template;

        private readonly List<Row> rows = new List<Row>();
        private NotebookState state;
        private ScrollRect scroll;
        private Row writing;
        private NotebookNote focus;
        private float reveal;
        private bool layoutDirty;
        private string currentTitle;
        private string initialTitle;
        private bool showPreviousTitle = true;
        private int unreadCount;
        private LocalizedString titleOverride;
        private bool titleBound;
        private Action unbindTitle;
        private Action unbindInitialTitle;
        private Action unbindReturn;
        private UnityAction open;
        private UnityAction back;
        private Action<NotebookNote> beginDeductionTransition;
        private Func<string, NotebookTopicPage> findTopic;

        public string Id => id;
        public bool Ready => state != null;
        internal string CurrentTitle => currentTitle;
        internal event Action CurrentTitleChanged;
        internal bool HasRenamedTitle => titleOverride != null;
        internal bool IsVisible => page != null && page.activeInHierarchy;
        internal bool IsWaitingForFocus => focus != null;

        public void Initialize(NotebookState notebook, UnityAction openTopic, UnityAction showIndex,
            Action<NotebookNote> beginDeductionTransition, Func<string, NotebookTopicPage> findTopic)
        {
            if (page == null || indexButton == null || returnButton == null || content == null || template == null
                || string.IsNullOrWhiteSpace(id))
            {
                Debug.LogError($"Incomplete notebook topic '{id}'. Check the page, buttons, content and note template.", page);
                return;
            }

            state = notebook;
            this.beginDeductionTransition = beginDeductionTransition;
            this.findTopic = findTopic;
            open = openTopic;
            back = showIndex;
            indexButton.onClick.AddListener(open);
            returnButton.onClick.AddListener(back);
            unbindReturn = BindString("notes.return", value => returnLabel.text = value, returnLabel);
            currentTitle = title != null ? title.text : indexLabel != null ? indexLabel.text : string.Empty;
            initialTitle = currentTitle;
            FitSingleLine(title);
            FitSingleLine(indexLabel);
            unbindInitialTitle = BindString(initialTitleKey, value =>
            {
                initialTitle = value;
                if (!HasRenamedTitle)
                    SetCurrentTitle(value);
                UpdateLabels();
            }, title != null ? title : indexLabel);
            BuildScrollView();
            Refresh();
            Hide();
        }

        private void BuildScrollView()
        {
            var parent = (RectTransform)content.parent;
            var viewport = (RectTransform)new GameObject("Notes viewport", typeof(RectTransform), typeof(Image),
                typeof(RectMask2D), typeof(ScrollRect)).transform;
            viewport.gameObject.layer = content.gameObject.layer;
            viewport.SetParent(parent, false);
            viewport.SetSiblingIndex(content.GetSiblingIndex());
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            // Keep the text between the existing heading and the return button.
            float left = content.anchoredPosition.x - content.sizeDelta.x * content.pivot.x;
            float top = -content.anchoredPosition.y - content.sizeDelta.y * (1f - content.pivot.y);
            viewport.offsetMin = new Vector2(left, 140f);
            viewport.offsetMax = new Vector2(-left, -top);
            viewport.GetComponent<Image>().color = Color.clear;

            foreach (Transform placeholder in content)
                placeholder.gameObject.SetActive(false);
            content.SetParent(viewport, false);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;

            var layout = content.GetComponent<VerticalLayoutGroup>();
            if (layout == null)
                layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll = viewport.GetComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 55f;
        }

        internal void HoldPosition()
        {
            scroll.StopMovement();
            scroll.enabled = false;
        }

        internal void ReleasePosition() => scroll.enabled = true;

        internal void Focus(NotebookNote target)
        {
            focus = target;
            Refresh();
            scroll.StopMovement();
        }

        public void Show(NotebookNote target)
        {
            page.SetActive(true);
            Focus(target);
            scroll.verticalNormalizedPosition = 1f;
        }

        public void Hide()
        {
            if (scroll != null)
                ReleasePosition();
            if (writing?.Text != null)
                writing.Text.maxVisibleCharacters = 0;
            writing = null;
            reveal = 0f;
            focus = null;
            foreach (var row in rows)
                row.Related?.Close();
            if (page != null)
                page.SetActive(false);
        }

        private LocalizedString ReplacementTitle(NotebookNote[] notes) => allowTitleChange
            ? notes.LastOrDefault(note => note.UnlockMode == NotebookUnlockMode.Automatic && !note.NewTopicTitle.IsEmpty)?.NewTopicTitle : null;

        internal LocalizedString GetNoteTitle(NotebookNote note, out int number)
        {
            var notes = state.NotesInOrder().Where(entry => entry.TopicId == id).ToArray();
            number = Array.IndexOf(notes, note) + 1;
            return ReplacementTitle(notes) ?? new LocalizedString("NotebookUI", initialTitleKey);
        }

        public void Refresh()
        {
            if (!Ready)
                return;
            var notes = state.NotesInOrder().Where(note => note.TopicId == id).ToArray();
            unreadCount = notes.Count(note => !state.IsRead(note));
            UpdateTitleBinding(ReplacementTitle(notes));
            UpdateLabels();
            bool hasNotes = notes.Length > 0;
            if (indexButton.gameObject.activeSelf != hasNotes)
                indexButton.gameObject.SetActive(hasNotes);
            if (!page.activeInHierarchy)
                return;

            var struck = state.StruckNotes();
            foreach (var note in notes.Skip(rows.Count))
                AddRow(note);
            foreach (var row in rows)
            {
                row.Text.fontStyle = struck.Contains(row.Note) ? template.fontStyle | FontStyles.Strikethrough : template.fontStyle;
                row.Related?.Refresh(struck);
            }
        }

        private void AddRow(NotebookNote note)
        {
            TMP_Text text = UnityEngine.Object.Instantiate(template, content);
            text.name = note.Id;
            text.text = string.Empty;
            text.raycastTarget = true;
            text.enableAutoSizing = false;
            text.maxVisibleCharacters = state.IsRead(note) ? int.MaxValue : 0;
            text.gameObject.SetActive(true);
            var sizing = text.gameObject.AddComponent<LayoutElement>();
            sizing.minHeight = text.fontSize;

            var row = new Row { Note = note, Text = text };
            rows.Add(row);
            if (note.UnlockMode == NotebookUnlockMode.Automatic)
                row.Related = new NotebookRelatedFindings(template, content, note, state,
                    findTopic, () => layoutDirty = true);
            var button = text.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() =>
            {
                if (writing == row)
                    Complete(row);
            });

            row.Unbind = BindString(note.Text, value =>
            {
                text.text = value;
                row.Ready = true;
                row.NeedsMesh = true;
                layoutDirty = true;
            });
        }

        public void Tick(float deltaTime, float speed, float scrollInput)
        {
            if (!Ready || !page.activeInHierarchy)
                return;

            if (layoutDirty)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(content);
                layoutDirty = false;
            }

            if (focus != null)
            {
                var target = rows.Find(row => row.Note == focus);
                if (target == null || !target.Ready)
                    return;
                float range = content.rect.height - scroll.viewport.rect.height;
                if (range > 0f)
                    scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(-target.Text.rectTransform.offsetMax.y / range);
                focus = null;
                if (!state.IsRead(target.Note))
                {
                    writing = target;
                    reveal = 0f;
                }
                scrollInput = 0f;
            }

            float scrollRange = content.rect.height - scroll.viewport.rect.height;
            if (scrollInput != 0f && scrollRange > 0f)
            {
                scroll.StopMovement();
                scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition
                    + scrollInput * 700f * deltaTime / scrollRange);
            }

            if (writing != null && !Visible(writing))
            {
                writing.Text.maxVisibleCharacters = 0;
                writing = null;
            }
            if (writing == null)
            {
                writing = rows.Find(row => row.Ready && !state.IsRead(row.Note) && Visible(row));
                reveal = 0f;
            }
            if (writing == null)
                return;

            if (writing.NeedsMesh)
            {
                writing.Text.ForceMeshUpdate();
                writing.NeedsMesh = false;
            }

            reveal += speed * deltaTime;
            writing.Text.maxVisibleCharacters = Mathf.FloorToInt(reveal);
            if (reveal >= writing.Text.textInfo.characterCount)
                Complete(writing);
        }

        private bool Visible(Row row)
        {
            if (!row.Text.gameObject.activeInHierarchy)
                return false;
            var rect = row.Text.rectTransform;
            var viewport = scroll.viewport;
            float top = viewport.InverseTransformPoint(rect.TransformPoint(new Vector3(0f, rect.rect.yMax))).y;
            float bottom = viewport.InverseTransformPoint(rect.TransformPoint(new Vector3(0f, rect.rect.yMin))).y;
            return top > viewport.rect.yMin && bottom < viewport.rect.yMax;
        }

        private void Complete(Row row)
        {
            row.Text.maxVisibleCharacters = int.MaxValue;
            writing = null;
            var deduction = state.MarkRead(row.Note);
            if (deduction != null)
                beginDeductionTransition(deduction);
        }

        private void UpdateTitleBinding(LocalizedString replacement)
        {
            if (titleBound && ReferenceEquals(titleOverride, replacement))
                return;
            unbindTitle?.Invoke();
            titleBound = true;
            titleOverride = replacement;
            SetCurrentTitle(initialTitle);
            unbindTitle = replacement == null ? null : BindString(replacement, value =>
            {
                SetCurrentTitle(value);
                UpdateLabels();
            });
        }

        private void SetCurrentTitle(string value)
        {
            if (currentTitle == value)
                return;
            currentTitle = value;
            CurrentTitleChanged?.Invoke();
        }

        internal void ShowPreviousTitle(bool show)
        {
            showPreviousTitle = show;
            UpdateLabels();
        }

        private void UpdateLabels()
        {
            string display = showPreviousTitle && HasRenamedTitle && initialTitle != currentTitle
                ? $"<s>{initialTitle}</s>  {currentTitle}" : currentTitle;
            if (title != null)
                title.text = display;
            if (indexLabel != null)
                indexLabel.text = unreadCount > 0 ? $"{display}   +{unreadCount}" : display;
        }

        internal static void FitSingleLine(TMP_Text label)
        {
            if (label == null)
                return;
            label.richText = true;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.fontSizeMax = label.fontSize;
            label.fontSizeMin = Mathf.Min(18f, label.fontSize);
            label.overflowMode = TextOverflowModes.Ellipsis;
        }

        public void Dispose()
        {
            if (!Ready)
                return;
            if (indexButton != null)
                indexButton.onClick.RemoveListener(open);
            if (returnButton != null)
                returnButton.onClick.RemoveListener(back);
            unbindTitle?.Invoke();
            unbindInitialTitle?.Invoke();
            unbindReturn?.Invoke();
            foreach (var row in rows)
            {
                row.Unbind?.Invoke();
                row.Related?.Dispose();
            }
        }

        internal static Action BindString(string key, Action<string> apply, TMP_Text target) =>
            target != null ? BindString(new LocalizedString("NotebookUI", key), apply) : null;

        internal static Action BindString(LocalizedString source, Action<string> apply)
        {
            if (source.IsEmpty)
                return null;
            LocalizedString.ChangeHandler handler = value => apply(value);
            source.StringChanged += handler;
            return () => source.StringChanged -= handler;
        }

        private sealed class Row
        {
            public NotebookNote Note;
            public TMP_Text Text;
            public Action Unbind;
            public bool Ready;
            public bool NeedsMesh;
            public NotebookRelatedFindings Related;
        }
    }
}
