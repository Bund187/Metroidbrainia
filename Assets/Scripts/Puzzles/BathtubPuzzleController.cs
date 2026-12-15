using UnityEngine;
using UnityEngine.Events;
using Metroidbrainia.Hand3DExperiment;

namespace Metroidbrainia
{
    [DisallowMultipleComponent]
    public sealed class BathtubPuzzleController : MonoBehaviour
    {
        [SerializeField] private Transform bathPlug;
        [SerializeField] private Transform waterSurface;
        [SerializeField] private ParticleSystem firstWaterStream;
        [SerializeField] private ParticleSystem secondWaterStream;
        [SerializeField] private float plugTargetLocalY;
        [SerializeField, Min(0f)] private float plugMoveDuration = .5f;
        [SerializeField] private float waterTargetLocalY;
        [SerializeField, Min(0f)] private float waterRiseDuration = 3f;
        [SerializeField, Min(0f)] private float sinkDelay = .1f;
        [SerializeField, Min(0f)] private float sinkDistance = 2f;
        [SerializeField, Min(0f)] private float sinkDuration = 2f;
        [SerializeField, Min(0f)] private float finalNegativeZOffset = 3f;
        [SerializeField, Min(0f)] private float finalMoveDuration = 2f;
        [Tooltip("Optional exceptions within this root. All other child colliders are disabled before sinking.")]
        [SerializeField] private Collider[] excludedColliders = new Collider[0];
        [SerializeField] private UnityEvent onCompleted = new UnityEvent();

        private enum Phase { Idle, Plug, Water, Delay, Sink, FinalMove, Completed }
        private Phase phase;
        private float elapsed;
        private bool transformsCaptured, sceneStateCaptured;
        private Vector3 initialPlug, initialWater, initialRoot;
        private Collider[] colliders;
        private bool[] colliderWasEnabled;
        private bool firstInitiallyPlaying, secondInitiallyPlaying;
        private Hand3DOKRevealable plugReveal;
        public bool IsCompleted => phase == Phase.Completed;
        public UnityEvent OnCompleted => onCompleted;

        private void Awake() => CaptureInitialTransforms();
        private void Start() => InitializeSceneState();

        private bool HasValidReferences()
        {
            return bathPlug != null && waterSurface != null && bathPlug != waterSurface
                && bathPlug != transform && waterSurface != transform
                && bathPlug.IsChildOf(transform) && waterSurface.IsChildOf(transform)
                && firstWaterStream != null && secondWaterStream != null && firstWaterStream != secondWaterStream
                && firstWaterStream.transform.IsChildOf(transform) && secondWaterStream.transform.IsChildOf(transform);
        }

        private void CaptureInitialTransforms()
        {
            if (transformsCaptured || !HasValidReferences()) return;
            initialRoot = transform.localPosition;
            initialPlug = bathPlug.localPosition;
            initialWater = waterSurface.localPosition;
            transformsCaptured = true;
        }

        private bool InitializeSceneState()
        {
            CaptureInitialTransforms();
            if (!transformsCaptured || !HasValidReferences())
            {
                Debug.LogError("Bathtub puzzle: assign distinct Plug, Water Surface and two ParticleSystems inside this BathroomBathtub root.", this);
                return false;
            }
            if (sceneStateCaptured) return true;
            if (waterTargetLocalY < initialWater.y)
            {
                Debug.LogError("Bathtub puzzle: Water Target Local Y must be at or above the initial water level.", this);
                return false;
            }
            // Save restore runs in Start, after other components' Awake/OnEnable
            // have applied their initial collision policies (including OK Reveal).
            colliders = GetComponentsInChildren<Collider>(true);
            colliderWasEnabled = new bool[colliders.Length];
            for (int i = 0; i < colliders.Length; i++) colliderWasEnabled[i] = colliders[i].enabled;
            firstInitiallyPlaying = firstWaterStream.isPlaying || firstWaterStream.main.playOnAwake;
            secondInitiallyPlaying = secondWaterStream.isPlaying || secondWaterStream.main.playOnAwake;
            plugReveal = bathPlug.GetComponent<Hand3DOKRevealable>();
            sceneStateCaptured = true;
            return true;
        }

        public void StartSequence()
        {
            if (!isActiveAndEnabled || phase != Phase.Idle || !InitializeSceneState()) return;
            Enter(Phase.Plug);
        }

