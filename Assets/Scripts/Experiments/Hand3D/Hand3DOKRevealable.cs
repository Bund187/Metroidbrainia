using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Events;
using TMPro;

namespace Metroidbrainia.Hand3DExperiment
{
    [DisallowMultipleComponent]
    public sealed class Hand3DOKRevealable : MonoBehaviour
    {
        public enum RevealMode { WhileViewing, RevealPermanent, HidePermanent }
        public enum PhysicsVisibilityPolicy { KeepOriginal, FollowVisibility }
        [System.Serializable]
        public sealed class ObservationSurface
        {
            public Renderer renderer;
            [Tooltip("Must match the visible surface, including holes. Physics visibility requires colliders on obstacles too.")]
            public Collider collider;
        }
        [SerializeField] private RevealMode revealMode;
        [SerializeField, Min(0f)] private float requiredObservationTime = .5f;
        [SerializeField] private ObservationSurface[] observationSurfaces = new ObservationSurface[0];
        [SerializeField] private LayerMask observationObstacleMask = Physics.DefaultRaycastLayers;
        [SerializeField] private UnityEvent onRevealed = new UnityEvent();
        [SerializeField] private UnityEvent onHidden = new UnityEvent();
        private bool permanentlyResolved;
        private float observationProgress;
        public bool IsPermanentlyResolved => permanentlyResolved;
        public float ObservationProgress => observationProgress;
        [Header("Diagnostics")]
        [SerializeField] private bool debugObservation;
        public bool DebugObservationEnabled => debugObservation;
        public Collider DebugObservationTarget => diagnosticTarget;
        public Collider DebugObservationBlocker => diagnosticBlocker;
        private string observationDiagnostic = "No observation update received.";
        private Collider diagnosticTarget, diagnosticBlocker;
        private Renderer diagnosticRenderer;
        private Ray diagnosticRay;
        private Ray diagnosticCenterRay;
        private float diagnosticLastUpdate = -1f;
        private float diagnosticNear, diagnosticFar;
        private int diagnosticCameraMask;
        private Vector3 diagnosticProjection;
        private float diagnosticSurfaceDistance, diagnosticBlockerDistance;
        private int diagnosticRays, diagnosticHits;
        private bool diagnosticCenterInside, diagnosticCenterAttempted;
        private Vector2 diagnosticApertureCenter, diagnosticApertureX, diagnosticApertureY;

        // Formatting is requested by the Inspector, never logged or allocated every frame.
        public string ObservationDebugSummary => !debugObservation ? "Debug Observation is disabled."
            : $"{(permanentlyResolved ? "Already permanently resolved." : revealMode == RevealMode.WhileViewing ? "WhileViewing has no permanent observation timer." : observationDiagnostic)}\nMode={revealMode}; resolved={permanentlyResolved}; registered={Active.Contains(this)}; renderers={owned.Count}; surfaces={observationSurfaces.Length}; timeScale={Time.timeScale:F3}; snapshot age={(diagnosticLastUpdate < 0f ? -1f : Time.realtimeSinceStartup - diagnosticLastUpdate):F2}s\n"
            + $"Renderer={diagnosticRenderer}; target={diagnosticTarget}; blocker={diagnosticBlocker}\n"
            + (diagnosticTarget == null ? "" : $"Target type={diagnosticTarget.GetType().Name}; enabled={diagnosticTarget.enabled}; trigger={diagnosticTarget.isTrigger}; scale={diagnosticTarget.transform.lossyScale.ToString("F5")}; bounds={diagnosticTarget.bounds}\n")
            + $"Center viewport={diagnosticProjection.ToString("F6")}; inside ellipse={diagnosticCenterInside}; center ray attempted={diagnosticCenterAttempted}\n"
            + $"Center ray: origin={diagnosticCenterRay.origin.ToString("F5")}; direction={diagnosticCenterRay.direction.ToString("F5")}\n"
            + $"Ellipse center={diagnosticApertureCenter.ToString("F6")}; axes={diagnosticApertureX.ToString("F6")}, {diagnosticApertureY.ToString("F6")}\n"
            + $"Rays={diagnosticRays}; surface hits={diagnosticHits}; obstacle mask=0x{observationObstacleMask.value:X8}; camera mask=0x{diagnosticCameraMask:X8}; clip={diagnosticNear:F5}..{diagnosticFar:F3}\n"
            + $"Last relevant ray: origin={diagnosticRay.origin.ToString("F5")}; direction={diagnosticRay.direction.ToString("F5")}; surface distance={diagnosticSurfaceDistance:F6}; blocker distance={diagnosticBlockerDistance:F6}\n"
            + "Ray values are the last evaluated snapshot when suspended. Collider names include Unity types. No Console logging is generated.";

