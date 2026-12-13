using System;
using System.Collections.Generic;
using BuyucuArena.Match;
using BuyucuArena.UI;
using FishNet.Object;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BuyucuArena.Player
{
    /// <summary>
    /// Takes the scene camera when the local player cannot play: follows other players
    /// (click to cycle) while a match runs, holds a fixed overview in Lobby/Countdown (lobby showcase),
    /// or slowly orbits the arena otherwise.
    /// Never holds the camera while a live local player exists; hands the target back
    /// to the local player's CameraTarget and never leaves it null.
    /// </summary>
    public sealed class SpectatorCamera : MonoBehaviour
    {
        private const float RefreshSeconds = 0.25f;
        private const string CameraTargetName = "CameraTarget";
        private static readonly Comparison<NetworkObject> ByObjectId = (a, b) => a.ObjectId.CompareTo(b.ObjectId);

        [SerializeField] private Vector3 overviewCenter = new Vector3(0f, 1f, 0f);
        [SerializeField] private float overviewDistance = 32f;
        [SerializeField] private float overviewPitch = 35f;
        [SerializeField] private float overviewDegreesPerSecond = 6f;

        /// <summary>Fixed overview yaw while the lobby showcase is visible (Lobby and Countdown).</summary>
        public const float LobbyOverviewYaw = 0f;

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
        private bool _blockedLastFrame;
        private int _lastTargetId = -1;
        private PlayerCombat _targetCombat;
        private Transform _anchor;
        private readonly List<PlayerCombat> _candidates = new();
        private readonly List<NetworkObject> _live = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (_taken)
            {
                RestoreFollowShape();
                TryHandBack();
            }
            if (_pivot != null) Destroy(_pivot.gameObject);
            if (Instance == this) Instance = null;
        }

        private void LateUpdate()
        {
            bool blocked = PlayerInputReader.AnyLocalBlock || PlayerInputReader.TreeOpen;
            bool clickAllowed = !blocked && !_blockedLastFrame;
            _blockedLastFrame = blocked;

            var director = MatchDirector.Instance;
            if (director == null || !director.IsClientStarted)
            {
                SetTarget(null);
                if (_taken) ReleaseStep();
                return;
            }

            bool playing = director.Phase.Value == MatchPhase.Playing;
            LocalPlayerState(director, out bool hasLocal, out bool hasLive);
            bool spectatingMatch = playing && director.LocalIsSpectator && !hasLive;
            bool wantOverview = !playing && !hasLive;

            if (!spectatingMatch && !wantOverview)
            {
                SetTarget(null);
                if (_taken) ReleaseStep();
                return;
            }

            if (!_taken)
            {
                if (!Acquire()) return;
                RefreshCandidates();
            }
            else if (Time.unscaledTime >= _nextRefresh)
                RefreshCandidates();

            if (spectatingMatch)
                FollowTarget(clickAllowed);
            else
            {
                SetTarget(null);
                bool showcase = director.Phase.Value == MatchPhase.Lobby || director.Phase.Value == MatchPhase.Countdown;
                if (showcase) _yaw = LobbyOverviewYaw;
                Overview(!showcase, showcase);
            }
        }

        private bool Acquire()
        {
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

        private void ReleaseStep()
        {
            RestoreFollowShape();
            if (TryHandBack())
                _taken = false;
        }

        private bool TryHandBack()
        {
            if (_vcam == null) return true;

            Transform current = _vcam.Target.TrackingTarget;
            if (current != null && current != _pivot)
                return true;

            Transform local = LocalCameraTarget(out bool hasLocal);
            if (local != null)
            {
                _vcam.Target.TrackingTarget = local;
                return true;
            }

            if (hasLocal)
                return false;

            if (_restoreTarget != null && _restoreTarget != _pivot)
                _vcam.Target.TrackingTarget = _restoreTarget;
            return true;
        }

        private void FollowTarget(bool clickAllowed)
        {
            if (!IsValidTarget())
                SetTarget(NextLiveAfter(_lastTargetId));

            if (Target != null && clickAllowed && Mouse.current != null)
            {
                if (Mouse.current.leftButton.wasPressedThisFrame) Cycle(1);
                else if (Mouse.current.rightButton.wasPressedThisFrame) Cycle(-1);
            }

            if (Target == null)
            {
                Overview(false, false);
                return;
            }

            RestoreFollowShape();
            if (_vcam.Target.TrackingTarget != _anchor)
                _vcam.Target.TrackingTarget = _anchor;
        }

        private void Overview(bool advance, bool lobby)
        {
            if (advance)
                _yaw += overviewDegreesPerSecond * Time.unscaledDeltaTime;
            // In the lobby the arc of showcase Mages is centred on screen, between the two card columns.
            Vector3 center = lobby
                ? overviewCenter + new Vector3(LobbyShowcaseLayout.Anchor.x, 0f, LobbyShowcaseLayout.Anchor.y)
                : overviewCenter;
            _pivot.SetPositionAndRotation(center, Quaternion.Euler(overviewPitch, _yaw, 0f));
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
            if (_follow == null) return;
            _follow.CameraDistance = _restoreDistance;
            _follow.ShoulderOffset = _restoreShoulder;
            _follow.VerticalArmLength = _restoreArm;
        }

        private void Cycle(int direction)
        {
            RefreshCandidates();
            if (_live.Count == 0) return;
            int index = Target == null ? -1 : _live.IndexOf(Target);
            index = index < 0 ? (direction > 0 ? 0 : _live.Count - 1)
                : (index + direction + _live.Count) % _live.Count;
            SetTarget(_live[index]);
        }

        private void SetTarget(NetworkObject target)
        {
            if (target == Target && (target == null || _anchor != null)) return;
            Target = target;
            if (target == null)
            {
                _targetCombat = null;
                _anchor = null;
                return;
            }

            _lastTargetId = target.ObjectId;
            _targetCombat = target.GetComponent<PlayerCombat>();
            _anchor = FindDeep(target.transform, CameraTargetName) ?? target.transform;
        }

        private NetworkObject NextLiveAfter(int lastId)
        {
            if (_live.Count == 0) return null;
            foreach (var candidate in _live)
                if (candidate.ObjectId > lastId) return candidate;
            return _live[0];
        }

        private bool IsValidTarget() =>
            Target != null && Target.IsSpawned && IsLive(_targetCombat);

        private static bool IsLive(PlayerCombat combat) =>
            combat != null && combat.IsSpawned && !combat.IsTrainingDummy && !combat.IsOwner &&
            combat.Health.Value > 0 && combat.Stocks.Value > 0;

        private void RefreshCandidates()
        {
            _nextRefresh = Time.unscaledTime + RefreshSeconds;
            _candidates.Clear();
            _candidates.AddRange(FindObjectsByType<PlayerCombat>(FindObjectsInactive.Exclude, FindObjectsSortMode.None));
            _live.Clear();
            foreach (var combat in _candidates)
                if (IsLive(combat))
                    _live.Add(combat.NetworkObject);
            _live.Sort(ByObjectId);
        }

        private static void LocalPlayerState(MatchDirector director, out bool hasLocal, out bool hasLive)
        {
            hasLocal = false;
            hasLive = false;
            var connection = director.ClientManager != null ? director.ClientManager.Connection : null;
            if (connection == null) return;
            foreach (var obj in connection.Objects)
            {
                if (obj == null || !obj.IsSpawned) continue;
                var combat = obj.GetComponent<PlayerCombat>();
                if (combat == null || combat.IsTrainingDummy) continue;
                hasLocal = true;
                if (combat.Health.Value > 0 && combat.Stocks.Value > 0) hasLive = true;
            }
        }

        private Transform LocalCameraTarget(out bool hasLocal)
        {
            hasLocal = false;
            var director = MatchDirector.Instance;
            var connection = director != null && director.ClientManager != null ? director.ClientManager.Connection : null;
            if (connection == null) return null;
            foreach (var obj in connection.Objects)
            {
                if (obj == null || !obj.IsSpawned) continue;
                var combat = obj.GetComponent<PlayerCombat>();
                if (combat == null || combat.IsTrainingDummy) continue;
                hasLocal = true;
                var anchor = FindDeep(obj.transform, CameraTargetName);
                if (anchor != null) return anchor;
            }
            return null;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindDeep(root.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }
    }
}
