using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Metroidbrainia
{
    public enum MapTab
    {
        Map,
        Discoveries,
        Notes
    }

    // After PauseSystem resolves Escape/Start, before gameplay processes input.
    [DefaultExecutionOrder(-90)]
    [DisallowMultipleComponent]
    public sealed class MapScreenController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameObject mapRoot;
        [SerializeField] private GameObject mapPage;
        [SerializeField] private GameObject discoveryPage;
        [SerializeField] private Button mapTabButton;
        [SerializeField] private Button discoveryTabButton;
        [SerializeField] private RectTransform mapCursor;
        [SerializeField] private RectTransform cursorBounds;
        [SerializeField] private PauseMenuController pauseController;

        [SerializeField] private NotebookTabs notebook = new NotebookTabs();

        [Header("Cursor")]
        [SerializeField, Min(0f)] private float gamepadCursorSpeed = 900f;
        [SerializeField, Range(0f, 0.99f)] private float stickDeadzone = 0.15f;

        private InputActionMap mapActions;
        private InputAction toggleMap;
        private InputAction previousTab;
        private InputAction nextTab;
        private InputAction cursorMove;
        private InputAction submit;
        private InputAction scrollNotes;
        private readonly List<RaycastResult> submitHits = new List<RaycastResult>();
        private EventSystem submitEventSystem;
        private PointerEventData submitPointer;
        private readonly Vector3[] cursorCorners = new Vector3[4];
        private Vector2 cursorPosition;
        private Vector2 previousMousePosition;
        private Mouse trackedMouse;
        private bool cursorInitialized;
        private bool initialized;
        private GraphicRaycaster contentRaycaster;
        private bool raycasterWasEnabled;
        private bool mapTabWasInteractable;
        private bool discoveryTabWasInteractable;
        private bool notesTabWasInteractable;
        private MapJournalState journal;
        private GameObject mapNotification;
        private GameObject discoveryNotification;
        private GameObject notesNotification;

        public bool IsOpen { get; private set; }
        public bool IsContentInteractionBlocked { get; private set; }
        public MapTab CurrentTab { get; private set; } = MapTab.Map;
        public event Action MapClosed;

        private void Awake()
        {
            mapActions = new InputActionMap("Map");
            toggleMap = mapActions.AddAction("ToggleMap", InputActionType.Button);
            toggleMap.AddBinding("<Keyboard>/m");
            toggleMap.AddBinding("<Gamepad>/select");
            previousTab = mapActions.AddAction("PreviousTab", InputActionType.Button, "<Gamepad>/leftShoulder");
            nextTab = mapActions.AddAction("NextTab", InputActionType.Button, "<Gamepad>/rightShoulder");
            cursorMove = mapActions.AddAction("CursorMove", InputActionType.Value, "<Gamepad>/leftStick");
            scrollNotes = mapActions.AddAction("ScrollNotes", InputActionType.Value, "<Gamepad>/rightStick/y");
            submit = mapActions.AddAction("Submit", InputActionType.Button, "<Gamepad>/buttonSouth");
        }

        private void OnEnable()
        {
            mapActions.Enable();
        }

        private void Start()
        {
            Canvas canvas = mapRoot != null ? mapRoot.GetComponent<Canvas>() : null;
            if (mapRoot == null || mapPage == null || discoveryPage == null
                || mapTabButton == null || discoveryTabButton == null || mapCursor == null
                || cursorBounds == null || pauseController == null || canvas == null
                || canvas.renderMode != RenderMode.ScreenSpaceOverlay
                || mapRoot == gameObject || transform.IsChildOf(mapRoot.transform)
                || !mapCursor.IsChildOf(mapRoot.transform) || !cursorBounds.IsChildOf(mapRoot.transform))
            {
                Debug.LogError("Assign the Overlay Canvas Map, both pages/buttons, MapCursor, MapFrame and PauseSystem. Keep MapSystem outside Canvas Map.", this);
                enabled = false;
                return;
            }

            mapTabButton.onClick.AddListener(ShowMapTab);
            discoveryTabButton.onClick.AddListener(ShowDiscoveriesTab);
            contentRaycaster = canvas.GetComponent<GraphicRaycaster>();
            notebook.Initialize(SelectNotesTab, ShowNotesIndex, SetContentInteractionBlocked);
            journal = GetComponent<MapJournalState>();
            if (journal != null)
            {
                mapNotification = FindNotification(mapTabButton);
                discoveryNotification = FindNotification(discoveryTabButton);
                notesNotification = FindNotification(notebook.TabButton);
                journal.RoomStateChanged += RefreshMapNotification;
                journal.DiscoveryStateChanged += RefreshDiscoveryNotification;
                journal.Notebook.Changed += RefreshNotesNotification;
                RefreshNotifications();
            }
            initialized = true;
            ApplyTab();
            mapRoot.SetActive(false);
        }

        private static GameObject FindNotification(Button button)
        {
            if (button == null)
                return null;
            var child = button.transform.Find("NewNotification");
            if (child == null || !child.TryGetComponent<Image>(out var image))
                return null;
            image.raycastTarget = false;
            image.enabled = true;
            return child.gameObject;
        }

        private void RefreshNotifications()
        {
            if (journal == null)
                return;
            mapNotification?.SetActive(journal.HasPendingRooms);
            discoveryNotification?.SetActive(journal.HasPendingDiscoveries);
            RefreshNotesNotification();
        }

        private void RefreshMapNotification(MapRoomDefinition room, MapEntryState state) =>
            mapNotification?.SetActive(journal.HasPendingRooms);

        private void RefreshDiscoveryNotification(MapDiscoveryDefinition discovery, MapEntryState state) =>
            discoveryNotification?.SetActive(journal.HasPendingDiscoveries);

        private void RefreshNotesNotification() => notesNotification?.SetActive(journal.Notebook.HasUnreadNotes);

        private void Update()
        {
            if (!initialized)
                return;

            if (IsOpen && (pauseController == null || !pauseController.isActiveAndEnabled
                || mapRoot == null || mapCursor == null || cursorBounds == null))
            {
                CleanupWithoutResume();
                return;
            }

            if (IsOpen && !mapRoot.activeInHierarchy)
            {
                FinishClose();
                return;
            }

            if (!Application.isFocused)
                return;

            if (toggleMap.WasPressedThisFrame())
            {
                ToggleMap();
                return;
            }
            if (!IsOpen)
                return;

            if (!IsContentInteractionBlocked
                && (previousTab.WasPressedThisFrame() || nextTab.WasPressedThisFrame()))
            {
                int count = notebook.Available ? 3 : 2;
                int direction = nextTab.WasPressedThisFrame() ? 1 : -1;
                MapTab tab = (MapTab)(((int)CurrentTab + count + direction) % count);
                if (tab == MapTab.Notes)
                    SelectNotesTab();
                else
                    SetTab(tab);
            }

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 screenPosition = mouse.position.ReadValue();
                if (mouse == trackedMouse && (screenPosition - previousMousePosition).sqrMagnitude >= 0.25f
                    && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                        cursorBounds, screenPosition, null, out Vector2 localPosition))
                    cursorPosition = localPosition;
                previousMousePosition = screenPosition;
            }
            trackedMouse = mouse;

            Vector2 stick = cursorMove.ReadValue<Vector2>();
            if (stick.sqrMagnitude > stickDeadzone * stickDeadzone)
                cursorPosition += Vector2.ClampMagnitude(stick, 1f) * gamepadCursorSpeed * Time.unscaledDeltaTime;
        }

        private void LateUpdate()
        {
            if (!IsOpen || mapCursor == null || cursorBounds == null)
                return;

            bool wasBlocked = IsContentInteractionBlocked;
            if (CurrentTab == MapTab.Notes)
            {
                float scroll = !IsContentInteractionBlocked && Application.isFocused ? scrollNotes.ReadValue<float>() : 0f;
                notebook.Tick(Time.unscaledDeltaTime, Mathf.Abs(scroll) > stickDeadzone ? scroll : 0f);
            }

            ApplyCursorPosition();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = false;
            if (!wasBlocked && !IsContentInteractionBlocked && Application.isFocused && submit.WasPressedThisFrame())
                SubmitButtonUnderCursor();
        }

        private void SubmitButtonUnderCursor()
        {
            EventSystem currentEventSystem = EventSystem.current;
            if (currentEventSystem == null || mapRoot == null)
                return;

            if (submitPointer == null || submitEventSystem != currentEventSystem)
            {
                submitEventSystem = currentEventSystem;
                submitPointer = new PointerEventData(currentEventSystem);
            }

            submitPointer.Reset();
            submitPointer.position = RectTransformUtility.WorldToScreenPoint(null, mapCursor.position);
            submitHits.Clear();
            currentEventSystem.RaycastAll(submitPointer, submitHits);
            foreach (RaycastResult hit in submitHits)
            {
                if (!(hit.module is GraphicRaycaster) || hit.gameObject == null
                    || !hit.gameObject.transform.IsChildOf(mapRoot.transform))
                    continue;

                Button button = hit.gameObject.GetComponentInParent<Button>();
                if (button == null || !button.IsActive() || !button.IsInteractable())
                    continue;

                button.onClick.Invoke();
                break;
            }
            submitHits.Clear();
        }

        public void ToggleMap()
        {
            if (!initialized || !isActiveAndEnabled)
                return;
            if (IsOpen)
                CloseMap();
            else
                OpenMap();
        }

        public void OpenMap()
        {
            if (!initialized || !isActiveAndEnabled || IsOpen || mapRoot == null || mapCursor == null
                || cursorBounds == null || pauseController == null
                || !pauseController.TryBeginMap(this))
                return;

            IsOpen = true;
            CurrentTab = MapTab.Map;
            RefreshNotifications();
            ApplyTab();
            mapRoot.SetActive(true);
            Canvas.ForceUpdateCanvases();
            if (!cursorInitialized)
            {
                cursorPosition = cursorBounds.rect.center;
                cursorInitialized = true;
            }
            trackedMouse = Mouse.current;
            if (trackedMouse != null)
                previousMousePosition = trackedMouse.position.ReadValue();
            ApplyCursorPosition();
        }

        public void CloseMap()
        {
            if (!IsOpen || IsContentInteractionBlocked)
                return;
            FinishClose();
        }

        private void FinishClose()
        {
            IsOpen = false;
            notebook.ResetToIndex();
            MapClosed?.Invoke();
            if (mapRoot != null)
                mapRoot.SetActive(false);
            SetContentInteractionBlocked(false);
            if (pauseController != null)
                pauseController.EndMap(this);
        }

        public void SetContentInteractionBlocked(bool blocked)
        {
            if (IsContentInteractionBlocked == blocked)
                return;

            IsContentInteractionBlocked = blocked;
            if (blocked)
            {
                EventSystem.current?.SetSelectedGameObject(null);
                mapTabWasInteractable = mapTabButton != null && mapTabButton.interactable;
                discoveryTabWasInteractable = discoveryTabButton != null && discoveryTabButton.interactable;
                notesTabWasInteractable = notebook.IsInteractable;
                raycasterWasEnabled = contentRaycaster != null && contentRaycaster.enabled;
            }
            if (mapTabButton != null)
                mapTabButton.interactable = !blocked && mapTabWasInteractable;
            if (discoveryTabButton != null)
                discoveryTabButton.interactable = !blocked && discoveryTabWasInteractable;
            notebook.SetInteractable(!blocked && notesTabWasInteractable);
            if (contentRaycaster != null)
                contentRaycaster.enabled = !blocked && raycasterWasEnabled;
        }

        public void ShowMapTab()
        {
            SetTab(MapTab.Map);
        }

        public void ShowDiscoveriesTab()
        {
            SetTab(MapTab.Discoveries);
        }

        internal NotebookTopicPage TopicFor(NotebookNote note) => notebook.TopicFor(note);

        internal void ShowNote(NotebookNote note)
        {
            if (!IsOpen || IsContentInteractionBlocked || !notebook.Available || journal == null
                || note == null || !journal.Notebook.IsUnlocked(note) || notebook.TopicFor(note) == null)
                return;
            SetTab(MapTab.Notes);
            notebook.OpenContext(note);
        }

        private void SelectNotesTab()
        {
            if (!IsOpen || IsContentInteractionBlocked || !notebook.Available)
                return;
            notebook.ClearPendingOpen();
            ShowNotesIndex();
        }

        private void ShowNotesIndex()
        {
            if (!IsOpen || IsContentInteractionBlocked || !notebook.Available)
                return;
            notebook.ResetToIndex();
            SetTab(MapTab.Notes);
        }

        private void SetTab(MapTab tab)
        {
            if (!IsOpen || IsContentInteractionBlocked)
                return;
            if (tab != MapTab.Notes)
                notebook.ResetToIndex();
            CurrentTab = tab;
            ApplyTab();
        }

        private void ApplyTab()
        {
            if (mapPage != null)
                mapPage.SetActive(CurrentTab == MapTab.Map);
            if (discoveryPage != null)
                discoveryPage.SetActive(CurrentTab == MapTab.Discoveries);
            notebook.Apply(CurrentTab == MapTab.Notes);
        }

        private void ApplyCursorPosition()
        {
            // Work in MapFrame units, then convert back to the cursor's actual parent space.
            float localZ = cursorBounds.InverseTransformPoint(mapCursor.position).z;
            mapCursor.position = cursorBounds.TransformPoint(new Vector3(cursorPosition.x, cursorPosition.y, localZ));
            mapCursor.GetWorldCorners(cursorCorners);
            Vector2 minOffset = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 maxOffset = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            for (int i = 0; i < cursorCorners.Length; i++)
            {
                Vector2 offset = (Vector2)cursorBounds.InverseTransformPoint(cursorCorners[i]) - cursorPosition;
                minOffset = Vector2.Min(minOffset, offset);
                maxOffset = Vector2.Max(maxOffset, offset);
            }

            Rect bounds = cursorBounds.rect;
            float minX = bounds.xMin - minOffset.x;
            float maxX = bounds.xMax - maxOffset.x;
            float minY = bounds.yMin - minOffset.y;
            float maxY = bounds.yMax - maxOffset.y;
            cursorPosition.x = minX <= maxX ? Mathf.Clamp(cursorPosition.x, minX, maxX) : bounds.center.x;
            cursorPosition.y = minY <= maxY ? Mathf.Clamp(cursorPosition.y, minY, maxY) : bounds.center.y;
            mapCursor.position = cursorBounds.TransformPoint(new Vector3(cursorPosition.x, cursorPosition.y, localZ));
        }

        private void CleanupWithoutResume()
        {
            if (!IsOpen)
                return;

            IsOpen = false;
            notebook.ResetToIndex();
            MapClosed?.Invoke();
            if (mapRoot != null)
                mapRoot.SetActive(false);
            SetContentInteractionBlocked(false);
            if (pauseController != null)
                pauseController.AbandonMap(this);
        }

        private void OnDisable()
        {
            mapActions?.Disable();
            CleanupWithoutResume();
        }

        private void OnDestroy()
        {
            if (journal != null)
            {
                journal.RoomStateChanged -= RefreshMapNotification;
                journal.DiscoveryStateChanged -= RefreshDiscoveryNotification;
                journal.Notebook.Changed -= RefreshNotesNotification;
            }
            if (mapTabButton != null)
                mapTabButton.onClick.RemoveListener(ShowMapTab);
            if (discoveryTabButton != null)
                discoveryTabButton.onClick.RemoveListener(ShowDiscoveriesTab);
            notebook.Dispose();
            mapActions?.Dispose();
        }
    }
}