        internal static void DebugObservationStatus(Component observer, string reason)
        {
            foreach (var item in Active)
                if (item != null && item.debugObservation && item.gameObject.scene == observer.gameObject.scene)
                    item.observationDiagnostic = reason;
        }
        [Tooltip("Only these renderers are hidden. Leave the frame and any normal clue unassigned.")]
        [SerializeField] private Renderer[] renderers = new Renderer[0];
        [Header("Collisions")]
        [Tooltip("Keep Original preserves existing scenes. Follow Visibility synchronizes only the explicit physical colliders below.")]
        [SerializeField] private PhysicsVisibilityPolicy physicsVisibilityPolicy = PhysicsVisibilityPolicy.KeepOriginal;
        [SerializeField] private Collider[] physicalColliders = new Collider[0];
        private readonly List<Collider> ownedPhysicalColliders = new List<Collider>();
        private readonly List<bool> originalColliderEnabled = new List<bool>();
        private RaycastHit[] visibilityHits = new RaycastHit[16];
        private readonly List<Renderer> owned = new List<Renderer>();
        private readonly List<bool> originalVisibility = new List<bool>();
        private readonly List<Material> materials = new List<Material>();
        private readonly Hand3DOKRevealMaterials revealMaterials = new Hand3DOKRevealMaterials();
        private readonly List<TextMeshPro> textObjects = new List<TextMeshPro>();
        private static readonly List<Hand3DOKRevealable> Active = new List<Hand3DOKRevealable>();
        public int RendererCount => owned.Count;

        private void OnEnable()
        {
            if (!Application.isPlaying || !ExperimentScope.IsAllowed(this)) return;
            RegisterRenderers();
        }

        private void RegisterRenderers()
        {
            if (Active.Contains(this)) return;
            foreach (var renderer in renderers)
            {
                RegisterRenderer(renderer);
                if (renderer != null && renderer.TryGetComponent<TextMeshPro>(out var text) && !textObjects.Contains(text))
                { textObjects.Add(text); RegisterTextSubmeshes(text); }
            }
            if (textObjects.Count > 0) TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);
            ProtectObservationColliders();
            RegisterPhysicalColliders();
            Active.Add(this);
        }

        private void RegisterRenderer(Renderer renderer)
        {
            if (renderer == null || renderer.gameObject.scene != gameObject.scene || owned.Contains(renderer)) return;
            bool duplicate = false;
            foreach (var other in Active) if (other.owned.Contains(renderer)) { duplicate = true; break; }
            if (duplicate) { Debug.LogWarning("A reveal renderer already belongs to another Hand3DOKRevealable.", renderer); return; }
            owned.Add(renderer); originalVisibility.Add(renderer.forceRenderingOff);
            // Explicit DrawRenderer commands can draw it, but normal cameras and shadow passes cannot.
            renderer.forceRenderingOff = DesiredHidden(originalVisibility[originalVisibility.Count - 1]);
        }

