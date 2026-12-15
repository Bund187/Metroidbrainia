using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;

namespace Metroidbrainia.Hand3DExperiment
{
    [DefaultExecutionOrder(-40)]
    [DisallowMultipleComponent]
    public sealed class Hand3DOKView : MonoBehaviour, IHand3DInteractionSession
    {
        [SerializeField] private Camera worldCamera;
        [SerializeField] private CinemachineCamera viewCamera;
        [SerializeField] private FlexedFingers okCombination = (FlexedFingers)3;
        [Tooltip("Position of the OK opening in ArmCamera local space, in metres.")]
        [SerializeField] private Vector3 openingPosition = new Vector3(0f, 0f, .5f);
        [Tooltip("Calibrate the centre of the opening in the wrist's local coordinates.")]
        [SerializeField] private Vector3 openingOffsetInHand = new Vector3(0f, .045f, .015f);
        [SerializeField] private Vector3 cameraEulerOffset;
        [SerializeField] private Vector3 forearmEulerOffset;
        [SerializeField] private Vector3 wristEulerOffset;
        [SerializeField, Min(.1f)] private float presentationScale = 1.5f;
        [SerializeField, Range(5f, 120f)] private float targetFieldOfView = 30f;
        [SerializeField, Min(.01f)] private float entryDuration = .4f;
        [SerializeField, Min(.01f)] private float exitDuration = .3f;
        [Tooltip("Blend between linear timing (0) and SmoothStep (1).")]
        [SerializeField, Range(0f, 1f)] private float smoothing = 1f;

        [Tooltip("Optional child of the wrist marking the actual centre of the OK opening.")]
        [SerializeField] private Transform okOpeningAnchor;
        [SerializeField] private RawImage armDisplay;
        [SerializeField] private bool showCalibrationMarkers;
        private RawImage worldDisplay;

        public Transform OpeningAnchor => okOpeningAnchor;
        public Transform CalibrationHand { get { ResolveRig(); return movement != null ? movement.Hand : null; } }
        private bool ValidAnchor => okOpeningAnchor != null && movement != null && movement.Hand != null
            && okOpeningAnchor.IsChildOf(movement.Hand) && okOpeningAnchor.gameObject.scene == gameObject.scene;
        private Vector3 OpeningWorld => ValidAnchor ? okOpeningAnchor.position : movement.Hand.TransformPoint(openingOffsetInHand);

        public bool TryGetCalibrationProjection(out Vector2 opening, out Vector2 center, out string reason)
        {
            opening = default;
            if (!TryCalibrationContext(out center, out reason)) return false;
            return Hand3DScreenProjection.TryWorldToScreen(movement.ArmCamera, armDisplay, OpeningWorld, out opening, out reason);
        }

        private bool TryCalibrationContext(out Vector2 center, out string reason)
        {
            center = default; reason = null;
            ResolveRig();
            if (!ExperimentScope.IsAllowed(this)) { reason = "Calibration is restricted to the two Hand3D scenes."; return false; }
            if (movement == null || movement.ArmCamera == null || worldCamera == null)
            { reason = "ArmCamera and world camera must be ready."; return false; }
            if (okOpeningAnchor != null && !ValidAnchor)
            { reason = "OKOpeningAnchor must be a child of this rig's wrist."; return false; }
            if (armDisplay == null) armDisplay = Hand3DScreenProjection.FindDisplay(movement.ArmCamera);
            center = worldCamera.pixelRect.center;
            if (worldCamera.targetTexture != null)
            {
                if (worldDisplay == null) worldDisplay = Hand3DScreenProjection.FindDisplay(worldCamera);
                if (worldDisplay == null || worldDisplay.canvas == null)
                { reason = "World RenderTexture needs its visible RawImage."; return false; }
                var canvas = worldDisplay.canvas.rootCanvas;
                center = RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera,
                    worldDisplay.rectTransform.TransformPoint(worldDisplay.rectTransform.rect.center));
            }
            return true;
        }

