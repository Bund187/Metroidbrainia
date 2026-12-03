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

        private readonly RaycastHit[] hits = new RaycastHit[64];
        private EnvironmentalObservationTarget current;
        private uint interruption;
        private float observedTime;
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
            var target = FindTarget(ray, out float distance);
            if (target == null || !target.isActiveAndEnabled || distance > target.MaximumDistance
                || !target.HasPendingKnowledge(journal))
            {
                ResetObservation();
                return;
            }

            if (current != target || interruption != target.Interruption)
            {
                current = target;
                interruption = target.Interruption;
                observedTime = 0f;
                return;
            }

            observedTime += deltaTime;
            if (observedTime < target.ObservationDuration)
                return;
            ResetObservation();
            target.Grant(journal);
        }

        private EnvironmentalObservationTarget FindTarget(Ray ray, out float distance)
        {
            distance = float.PositiveInfinity;
            // A single query includes triggers. Keep the nearest solid surface or observable trigger.
            int count = Physics.RaycastNonAlloc(ray, hits, Mathf.Infinity, worldLayers, QueryTriggerInteraction.Collide);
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
        }
    }
}