        private void RegisterTextSubmeshes(TextMeshPro text)
        {
            foreach (var submesh in text.GetComponentsInChildren<TMP_SubMesh>(true))
                if (submesh.textComponent == text) RegisterRenderer(submesh.GetComponent<Renderer>());
        }
        private void OnTextChanged(Object changed)
        {
            if (changed is TextMeshPro text && textObjects.Contains(text)) RegisterTextSubmeshes(text);
        }

        public bool HasObservationColliderConflict
        {
            get
            {
                foreach (var collider in physicalColliders)
                    if (collider != null && IsObservationCollider(collider)) return true;
                return false;
            }
        }

        private bool IsObservationCollider(Collider collider)
        {
            foreach (var surface in observationSurfaces)
                if (surface != null && surface.collider == collider) return true;
            return false;
        }

        private void ProtectObservationColliders()
        {
            // Also handle the reverse registration order: an observation surface
            // may be enabled after another revealable claimed it as physical.
            foreach (var surface in observationSurfaces)
            {
                if (surface == null || surface.collider == null || surface.collider.gameObject.scene != gameObject.scene) continue;
                foreach (var other in Active)
                {
                    int index = other.ownedPhysicalColliders.IndexOf(surface.collider);
                    if (index < 0) continue;
                    surface.collider.enabled = other.originalColliderEnabled[index];
                    other.ownedPhysicalColliders.RemoveAt(index); other.originalColliderEnabled.RemoveAt(index);
                    Debug.LogWarning($"OK Reveal: '{surface.collider.name}' is also an Observation Surface of another revealable. Its original state was restored and physics synchronization was removed.", this);
                }
            }
        }

        private void RegisterPhysicalColliders()
        {
            if (physicsVisibilityPolicy != PhysicsVisibilityPolicy.FollowVisibility) return;
            foreach (var collider in physicalColliders)
            {
                if (collider == null || ownedPhysicalColliders.Contains(collider)) continue;
                if (IsObservationCollider(collider))
                {
                    Debug.LogWarning($"OK Reveal: '{collider.name}' is assigned to both Physical Colliders and Observation Surfaces. It will NOT be synchronized. Assign a separate observation trigger.", this);
                    continue;
                }
                bool shared = false;
                foreach (var other in Active)
                    if (other.ownedPhysicalColliders.Contains(collider) || other.IsObservationCollider(collider)) { shared = true; break; }
                if (collider.gameObject.scene != gameObject.scene || shared)
                {
                    Debug.LogWarning($"OK Reveal: physical collider '{collider.name}' belongs to another scene or revealable. It will NOT be synchronized.", this);
                    continue;
                }
                ownedPhysicalColliders.Add(collider); originalColliderEnabled.Add(collider.enabled);
            }
            ApplyPhysicalVisibility();
        }

        private void ApplyPhysicalVisibility()
        {
            bool normallyVisible = revealMode == RevealMode.HidePermanent ? !permanentlyResolved
                : revealMode == RevealMode.RevealPermanent && permanentlyResolved;
            for (int i = 0; i < ownedPhysicalColliders.Count; i++)
            {
                var collider = ownedPhysicalColliders[i];
                bool enabled = originalColliderEnabled[i] && normallyVisible;
                if (collider != null && collider.enabled != enabled) collider.enabled = enabled;
            }
        }

        private void OnDisable()
        {
            TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
            textObjects.Clear(); revealMaterials.Release();
            Active.Remove(this);
            observationProgress = 0f;
            for (int i = 0; i < owned.Count; i++) if (owned[i] != null) owned[i].forceRenderingOff = originalVisibility[i];
            for (int i = 0; i < ownedPhysicalColliders.Count; i++)
                if (ownedPhysicalColliders[i] != null && ownedPhysicalColliders[i].enabled != originalColliderEnabled[i])
                    ownedPhysicalColliders[i].enabled = originalColliderEnabled[i];
            ownedPhysicalColliders.Clear(); originalColliderEnabled.Clear();
            owned.Clear(); originalVisibility.Clear(); materials.Clear();
        }

