using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Metroidbrainia.Hand3DExperiment
{
    [DefaultExecutionOrder(250)]
    [DisallowMultipleComponent]
    public sealed class Hand3DOKReveal : MonoBehaviour
    {
        [SerializeField] private Hand3DOKView okView;
        [SerializeField] private Camera worldCamera;
        [Tooltip("Assign only if the world camera itself is presented through a RawImage.")]
        [SerializeField] private RawImage worldDisplay;
        [Tooltip("Ellipse semi-axes as fractions of the Game View height. Keep the ellipse inside the real opening.")]
        [SerializeField] private Vector2 apertureRadii = new Vector2(.06f, .08f);
        [SerializeField] private float apertureAngle;
        private Hand3DInputController input;
        private string apertureProjectionRejection;
        private static readonly List<Hand3DOKReveal> Active = new List<Hand3DOKReveal>();
        private readonly List<Hand3DOKRevealable> observationCandidates = new List<Hand3DOKRevealable>();
        private void OnEnable()
        {
            if (!Application.isPlaying || !ExperimentScope.IsAllowed(this)) return;
            if (okView == null) okView = GetComponent<Hand3DOKView>();
            input = GetComponent<Hand3DInputController>();
            if (worldCamera != null && worldCamera.targetTexture != null && worldDisplay == null)
                worldDisplay = Hand3DScreenProjection.FindDisplay(worldCamera);
            Active.Add(this);
        }
        private void OnDisable() => Active.Remove(this);

        private void LateUpdate() => UpdateObservation(Time.deltaTime);
        private void UpdateObservation(float deltaTime)
        {
            // Menus/focus loss suspend the timer, whereas looking away resets it.
            if (input == null || !input.CanProcessGameplay || worldCamera == null || !ExperimentScope.IsAllowed(this)
                || worldCamera.gameObject.scene != gameObject.scene)
            { Hand3DOKRevealable.DebugObservationStatus(this, "Observation suspended: input unavailable (pause/map/focus), camera missing or invalid scene."); return; }
            Hand3DOKRevealable.ObservationCandidates(worldCamera, observationCandidates);
            if (observationCandidates.Count == 0) return;
            bool viewing = TryGetAperture(worldCamera, out Vector2 center, out Vector2 x, out Vector2 y);
            if (viewing) Physics.SyncTransforms();
            foreach (var candidate in observationCandidates)
            {
                if (!isActiveAndEnabled || !input.CanProcessGameplay) break;
                if (candidate != null) candidate.Observe(worldCamera, viewing, center, x, y, deltaTime);
            }
            if (!viewing)
                Hand3DOKRevealable.DebugObservationStatus(this, okView == null ? "Missing OK View reference."
                    : !okView.IsPresenting ? "OK visor not active."
                    : okView.IsExiting || okView.Weight < 1f ? "OK visor transition: not fully active."
                    : okView.OpeningAnchor == null ? "Missing OKOpeningAnchor."
                    : apertureProjectionRejection ?? "Aperture projection rejected: check ArmCamera/RawImage, world display, radii and camera references.");
        }

        public bool TryGetAperture(Camera camera, out Vector2 center, out Vector2 horizontal, out Vector2 vertical)
        {
            center = horizontal = vertical = default;
            apertureProjectionRejection = null;
            if (!isActiveAndEnabled || !ExperimentScope.IsAllowed(this) || camera == null || camera != worldCamera
                || camera.gameObject.scene != gameObject.scene || okView == null || okView.gameObject != gameObject
                || !okView.IsPresenting || okView.IsExiting || okView.Weight < 1f || okView.OpeningAnchor == null
                || input == null || !input.CanProcessGameplay || apertureRadii.x <= 0f || apertureRadii.y <= 0f) return false;
            if (!okView.TryGetCalibrationProjection(out Vector2 screen, out _, out apertureProjectionRejection)) return false;
            float angle = apertureAngle * Mathf.Deg2Rad;
            Vector2 x = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (apertureRadii.x * Screen.height);
            Vector2 y = new Vector2(-Mathf.Sin(angle), Mathf.Cos(angle)) * (apertureRadii.y * Screen.height);
            if (!ToViewport(camera, screen, out center) || !ToViewport(camera, screen + x, out Vector2 vx)
                || !ToViewport(camera, screen + y, out Vector2 vy)) return false;
            horizontal = vx - center; vertical = vy - center;
            return Mathf.Abs(horizontal.x * vertical.y - horizontal.y * vertical.x) > .0000001f;
        }

        private bool ToViewport(Camera camera, Vector2 screen, out Vector2 viewport)
        {
            viewport = default;
            if (!Hand3DScreenProjection.TryScreenToWorld(camera, worldDisplay, screen,
                Mathf.Lerp(camera.nearClipPlane, camera.farClipPlane, .01f), out Vector3 point, out _)) return false;
            viewport = camera.WorldToViewportPoint(point); return true;
        }

        internal static Hand3DOKReveal ForCamera(Camera camera)
        {
            foreach (var item in Active)
                if (item != null && item.worldCamera == camera && item.TryGetAperture(camera, out _, out _, out _)) return item;
            return null;
        }
    }
}
