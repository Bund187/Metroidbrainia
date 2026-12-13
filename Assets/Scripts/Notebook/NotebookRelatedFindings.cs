using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace Metroidbrainia
{
    // Each disclosure owns its bindings and occupies space in the existing scroll layout.
    internal sealed class NotebookRelatedFindings
    {
        private readonly TMP_Text label;
        private readonly RectTransform panel;
        private readonly TMP_Text template;
        private readonly NotebookNote note;
        private readonly NotebookState state;
        private readonly Func<string, NotebookTopicPage> findTopic;
        private readonly Action layoutChanged;
        private readonly List<Action> unbind = new List<Action>();
        private readonly List<Source> sources = new List<Source>();
        private string caption;

        internal NotebookRelatedFindings(TMP_Text template, RectTransform content, NotebookNote note, NotebookState state,
            Func<string, NotebookTopicPage> findTopic, Action layoutChanged)
        {
            this.template = template;
            this.note = note;
            this.state = state;
            this.findTopic = findTopic;
            this.layoutChanged = layoutChanged;

            label = CreateLabel(content, "Related findings");
            label.raycastTarget = true;
            var button = label.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(Toggle);
            panel = (RectTransform)new GameObject("Related findings sources", typeof(RectTransform), typeof(VerticalLayoutGroup)).transform;
            panel.gameObject.layer = content.gameObject.layer;
            panel.SetParent(content, false);
            var layout = panel.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(36, 0, 0, 10);
            layout.spacing = 8;
            layout.childForceExpandHeight = false;
            panel.gameObject.SetActive(false);
            label.gameObject.SetActive(false);
            unbind.Add(NotebookTopicPage.BindString("notes.relatedNotes", value =>
            {
                caption = value;
                UpdateCaption();
            }, label));
        }

        internal void Refresh(HashSet<NotebookNote> struck)
        {
            bool visible = state.IsRead(note);
            if (label.gameObject.activeSelf != visible)
            {
                label.gameObject.SetActive(visible);
                layoutChanged();
            }
            if (!visible && panel.gameObject.activeSelf)
                Close();
            foreach (var source in sources)
                source.SetStruck(struck.Contains(source.Note));
        }

        internal void Close()
        {
            if (panel != null && panel.gameObject.activeSelf)
            {
                panel.gameObject.SetActive(false);
                UpdateCaption();
                layoutChanged();
            }
        }

        private void Toggle()
        {
            if (panel.gameObject.activeSelf)
                Close();
            else
            {
                AddSources();
                panel.gameObject.SetActive(true);
                UpdateCaption();
            }
            layoutChanged();
        }

        private void UpdateCaption()
        {
            if (label != null && panel != null)
                label.text = caption + (panel.gameObject.activeSelf ? "  [-]" : "  [+]");
        }

        private void AddSources()
        {
            if (sources.Count != 0)
                return;
            var struck = state.StruckNotes();
            foreach (var requirement in note.RequiredNotes)
            {
                var finding = requirement?.Note;
                if (finding == null)
                    continue;
                var source = new Source(CreateLabel(panel, "Related note"), finding);
                sources.Add(source);
                source.SetStruck(struck.Contains(finding));
                if (finding.TopicId != note.TopicId && findTopic(finding.TopicId) is NotebookTopicPage topic)
                {
                    void UpdateHeading()
                    {
                        source.SetHeading(topic.CurrentTitle);
                        layoutChanged();
                    }

                    topic.CurrentTitleChanged += UpdateHeading;
                    unbind.Add(() => topic.CurrentTitleChanged -= UpdateHeading);
                    UpdateHeading();
                }
                Bind(finding.Text, source.SetBody);
            }
        }

        private TMP_Text CreateLabel(RectTransform parent, string name)
        {
            var text = UnityEngine.Object.Instantiate(template, parent);
            text.name = name;
            text.text = string.Empty;
            text.richText = true;
            text.enableAutoSizing = false;
            text.fontSize = template.fontSize * 0.85f;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            text.gameObject.SetActive(true);
            return text;
        }

        private void Bind(LocalizedString value, Action<string> apply) =>
            unbind.Add(NotebookTopicPage.BindString(value, text =>
            {
                apply(text);
                layoutChanged();
            }));

        internal void Dispose()
        {
            foreach (var unsubscribe in unbind)
                unsubscribe?.Invoke();
        }

        private sealed class Source
        {
            private readonly TMP_Text text;
            private string body;
            private string heading;
            private bool struck;
            internal NotebookNote Note { get; }

            internal Source(TMP_Text text, NotebookNote note)
            {
                this.text = text;
                Note = note;
            }

            internal void SetBody(string value) { body = value; Render(); }
            internal void SetHeading(string value) { heading = value; Render(); }
            internal void SetStruck(bool value)
            {
                if (struck == value)
                    return;
                struck = value;
                Render();
            }

            private void Render()
            {
                if (text == null)
                    return;
                string content = struck ? $"<s>{body}</s>" : body;
                text.text = string.IsNullOrEmpty(heading) ? content : $"<size=85%><i>{heading}</i></size>\n{content}";
            }
        }
    }
}