        private void Update() => Tick(Time.deltaTime);
        private void Tick(float deltaTime)
        {
            if (deltaTime <= 0f || phase == Phase.Idle || phase == Phase.Completed) return;
            if (!HasValidReferences()) { Debug.LogError("Bathtub puzzle interrupted: a required child reference was lost.", this); phase = Phase.Idle; return; }
            elapsed += deltaTime;
            switch (phase)
            {
                case Phase.Plug:
                    bathPlug.localPosition = WithY(initialPlug, Mathf.Lerp(initialPlug.y, plugTargetLocalY, Blend(plugMoveDuration)));
                    if (Finished(plugMoveDuration))
                    {
                        firstWaterStream.Stop(false, ParticleSystemStopBehavior.StopEmitting);
                        Enter(Phase.Water);
                    }
                    break;
                case Phase.Water:
                    waterSurface.localPosition = WithY(initialWater, Mathf.Lerp(initialWater.y, waterTargetLocalY, Blend(waterRiseDuration)));
                    if (Finished(waterRiseDuration))
                    {
                        secondWaterStream.Stop(false, ParticleSystemStopBehavior.StopEmitting);
                        if (sinkDelay > 0f) Enter(Phase.Delay); else BeginSink();
                    }
                    break;
                case Phase.Delay:
                    if (Finished(sinkDelay)) BeginSink();
                    break;
                case Phase.Sink:
                    transform.localPosition = WithY(initialRoot, initialRoot.y - Mathf.Max(0f, sinkDistance) * Blend(sinkDuration));
                    if (Finished(sinkDuration)) Enter(Phase.FinalMove);
                    break;
                case Phase.FinalMove:
                    transform.localPosition = new Vector3(initialRoot.x, initialRoot.y - Mathf.Max(0f, sinkDistance),
                        initialRoot.z - Mathf.Max(0f, finalNegativeZOffset) * Blend(finalMoveDuration));
                    if (Finished(finalMoveDuration))
                    {
                        Enter(Phase.Completed);
                        onCompleted.Invoke();
                    }
                    break;
            }
        }

        private float Blend(float duration) => Mathf.SmoothStep(0f, 1f, duration <= 0f ? 1f : Mathf.Clamp01(elapsed / duration));
        private bool Finished(float duration) => elapsed >= Mathf.Max(0f, duration);
        private static Vector3 WithY(Vector3 position, float y) => new Vector3(position.x, y, position.z);
        private void Enter(Phase value) { phase = value; elapsed = 0f; }
        private void BeginSink() { SetColliders(true); Enter(Phase.Sink); }

        private void SetColliders(bool disable)
        {
            for (int i = 0; i < colliders.Length; i++)
            {
                var collider = colliders[i];
                if (collider == null || !collider.transform.IsChildOf(transform) || System.Array.IndexOf(excludedColliders, collider) >= 0) continue;
                bool enabled = !disable && colliderWasEnabled[i];
                if (collider.enabled != enabled) collider.enabled = enabled;
            }
        }

        public void RestoreCompletedState(bool completed)
        {
            if (!InitializeSceneState()) return;
            Enter(completed ? Phase.Completed : Phase.Idle);
            bathPlug.localPosition = completed ? WithY(initialPlug, plugTargetLocalY) : initialPlug;
            waterSurface.localPosition = completed ? WithY(initialWater, waterTargetLocalY) : initialWater;
            transform.localPosition = completed ? new Vector3(initialRoot.x, initialRoot.y - Mathf.Max(0f, sinkDistance),
                initialRoot.z - Mathf.Max(0f, finalNegativeZOffset)) : initialRoot;
            // Reuse the existing silent API; never replay OnRevealed/StartSequence on load.
            if (plugReveal != null) plugReveal.RestorePermanentState(completed);
            // Apply root collision policy last: a revealed plug must not re-enable
            // its own physical collider inside the completed, sunken bathtub.
            SetColliders(completed);
            // Clear is only used for a silent restore, where no old particles may remain visible.
            RestoreStream(firstWaterStream, !completed && firstInitiallyPlaying);
            RestoreStream(secondWaterStream, !completed && secondInitiallyPlaying);
        }

        private static void RestoreStream(ParticleSystem stream, bool play)
        {
            stream.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (play && stream.gameObject.activeInHierarchy) stream.Play(false);
        }
    }
}
