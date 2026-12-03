using System;
using BuyucuArena.Combat;
using BuyucuArena.Networking;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace BuyucuArena.Player
{
    [RequireComponent(typeof(NetworkPlayerMotor))]
    public sealed class PlayerCombat : NetworkBehaviour
    {
        [SerializeField] private CombatSettings settings;

        public readonly SyncVar<int> Health = new();
        public readonly SyncVar<int> Stocks = new();
        public readonly SyncVar<bool> IsProtected = new();
        public event Action<HitInfo, DamageResult> OnHitClient;

        private Combat.Health _health;
        private NetworkPlayerMotor _motor;
        private PlayerSpawner _spawner;
        private int _spawnStocks;

        /// <summary>Called by the server spawner before Spawn, so initial SyncVars are ready for observers.</summary>
        public void PrepareServerSpawn(PlayerSpawner spawner, int stocks)
        {
            _spawner = spawner;
            _spawnStocks = stocks;
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            _motor = GetComponent<NetworkPlayerMotor>();
            _health = new Combat.Health(settings.MaxHealth);
            Health.Value = _health.Current;
            Stocks.Value = _spawnStocks;
            ServerStartSpawnProtection();
            TimeManager.OnTick += OnServerTick;
        }

        public override void OnStopServer()
        {
            TimeManager.OnTick -= OnServerTick;
            _health = null;
            base.OnStopServer();
        }

        [Server]
        public void ServerStartSpawnProtection()
        {
            uint now = TimeManager.LocalTick;
            uint ticks = (uint)Math.Ceiling(Math.Max(0f, settings.SpawnProtectionSeconds) / TimeManager.TickDelta);
            _health.SetInvulnerableUntil(now + ticks);
            IsProtected.Value = _health.IsInvulnerable(now);
        }

        private void OnServerTick()
        {
            if (IsServerStarted && _health != null && IsProtected.Value && !_health.IsInvulnerable(TimeManager.LocalTick))
                IsProtected.Value = false;
        }

        [Server]
        public DamageResult ServerApplyHit(HitInfo hit)
        {
            if (_health == null || hit.AttackerClientId == Owner.ClientId)
                return DamageResult.Ignored;

            DamageResult result = _health.ApplyDamage(hit.Damage, TimeManager.LocalTick);
            Health.Value = _health.Current;
            if (result != DamageResult.Ignored)
                _motor.ServerApplyKnockback(hit.Knockback);

            // Send primitive fields because HitInfo is immutable.
            RpcHit(hit.AttackerClientId, hit.Damage, hit.Knockback, hit.SpellId, result);
            if (result == DamageResult.Killed)
                _spawner.ServerHandleDeath(this, hit);
            return result;
        }

        [ObserversRpc]
        private void RpcHit(int attackerClientId, int damage, Vector3 knockback, byte spellId, DamageResult result)
        {
            OnHitClient?.Invoke(new HitInfo(attackerClientId, damage, knockback, spellId), result);
        }
    }
}