        private bool DesiredHidden(bool original) => revealMode == RevealMode.HidePermanent ? permanentlyResolved || original
            : revealMode == RevealMode.RevealPermanent && permanentlyResolved ? original : true;

        // Save systems can restore the session state without replaying puzzle events.
        public void RestorePermanentState(bool resolved)
        {
            permanentlyResolved = revealMode != RevealMode.WhileViewing && resolved;
            observationProgress = 0f;
            for (int i = 0; i < owned.Count; i++) if (owned[i] != null) owned[i].forceRenderingOff = DesiredHidden(originalVisibility[i]);
            ApplyPhysicalVisibility();
        }

        internal static void ObservationCandidates(Camera camera, List<Hand3DOKRevealable> candidates)
        {
            candidates.Clear();
            foreach (var item in Active)
                if (item != null && item.isActiveAndEnabled && item.gameObject.scene == camera.gameObject.scene
                    && item.revealMode != RevealMode.WhileViewing && !item.permanentlyResolved) candidates.Add(item);
        }

        internal void Observe(Camera camera, bool viewing, Vector2 center, Vector2 x, Vector2 y, float deltaTime)
        {
            if (debugObservation)
            {
                observationDiagnostic = "No usable observation surface.";
                diagnosticTarget = diagnosticBlocker = null; diagnosticRenderer = null;
                diagnosticRays = diagnosticHits = 0; diagnosticSurfaceDistance = diagnosticBlockerDistance = 0f;
                diagnosticCenterInside = diagnosticCenterAttempted = false;
                diagnosticProjection = default; diagnosticRay = default;
                diagnosticCenterRay = default; diagnosticLastUpdate = Time.realtimeSinceStartup;
                diagnosticNear = camera.nearClipPlane; diagnosticFar = camera.farClipPlane; diagnosticCameraMask = camera.cullingMask;
                diagnosticApertureCenter = center; diagnosticApertureX = x; diagnosticApertureY = y;
                if (!viewing) observationDiagnostic = "Visor inactive or aperture projection rejected.";
            }
            if (!isActiveAndEnabled || permanentlyResolved || revealMode == RevealMode.WhileViewing) return;
            if (!viewing || !HasVisibleSurface(camera, center, x, y)) { observationProgress = 0f; return; }
            observationProgress += Mathf.Max(0f, deltaTime);
            if (observationProgress < Mathf.Max(0f, requiredObservationTime)) return;
            RestorePermanentState(true);
            if (debugObservation) observationDiagnostic = "Permanently resolved; state committed before event.";
            // Commit visibility and state before invoking external callbacks (which may disable/destroy us).
            if (revealMode == RevealMode.RevealPermanent) onRevealed.Invoke(); else onHidden.Invoke();
        }

