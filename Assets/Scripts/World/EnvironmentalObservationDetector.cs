using Metroidbrainia.Hand3DExperiment;
using StarterAssets;
using UnityEngine;

namespace Metroidbrainia
{
    // Sample after the player and Cinemachine update the camera, before the notebook notification.
    [DefaultExecutionOrder(350)]
    [DisallowMultipleComponent]
    public sealed class EnvironmentalObservationDetector : MonoBehaviour
    {
        [SerializeField] private Camera gameplayCamera;
        [SerializeField] private MapJournalState journal;
        [SerializeField] private FirstPersonController player;
        [SerializeField] private Hand3DModeController handModes;
        [SerializeField] private PauseMenuController pauseMenu;
        [SerializeField] private MapScreenController mapScreen;
        [Tooltip("Include observable colliders and solid world obstacles.")]
        [SerializeField] private LayerMask worldLayers = Physics.DefaultRaycastLayers & ~(1 << 5 | 1 << 6);
        [SerializeField, Min(0.01f)] private float searchDistance = 3f;
        [SerializeField, Range(0f, 35f)] private float attentionAngle = 12f;
        [SerializeField, Min(0f)] private float interruptionGrace = 0.15f;

        private readonly RaycastHit[] hits = new RaycastHit[64];
        private readonly Collider[] candidates = new Collider[256];
        private EnvironmentalObservationTarget current;
        private uint interruption;
        private float observedTime;
        private float interruptedTime;
        private bool reportedOverflow;

        private void Awake()
        {
            if (gameplayCamera != null && journal != null && player != null && pauseMenu != null
                && mapScreen != null && worldLayers.value != 0)
                return;
            Debug.LogError("Assign the gameplay camera, journal, player, pause menu, map screen and world layers.", this);
            enabled = false;
        }

        private void LateUpdate() => Tick(Time.deltaTime, Application.isFocused);

        private void Tick(float deltaTime, bool focused)
        {
            if (!focused || deltaTime <= 0f || !gameplayCamera.isActiveAndEnabled
                || !player.isActiveAndEnabled || pauseMenu.IsPaused || mapScreen.IsOpen
                || handModes != null && (handModes.IsEditing || handModes.IsTransitioning))
            {
                ResetObservation();
                return;
            }
            Observe(deltaTime);
        }

        private void Observe(float deltaTime)
        {
            var ray = new Ray(gameplayCamera.transform.position, gameplayCamera.transform.forward);
            if (current == null || !current.isActiveAndEnabled || interruption != current.Interruption)
                ResetObservation();
            var target = FindAttendedTarget(ray);
            if (target != current && current != null)
            {
                interruptedTime += deltaTime;
                if (interruptedTime <= interruptionGrace)
                    return;
                ResetObservation();
            }
            if (target == null)
            {
                ResetObservation();
                return;
            }

            if (current != target)
            {
                current = target;
                interruption = target.Interruption;
                observedTime = 0f;
                return;
            }

            if (interruptedTime == 0f)
                observedTime += deltaTime;
            interruptedTime = 0f;
            if (observedTime < target.ObservationDuration)
                return;
            ResetObservation();
            target.Grant(journal);
        }

        private EnvironmentalObservationTarget FindAttendedTarget(Ray look)
        {
            var centered = FindTarget(look, out float centeredDistance);
            if (centered == current && Eligible(centered, centeredDistance))
                return centered;

            var best = Eligible(centered, centeredDistance) ? centered : null;
            float bestAngle = best != null ? 0f : float.PositiveInfinity;
            if (best != null && current == null)
                return best;

            float currentAngle = float.PositiveInfinity;
            int count = Physics.OverlapSphereNonAlloc(look.origin, searchDistance, candidates, worldLayers,
                QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                var collider = candidates[i];
                var candidate = collider.GetComponentInParent<EnvironmentalObservationTarget>();
                if (candidate == null || !candidate.isActiveAndEnabled)
                    continue;

                var bounds = collider.bounds;
                var projected = look.GetPoint(Mathf.Max(0f, Vector3.Dot(bounds.center - look.origin, look.direction)));
                // Try the surface nearest the gaze first and the center as a fallback for irregular colliders.
                Score(bounds.ClosestPoint(projected));
                if (bounds.center != projected)
                    Score(bounds.center);

                void Score(Vector3 point)
                {
                    var offset = point - look.origin;
                    if (offset.sqrMagnitude < 0.000001f)
                        return;
                    float angle = Vector3.Angle(look.direction, offset);
                    if (angle > attentionAngle || (angle >= bestAngle && candidate != current))
                        return;
                    var hit = FindTarget(new Ray(look.origin, offset.normalized), out float distance);
                    if (hit != candidate || !Eligible(hit, distance))
                        return;
                    if (candidate == current)
                        currentAngle = Mathf.Min(angle, currentAngle);
                    if (angle < bestAngle)
                    {
                        bestAngle = angle;
                        best = candidate;
                    }
                }
            }

            // A small angular margin keeps the same target during normal camera drift.
            return currentAngle <= bestAngle + 2f && currentAngle < float.PositiveInfinity ? current : best;
        }

        private bool Eligible(EnvironmentalObservationTarget target, float distance) =>
            target != null && distance <= target.MaximumDistance && target.HasPendingKnowledge(journal);

        private EnvironmentalObservationTarget FindTarget(Ray ray, out float distance)
        {
            distance = float.PositiveInfinity;
            // A single query includes triggers. Keep the nearest solid surface or observable trigger.
            int count = Physics.RaycastNonAlloc(ray, hits, searchDistance, worldLayers, QueryTriggerInteraction.Collide);
            if (count == hits.Length)
            {
                if (!reportedOverflow)
                {
                    reportedOverflow = true;
                    Debug.LogWarning("Observation ray filled its hit buffer. Check the world layer mask and overlapping colliders.", this);
                }
                return null;
            }

            EnvironmentalObservationTarget nearestTarget = null;
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                Transform hitTransform = hit.collider.transform;
                if (hit.distance > distance || hitTransform.IsChildOf(player.transform)
                    || handModes != null && hitTransform.IsChildOf(handModes.transform))
                    continue;

                var target = hit.collider.GetComponentInParent<EnvironmentalObservationTarget>();
                if (target != null && !target.isActiveAndEnabled)
                    target = null;
                if (hit.collider.isTrigger && target == null)
                    continue;
                if (hit.distance == distance && nearestTarget == null)
                    continue;
                distance = hit.distance;
                nearestTarget = target;
            }
            return nearestTarget;
        }

        private void OnDisable() => ResetObservation();

        private void ResetObservation()
        {
            current = null;
            observedTime = 0f;
            interruptedTime = 0f;
        }
    }
}