        public bool TryAlignOpeningToScreenCenter(out string reason)
        {
            if (!active || exiting || weight < 1f)
            { reason = "Wait until OK View has finished entering."; return false; }
            // An opening outside the image can still be translated into its centre.
            if (!TryCalibrationContext(out Vector2 center, out reason)) return false;
            var camera = movement.ArmCamera;
            Vector3 opening = OpeningWorld;
            float depth = camera.WorldToViewportPoint(opening).z;
            if (!Hand3DScreenProjection.TryScreenToWorld(camera, armDisplay, center, depth, out Vector3 destination, out reason)
                || !Hand3DScreenProjection.TryWorldToScreen(camera, armDisplay, destination, out Vector2 projected, out reason)) return false;
            if (Vector2.Distance(projected, center) > .1f)
            { reason = "The display cannot represent the requested screen centre."; return false; }
            openingPosition = camera.transform.InverseTransformPoint(destination);
            transform.position += destination - opening;
            reason = null;
            return true;
        }

        private void OnGUI()
        {
            if (!Application.isPlaying || !active || !showCalibrationMarkers || Event.current.type != EventType.Repaint) return;
            if (!TryGetCalibrationProjection(out Vector2 opening, out Vector2 center, out string reason))
            { GUI.Label(new Rect(12, 12, 700, 24), "OK calibration: " + reason); return; }
            opening.y = Screen.height - opening.y; center.y = Screen.height - center.y;
            Color color = GUI.color; Matrix4x4 matrix = GUI.matrix;
            GUI.color = Color.green; GUI.DrawTexture(new Rect(center.x-4, center.y-4, 8, 8), Texture2D.whiteTexture);
            GUI.color = Color.cyan; GUI.DrawTexture(new Rect(opening.x-4, opening.y-4, 8, 8), Texture2D.whiteTexture);
            Vector2 delta = center-opening;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x)*Mathf.Rad2Deg, opening);
            GUI.DrawTexture(new Rect(opening.x, opening.y, delta.magnitude, 1), Texture2D.whiteTexture);
            GUI.matrix = matrix; GUI.color = color;
            GUI.Label(new Rect(12, 12, 500, 24), $"OK opening error: {delta.magnitude:F1} px");
        }

        private Hand3DInputController input;
        private Hand3DArmMovement movement;
        private Hand3DRig rig;
        private Hand3DInteractionCoordinator coordinator;
        private Hand3DActionContext pending;
        private bool active, exiting, baseSaved, fovSaved;
        private float progress, weight, originalFov;
        private float exitFromProgress, exitElapsed;
        private Vector3 basePosition, baseScale;
        private Quaternion baseRotation, baseForearm, baseWrist;
        private Vector3 basePositionInCamera;
        private Quaternion baseRotationInCamera;
        private Transform[] lockedBones;
        private Vector3[] lockedPositions;
        private Quaternion[] lockedRotations;
        private Vector3 lockedRootPosition;
        private Quaternion lockedRootRotation;
        public bool IsPresenting => active || pending != null;
        public bool IsExiting => exiting;
        public float Weight => weight;

        private void Awake() => ResolveRig();
        private void ResolveRig()
        {
            if (input == null) input = GetComponent<Hand3DInputController>();
            if (movement == null) movement = GetComponent<Hand3DArmMovement>();
            if (rig == null) rig = GetComponent<Hand3DRig>();
            if (coordinator == null) coordinator = GetComponent<Hand3DInteractionCoordinator>();
        }

        private bool ResolveCamera()
        {
            if (worldCamera == null)
                foreach (var root in gameObject.scene.GetRootGameObjects())
                    foreach (var camera in root.GetComponentsInChildren<Camera>())
                        if (camera.CompareTag("MainCamera")) worldCamera = camera;
            if (worldCamera == null || worldCamera.gameObject.scene != gameObject.scene) return false;
            var brain = worldCamera.GetComponent<CinemachineBrain>();
            if (brain != null)
            {
                var current = brain.ActiveVirtualCamera as CinemachineCamera;
                if (current == null || viewCamera != null && current != viewCamera) return false;
                viewCamera = current;
            }
            return viewCamera == null || viewCamera.gameObject.scene == gameObject.scene;
        }

        public string EntryRejection(Hand3DActionContext context)
        {
            ResolveRig();
            if (!isActiveAndEnabled || !ExperimentScope.IsAllowed(this) || IsPresenting) return "OK View unavailable.";
            if (context == null || context.Mode != Hand3DMode.Exploration || !context.ArmControlHeld
                || context.Fingers != okCombination || context.Gesture == null || context.Gesture.Combination != okCombination)
                return "OK View requires recognized OK and arm control in Exploration.";
            if (input == null || !input.isActiveAndEnabled || movement == null || !movement.IsReady || !movement.isActiveAndEnabled
                || movement.Modes.IsTransitioning || rig == null || !rig.IsReady || !rig.isActiveAndEnabled
                || coordinator == null || context.Interactions != coordinator || !coordinator.CanAcquire(this)) return "Hand is occupied or not ready.";
            if (!ResolveCamera()) return "Assign this scene's world camera and its active Cinemachine camera.";
            if (okOpeningAnchor != null && !ValidAnchor) return "OKOpeningAnchor must be a child of this rig's wrist.";
            if (openingPosition.z <= movement.ArmCamera.nearClipPlane || openingPosition.z >= movement.ArmCamera.farClipPlane)
                return "OK opening must be within ArmCamera clipping planes.";
            return null;
        }

        public void RequestEnter(Hand3DActionContext context)
        {
            if (EntryRejection(context) == null) pending = context;
        }

        private void Update() => Tick(Time.deltaTime, input != null && input.CanProcessGameplay);

        private void Tick(float deltaTime, bool gameplayAvailable)
        {
            ResolveRig();
            if (pending != null)
            {
                var request = pending; pending = null;
                if (EntryRejection(request) == null && gameplayAvailable)
                {
                    input.BeginOKViewControls();
                    if (coordinator.TryAcquire(this, Hand3DInteractionState.Other, false, Quaternion.identity))
                    {
                        originalFov = viewCamera != null ? viewCamera.Lens.FieldOfView : worldCamera.fieldOfView;
                        fovSaved = true; active = true; exiting = false; progress = weight = 0f;
                    }
                }
            }
            if (!active) return;
            if (input == null || !input.isActiveAndEnabled || rig == null || !rig.isActiveAndEnabled
                || movement == null || !movement.isActiveAndEnabled || coordinator == null || !coordinator.Owns(this)) { StopImmediately(); return; }
            // Pause/map deactivate PlayerInput and stop scaled time. Keep presentation and lens frozen.
            if (!gameplayAvailable || deltaTime <= 0f) return;
            if (exiting)
            {
                exitElapsed += deltaTime;
                progress = Mathf.Lerp(exitFromProgress, 0f, Mathf.Clamp01(exitElapsed / exitDuration));
            }
            else progress = Mathf.MoveTowards(progress, 1f, deltaTime / entryDuration);
            weight = Mathf.Lerp(progress, Mathf.SmoothStep(0f, 1f, progress), smoothing);
            ApplyFov(Mathf.Lerp(originalFov, targetFieldOfView, weight));
            if (exiting && progress <= 0f) StopImmediately();
        }

        public void RequestExit()
        {
            if (!active) { pending = null; return; }
            if (exiting) return;
            exiting = true; exitFromProgress = progress; exitElapsed = 0f;
        }

        // Called before movement and after the rig's final commit. Rebuild from the
        // unmodified frame every time, rather than feeding last frame's zoom back into IK.
        internal void RestoreBeforeMovement()
        {
            if (!baseSaved) return;
            var camera = movement != null ? movement.ArmCamera : null;
            transform.SetPositionAndRotation(camera != null ? camera.transform.TransformPoint(basePositionInCamera) : basePosition,
                camera != null ? camera.transform.rotation * baseRotationInCamera : baseRotation);
            transform.localScale = baseScale;
            if (movement != null && movement.Forearm != null) movement.Forearm.localRotation = baseForearm;
            if (movement != null && movement.Hand != null) movement.Hand.localRotation = baseWrist;
            baseSaved = false;
        }

        internal void ApplyAfterRig()
        {
            if (!active || movement == null || weight <= 0f) return;
            basePosition = transform.position; baseRotation = transform.rotation; baseScale = transform.localScale;
            baseForearm = movement.Forearm.localRotation; baseWrist = movement.Hand.localRotation; baseSaved = true;
            var camera = movement.ArmCamera.transform;
            basePositionInCamera = camera.InverseTransformPoint(basePosition);
            baseRotationInCamera = Quaternion.Inverse(camera.rotation) * baseRotation;
            if (!exiting && weight >= 1f && lockedBones == null)
            {
                lockedBones = GetComponentsInChildren<Transform>(true);
                lockedPositions = new Vector3[lockedBones.Length]; lockedRotations = new Quaternion[lockedBones.Length];
                for (int i = 0; i < lockedBones.Length; i++) { lockedPositions[i] = lockedBones[i].localPosition; lockedRotations[i] = lockedBones[i].localRotation; }
                lockedRootPosition = camera.InverseTransformPoint(transform.position);
                lockedRootRotation = Quaternion.Inverse(camera.rotation) * transform.rotation;
            }
            if (lockedBones != null)
            {
                for (int i = 1; i < lockedBones.Length; i++)
                    if (lockedBones[i] != null && !(okOpeningAnchor != null && lockedBones[i].IsChildOf(okOpeningAnchor)))
                    {
                        lockedBones[i].localPosition = Vector3.Lerp(lockedBones[i].localPosition, lockedPositions[i], weight);
                        lockedBones[i].localRotation = Quaternion.Slerp(lockedBones[i].localRotation, lockedRotations[i], weight);
                    }
                transform.SetPositionAndRotation(Vector3.Lerp(transform.position, camera.TransformPoint(lockedRootPosition), weight),
                    Quaternion.Slerp(transform.rotation, camera.rotation * lockedRootRotation, weight));
            }
            movement.Forearm.localRotation *= Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(forearmEulerOffset), weight);
            movement.Hand.localRotation *= Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(wristEulerOffset), weight);
            var offset = camera.rotation * Quaternion.Euler(cameraEulerOffset) * Quaternion.Inverse(camera.rotation);
            transform.rotation = Quaternion.Slerp(transform.rotation, offset * transform.rotation, weight);
            transform.localScale = baseScale * Mathf.Lerp(1f, presentationScale, weight);
            Vector3 opening = OpeningWorld;
            transform.position += (camera.TransformPoint(openingPosition) - opening) * weight;
        }

        private void ApplyFov(float value)
        {
            if (viewCamera != null) { var lens = viewCamera.Lens; lens.FieldOfView = value; viewCamera.Lens = lens; }
            else if (worldCamera != null) worldCamera.fieldOfView = value;
        }

        public void StopImmediately()
        {
            if (!active && pending == null && !baseSaved && !fovSaved) return;
            pending = null; active = false; exiting = false; progress = weight = 0f;
            lockedBones = null; lockedPositions = null; lockedRotations = null;
            RestoreBeforeMovement();
            if (fovSaved) { ApplyFov(originalFov); fovSaved = false; }
            if (coordinator != null && coordinator.Owns(this)) coordinator.Release(this);
            if (input != null) input.EndOKViewControls();
        }
        void IHand3DInteractionSession.ReleaseInteraction() => StopImmediately();
        bool IHand3DInteractionSession.ProcessMovement(Vector2 integratedInput, bool usingMouse) => true;
        private void OnDisable() => StopImmediately();
        private void OnDestroy() => StopImmediately();
    }
}