        private bool HasVisibleSurface(Camera camera, Vector2 center, Vector2 x, Vector2 y)
        {
            foreach (var surface in observationSurfaces)
            {
                if (debugObservation)
                {
                    if (surface == null || surface.collider == null || surface.renderer == null) observationDiagnostic = "Missing Renderer/Collider in Observation Surfaces.";
                    else
                    {
                        diagnosticTarget = surface.collider; diagnosticRenderer = surface.renderer;
                        observationDiagnostic = !surface.collider.enabled ? "Observation collider disabled."
                            : !surface.collider.gameObject.activeInHierarchy ? "Observation collider GameObject inactive."
                            : surface.collider.gameObject.scene != gameObject.scene ? "Observation collider belongs to another scene."
                            : !surface.renderer.enabled || !surface.renderer.gameObject.activeInHierarchy ? "Observation renderer disabled/inactive."
                            : (camera.cullingMask & (1 << surface.renderer.gameObject.layer)) == 0 ? "Renderer layer excluded by world camera."
                            : "Evaluating observation surface.";
                    }
                }
                if (surface == null || surface.collider == null || surface.renderer == null || !surface.collider.enabled
                    || !surface.collider.gameObject.activeInHierarchy || surface.collider.gameObject.scene != gameObject.scene
                    || !surface.renderer.enabled || !surface.renderer.gameObject.activeInHierarchy
                    || (camera.cullingMask & (1 << surface.renderer.gameObject.layer)) == 0) continue;
                int index = owned.IndexOf(surface.renderer);
                if (index < 0 || originalVisibility[index])
                { if (debugObservation) observationDiagnostic = index < 0 ? "Renderer not registered in this revealable." : "Renderer was originally forceRenderingOff."; continue; }
                surface.renderer.GetSharedMaterials(materials);
                bool drawable = false;
                foreach (var material in materials) if (Hand3DOKRevealMaterials.ForwardPass(material) >= 0) { drawable = true; break; }
                if (!drawable) { if (debugObservation) observationDiagnostic = "Renderer material incompatible with OK Reveal (opaque forward or supported TMP SDF required)."; continue; }
                // Bounds supply only an extra ray for small objects; an actual collider hit is mandatory.
                Vector3 projected = camera.WorldToViewportPoint(surface.collider.bounds.center);
                if (debugObservation)
                {
                    diagnosticProjection = projected;
                    diagnosticCenterInside = Inside(projected, center, x, y);
                    diagnosticCenterAttempted = projected.z > camera.nearClipPlane && diagnosticCenterInside;
                    if (diagnosticCenterAttempted) diagnosticCenterRay = camera.ViewportPointToRay(projected);
                    observationDiagnostic = projected.z <= camera.nearClipPlane ? "Collider centre behind near clip plane; testing aperture rays."
                        : !diagnosticCenterInside ? "Collider centre outside aperture; testing sampled surface intersections." : "Testing centre ray.";
                }
                if (projected.z > camera.nearClipPlane && Inside(projected, center, x, y)
                    && VisibleRay(camera, projected, surface.collider)) return true;
                for (int row = -3; row <= 3; row++)
                    for (int col = -3; col <= 3; col++)
                    {
                        if (row * row + col * col > 9) continue;
                        Vector2 uv = center + x * (col / 3f) + y * (row / 3f);
                        if (VisibleRay(camera, uv, surface.collider)) return true;
                    }
            }
            return false;
        }

        private static bool Inside(Vector2 uv, Vector2 center, Vector2 x, Vector2 y)
        {
            Vector2 d = uv - center;
            float det = x.x * y.y - x.y * y.x;
            if (Mathf.Abs(det) < .0000001f) return false;
            float a = (d.x * y.y - d.y * y.x) / det, b = (x.x * d.y - x.y * d.x) / det;
            return a * a + b * b <= 1f;
        }

