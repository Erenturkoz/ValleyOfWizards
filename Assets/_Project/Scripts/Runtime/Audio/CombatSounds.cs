using BuyucuArena.Combat;
using BuyucuArena.Movement;
using BuyucuArena.Player;
using UnityEngine;

namespace BuyucuArena.Audio
{
    /// <summary>Per-player cosmetic subscriptions, independent of graphical root visibility.</summary>
    public sealed class CombatSounds : MonoBehaviour
    {
        private PlayerCombat _combat;
        private PlayerProgression _progression;
        private NetworkPlayerMotor _motor;
        private void OnEnable()
        {
            _combat = GetComponent<PlayerCombat>();
            _progression = GetComponent<PlayerProgression>();
            _motor = GetComponent<NetworkPlayerMotor>();
            if (_combat != null) _combat.OnHitClient += OnHit;
            if (_progression != null) _progression.LevelChangedClient += OnLevel;
            if (_motor != null)
            {
                _motor.LocalJumpStarted += OnJump;
                _motor.LocalDodgeStarted += OnDodge;
                _motor.LocalLanded += OnLand;
            }
        }
        private void OnDisable()
        {
            if (_combat != null) _combat.OnHitClient -= OnHit;
            if (_progression != null) _progression.LevelChangedClient -= OnLevel;
            if (_motor != null)
            {
                _motor.LocalJumpStarted -= OnJump;
                _motor.LocalDodgeStarted -= OnDodge;
                _motor.LocalLanded -= OnLand;
            }
        }
        private void OnHit(HitInfo hit, DamageResult result)
        {
            if (result == DamageResult.Ignored) return;
            if (hit.IsPeriodic && result != DamageResult.Killed) return;
            SoundPlayer.Play(result == DamageResult.Killed ? SoundEvent.PlayerDeath : SoundEvent.PlayerHurt,
                transform.position, _combat.IsOwner);
        }
        private void OnLevel(byte previous, byte next)
        {
            // Client callback only: hosts also receive the server callback. Initial spawn is silent.
            if (next <= previous) return;
            bool owner = _progression.IsOwner;
            SoundPlayer.Play(owner ? SoundEvent.LevelUp : SoundEvent.LevelUpRemote,
                owner ? (Vector3?)null : transform.position);
        }
        private void OnJump(JumpKind kind) => SoundPlayer.Play(SoundEvent.Jump, transform.position, true);
        private void OnDodge() => SoundPlayer.Play(SoundEvent.Dodge, transform.position, true);
        private void OnLand() => SoundPlayer.Play(SoundEvent.Land, transform.position, true);
    }
}
