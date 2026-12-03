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
        private TMP_Text condensedLabel;
        private Action unbindCondensed;
        private bool showCondensed;
        private Row writing;
        private NotebookNote focus;
        private float reveal;
        private bool layoutDirty;
        private string currentTitle;
        private bool unread;
        private LocalizedString titleOverride;
        private bool titleBound;
        private Action unbindTitle;
        private Action unbindReturn;
        private UnityAction open;
        private UnityAction back;

        public string Id => id;
        public bool Ready => state != null;

        public void Initialize(NotebookState notebook, UnityAction openTopic, UnityAction showIndex)
        {
            if (page == null || indexButton == null || returnButton == null || content == null || template == null
                || string.IsNullOrWhiteSpace(id))
            {
                Debug.LogError($"Incomplete notebook topic '{id}'. Check the page, buttons, content and note template.", page);
                return;
            }

            state = notebook;
            open = openTopic;
            back = showIndex;
            indexButton.onClick.AddListener(open);
            returnButton.onClick.AddListener(back);
            unbindReturn = BindString("notes.return", value => returnLabel.text = value, returnLabel);
            currentTitle = title != null ? title.text : indexLabel != null ? indexLabel.text : string.Empty;
            BuildScrollView();
            BuildCondensedToggle();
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

        private void BuildCondensedToggle()
        {
            if (returnLabel == null || returnLabel.gameObject != returnButton.gameObject)
                return;
            condensedLabel = UnityEngine.Object.Instantiate(returnLabel, returnLabel.transform.parent);
            condensedLabel.name = "Toggle condensed observations";
            RectTransform rect = condensedLabel.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(0f, returnLabel.rectTransform.pivot.y);
            rect.anchoredPosition = new Vector2(50f, returnLabel.rectTransform.anchoredPosition.y);
            rect.sizeDelta = new Vector2(500f, returnLabel.rectTransform.rect.height);
            condensedLabel.alignment = TextAlignmentOptions.Left;
            Button button = condensedLabel.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(() =>
            {
                showCondensed = !showCondensed;
                UpdateCondensedLabel();
                Refresh();
            });
            condensedLabel.gameObject.SetActive(false);
            UpdateCondensedLabel();
        }

        private void UpdateCondensedLabel()
        {
            unbindCondensed?.Invoke();
            unbindCondensed = BindString(showCondensed ? "notes.hideOriginals" : "notes.showOriginals",
                value => condensedLabel.text = value, condensedLabel);
        }

        public void Show(NotebookNote target)
        {
            page.SetActive(true);
            focus = target;
            Refresh();
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1f;
        }

        public void Hide()
        {
            if (writing != null)
                writing.Text.maxVisibleCharacters = 0;
            writing = null;
            reveal = 0f;
            focus = null;
            if (page != null)
                page.SetActive(false);
        }

        public void Refresh()
        {
            if (!Ready)
                return;
            var notes = state.NotesInOrder().Where(note => note.TopicId == id).ToArray();
            unread = notes.Any(note => !state.IsRead(note));
            var overrideTitle = notes.LastOrDefault(note => !note.NewTopicTitle.IsEmpty)?.NewTopicTitle;
            UpdateTitleBinding(overrideTitle);
            UpdateLabels();
            bool hasNotes = notes.Length > 0;
            if (indexButton.gameObject.activeSelf != hasNotes)
                indexButton.gameObject.SetActive(hasNotes);
            if (!page.activeInHierarchy)
                return;

            var struck = new HashSet<NotebookNote>();
            var condensed = new HashSet<NotebookNote>();
            foreach (var note in state.NotesInOrder())
            {
                struck.UnionWith(note.StrikeThrough.Where(original => original != note));
                condensed.UnionWith(note.Condense.Where(original => original != note));
            }

            if (condensedLabel != null)
            {
                if (focus != null && condensed.Contains(focus) && !showCondensed)
                {
                    showCondensed = true;
                    UpdateCondensedLabel();
                }
                condensedLabel.gameObject.SetActive(notes.Any(condensed.Contains));
            }

            foreach (var note in notes.Skip(rows.Count))
                AddRow(note);
            foreach (var row in rows)
            {
                row.Text.fontStyle = struck.Contains(row.Note) ? template.fontStyle | FontStyles.Strikethrough : template.fontStyle;
                bool visible = condensedLabel == null || showCondensed || !condensed.Contains(row.Note);
                if (row.Text.gameObject.activeSelf != visible)
                {
                    row.Text.gameObject.SetActive(visible);
                    layoutDirty = true;
                }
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

            if (focus != null && rows.All(row => row.Ready))
            {
                var target = rows.Find(row => row.Note == focus);
                float range = content.rect.height - scroll.viewport.rect.height;
                if (target != null && range > 0f)
                    scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(-target.Text.rectTransform.offsetMax.y / range);
                focus = null;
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
            state.MarkRead(row.Note);
        }

        private void UpdateTitleBinding(LocalizedString replacement)
        {
            if (titleBound && ReferenceEquals(titleOverride, replacement))
                return;
            unbindTitle?.Invoke();
            titleBound = true;
            titleOverride = replacement;
            unbindTitle = BindString(replacement ?? new LocalizedString("UI", initialTitleKey), value =>
            {
                currentTitle = value;
                UpdateLabels();
            });
        }

        private void UpdateLabels()
        {
            if (title != null)
                title.text = currentTitle;
            if (indexLabel != null)
                indexLabel.text = unread ? currentTitle + " *" : currentTitle;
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
            unbindReturn?.Invoke();
            unbindCondensed?.Invoke();
            foreach (var row in rows)
                row.Unbind?.Invoke();
        }

        internal static Action BindString(string key, Action<string> apply, TMP_Text target) =>
            target != null ? BindString(new LocalizedString("UI", key), apply) : null;

        private static Action BindString(LocalizedString source, Action<string> apply)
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
        }
    }
}