        private bool VisibleRay(Camera camera, Vector2 uv, Collider target)
        {
            if (uv.x < 0f || uv.x > 1f || uv.y < 0f || uv.y > 1f)
            { if (debugObservation && diagnosticHits == 0) observationDiagnostic = "Ray viewport outside world camera."; return false; }
            Ray ray = camera.ViewportPointToRay(uv);
            float distance = (camera.farClipPlane - camera.nearClipPlane)
                / Mathf.Max(.0001f, Vector3.Dot(ray.direction, camera.transform.forward));
            if (debugObservation) diagnosticRays++;
            if (!target.Raycast(ray, out RaycastHit surface, distance))
            {
                // Keep a real blocker diagnosis instead of overwriting it with later grid misses.
                if (debugObservation && diagnosticHits == 0)
                { observationDiagnostic = "No collider surface hit (centre/grid ray miss or clip range)."; diagnosticRay = ray; }
                return false;
            }
            if (debugObservation) { diagnosticHits++; diagnosticRay = ray; diagnosticSurfaceDistance = surface.distance; diagnosticTarget = target; }
            // Trigger surfaces may be observed, but triggers are not opaque world blockers.
            if (!Physics.Raycast(ray, out RaycastHit blocker, surface.distance, observationObstacleMask, QueryTriggerInteraction.Ignore)
                || blocker.collider == target)
            {
                if (debugObservation) { observationDiagnostic = "Valid visible surface; accumulating observation."; diagnosticBlocker = null; diagnosticBlockerDistance = 0f; }
                return true;
            }
            if (debugObservation) { diagnosticBlocker = blocker.collider; diagnosticBlockerDistance = blocker.distance; }
            if (!IsPhysicalCollider(blocker.collider))
            { if (debugObservation) observationDiagnostic = "Obstacle between world camera and observation surface."; return false; }
            // Our own solid hull is part of the observed object. Check ALL hits
            // before the surface so ignoring that hull cannot hide a wall behind it.
            int count;
            while ((count = Physics.RaycastNonAlloc(ray, visibilityHits, surface.distance, observationObstacleMask, QueryTriggerInteraction.Ignore)) == visibilityHits.Length)
                System.Array.Resize(ref visibilityHits, visibilityHits.Length * 2);
            for (int i = 0; i < count; i++)
                if (visibilityHits[i].collider != target && !IsPhysicalCollider(visibilityHits[i].collider))
                {
                    if (debugObservation) { observationDiagnostic = "External obstacle behind own physical collider."; diagnosticBlocker = visibilityHits[i].collider; diagnosticBlockerDistance = visibilityHits[i].distance; }
                    return false;
                }
            if (debugObservation) { observationDiagnostic = "Valid surface; own physical colliders ignored after checking all obstacles."; diagnosticBlocker = null; diagnosticBlockerDistance = 0f; }
            return true;
        }

        private bool IsPhysicalCollider(Collider collider)
        {
            if (collider == null || collider.gameObject.scene != gameObject.scene) return false;
            foreach (var physical in physicalColliders) if (physical == collider) return true;
            return false;
        }

        internal struct Draw
        {
            internal Renderer renderer;
            internal Material material;
            internal int submesh, pass;
            internal bool sdf;
            internal float depth;
            internal int order;
        }

        internal static void Collect(Camera camera, List<Draw> draws)
        {
            draws.Clear();
            bool hasSdf = false;
            foreach (var item in Active)
            {
                if (item == null || !item.isActiveAndEnabled || item.gameObject.scene != camera.gameObject.scene
                    || item.revealMode == RevealMode.HidePermanent || item.permanentlyResolved) continue;
                for (int r = 0; r < item.owned.Count; r++)
                {
                    var renderer = item.owned[r];
                    if (renderer == null || item.originalVisibility[r] || !renderer.enabled || !renderer.gameObject.activeInHierarchy
                        || (camera.cullingMask & (1 << renderer.gameObject.layer)) == 0) continue;
                    renderer.GetSharedMaterials(item.materials);
                    for (int m = 0; m < item.materials.Count; m++)
                    {
                        var material = item.materials[m];
                        int pass = Hand3DOKRevealMaterials.ForwardPass(material);
                        if (pass < 0) continue;
                        bool sdf = Hand3DOKRevealMaterials.SdfResource(material) != null;
                        hasSdf |= sdf;
                        var drawMaterial = item.revealMaterials.ForDraw(material);
                        if (drawMaterial != null) draws.Add(new Draw { renderer = renderer, material = drawMaterial, submesh = m, pass = pass,
                            sdf = sdf, depth = sdf ? camera.WorldToViewportPoint(renderer.bounds.center).z : 0f, order = draws.Count });
                    }
                }
            }
            // Preserve opaque order, then premultiplied SDF back-to-front against the private depth.
            if (hasSdf) draws.Sort(DrawComparison);
        }
        private static readonly System.Comparison<Draw> DrawComparison = CompareDraws;
        private static int CompareDraws(Draw a, Draw b)
        {
            if (a.sdf != b.sdf) return a.sdf ? 1 : -1;
            int depth = a.sdf ? b.depth.CompareTo(a.depth) : 0;
            return depth != 0 ? depth : a.order.CompareTo(b.order);
        }
    }
}
