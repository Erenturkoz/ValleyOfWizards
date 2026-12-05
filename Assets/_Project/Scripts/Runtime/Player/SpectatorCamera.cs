using System.Collections.Generic;
using BuyucuArena.Match;
using FishNet.Object;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BuyucuArena.Player
{
    /// <summary>
    /// Takes the scene camera when the local player cannot play: follows other players
    /// (click to cycle) while a match runs, or slowly orbits the arena otherwise.
    /// Yields and restores the camera as soon as a live local player exists.
    /// </summary>
    public sealed class SpectatorCamera : MonoBehaviour
    {
        private const float RefreshSeconds = 0.25f;
        private const string CameraTargetName = "CameraTarget";

        [SerializeField] private Vector3 overviewCenter = new Vector3(0f, 1f, 0f);
        [SerializeField] private float overviewDistance = 32f;
        [SerializeField] private float overviewPitch = 35f;
        [SerializeField] private float overviewDegreesPerSecond = 6f;

        public static SpectatorCamera Instance { get; private set; }

        /// <summary>The followed player, or null in the overview.</summary>
        public NetworkObject Target { get; private set; }

        private CinemachineCamera _vcam;
        private CinemachineThirdPersonFollow _follow;
        private Transform _pivot;
        private Transform _restoreTarget;
        private float _restoreDistance;
        private Vector3 _restoreShoulder;
        private float _restoreArm;
        private bool _taken;
        private float _yaw;
        private float _nextRefresh;
        private readonly List<PlayerCombat> _candidates = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            Release();
            if (Instance == this) Instance = null;
        }

        private void LateUpdate()
        {
            var director = MatchDirector.Instance;
            if (director == null || !director.IsClientStarted)
            {
                Release();
                return;
            }

            if (Time.unscaledTime >= _nextRefresh)
            {
                _nextRefresh = Time.unscaledTime + RefreshSeconds;
                RefreshCandidates();
            }

            bool playing = director.Phase.Value == MatchPhase.Playing;
            bool spectatingMatch = playing && director.LocalIsSpectator;
            bool wantOverview = !playing && !HasLiveLocalPlayer();
            if (!spectatingMatch && !wantOverview)
            {
                Release();
                return;
            }

            if (!Acquire())
                return;

            if (spectatingMatch)
                FollowTarget();
            else
            {
                Target = null;
                Overview();
            }
        }

        private bool Acquire()
        {
            if (_taken)
                return _vcam != null;

            if (_vcam == null)
            {
                _vcam = FindAnyObjectByType<CinemachineCamera>();
                if (_vcam == null) return false;
                _follow = _vcam.GetComponent<CinemachineThirdPersonFollow>();
            }

            _restoreTarget = _vcam.Target.TrackingTarget;
            if (_follow != null)
            {
                _restoreDistance = _follow.CameraDistance;
                _restoreShoulder = _follow.ShoulderOffset;
                _restoreArm = _follow.VerticalArmLength;
            }

            if (_pivot == null)
                _pivot = new GameObject("SpectatorPivot").transform;
            _taken = true;
            return true;
        }

        private void Release()
        {
            Target = null;
            if (!_taken)
                return;
            _taken = false;

            if (_vcam == null)
                return;
            if (_follow != null)
            {
                _follow.CameraDistance = _restoreDistance;
                _follow.ShoulderOffset = _restoreShoulder;
                _follow.VerticalArmLength = _restoreArm;
            }

            Transform back = LocalPlayerCameraTarget();
            if (back == null && _restoreTarget != null && _restoreTarget != _pivot)
                back = _restoreTarget;
            if (back != null || _vcam.Target.TrackingTarget == _pivot)
                _vcam.Target.TrackingTarget = back;
            _restoreTarget = null;
        }

        private void FollowTarget()
        {
            if (!IsValidTarget(Target))
                Target = FirstValidTarget();

            if (Target != null && !AnyBlock() && Mouse.current != null)
            {
                if (Mouse.current.leftButton.wasPressedThisFrame) Cycle(1);
                else if (Mouse.current.rightButton.wasPressedThisFrame) Cycle(-1);
            }

            if (Target == null)
            {
                Overview();
                return;
            }

            Transform anchor = FindDeep(Target.transform, CameraTargetName) ?? Target.transform;
            if (_follow != null)
                RestoreFollowShape();
            if (_vcam.Target.TrackingTarget != anchor)
                _vcam.Target.TrackingTarget = anchor;
        }

        private void Overview()
        {
            _yaw += overviewDegreesPerSecond * Time.unscaledDeltaTime;
            _pivot.SetPositionAndRotation(overviewCenter, Quaternion.Euler(overviewPitch, _yaw, 0f));
            if (_follow != null)
            {
                _follow.CameraDistance = overviewDistance;
                _follow.ShoulderOffset = Vector3.zero;
                _follow.VerticalArmLength = 0f;
            }

            if (_vcam.Target.TrackingTarget != _pivot)
                _vcam.Target.TrackingTarget = _pivot;
        }

        private void RestoreFollowShape()
        {
            _follow.CameraDistance = _restoreDistance;
            _follow.ShoulderOffset = _restoreShoulder;
            _follow.VerticalArmLength = _restoreArm;
        }

        private void Cycle(int direction)
        {
            RefreshCandidates();
            var live = LiveTargets();
            if (live.Count == 0) return;
            int index = Target == null ? -1 : live.IndexOf(Target);
            index = index < 0 ? (direction > 0 ? 0 : live.Count - 1)
                : (index + direction + live.Count) % live.Count;
            Target = live[index];
        }

        private NetworkObject FirstValidTarget()
        {
            var live = LiveTargets();
            return live.Count > 0 ? live[0] : null;
        }

        private List<NetworkObject> LiveTargets()
        {
            var result = new List<NetworkObject>(_candidates.Count);
            foreach (var combat in _candidates)
                if (IsLive(combat))
                    result.Add(combat.NetworkObject);
            result.Sort((a, b) => a.ObjectId.CompareTo(b.ObjectId));
            return result;
        }

        private bool IsValidTarget(NetworkObject target)
        {
            if (target == null || !target.IsSpawned) return false;
            var combat = target.GetComponent<PlayerCombat>();
            return IsLive(combat);
        }

        private static bool IsLive(PlayerCombat combat) =>
            combat != null && combat.IsSpawned && !combat.IsTrainingDummy && !combat.IsOwner &&
            combat.Health.Value > 0 && combat.Stocks.Value > 0;

        private void RefreshCandidates()
        {
            _candidates.Clear();
            _candidates.AddRange(FindObjectsByType<PlayerCombat>(FindObjectsInactive.Exclude, FindObjectsSortMode.None));
        }

        private bool HasLiveLocalPlayer()
        {
            foreach (var combat in _candidates)
                if (combat != null && combat.IsSpawned && combat.IsOwner && !combat.IsTrainingDummy)
                    return true;
            return false;
        }

        private Transform LocalPlayerCameraTarget()
        {
            foreach (var combat in _candidates)
            {
                if (combat == null || !combat.IsSpawned || !combat.IsOwner || combat.IsTrainingDummy) continue;
                return FindDeep(combat.transform, CameraTargetName);
            }
            return null;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
                if (child.name == name) return child;
            return null;
        }

        private static bool AnyBlock() => PlayerInputReader.AnyLocalBlock;
    }
}
