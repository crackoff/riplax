using System;
using Godot;

namespace Riplax
{
    [GlobalClass]
    public partial class SensorySystem : Node3D
    {
        [Export] public float visionReactionRange = 6f;
        [Export] public float visionSector = 45f;
        [Export] public float noiseReactionRange = 3f;
        [Export] public float attackRange = 1.2f;

        public WorldContext3D World => _enemy.World;
        public bool PlayerInSight => _playerInSight;
        public bool PlayerAudible => _playerAudible;
        public bool PlayerOnTop => _playerOnTop;
        public bool PlayerCollision => _playerCollision;
        public bool EnemyCollision => _enemyCollision;

        private EnemyBehaviour3D _enemy;
        private RayCast3D _ray;
        private bool _playerInSight;
        private bool _playerAudible;
        private bool _playerOnTop;
        private bool _playerCollision;
        private bool _enemyCollision;

        public override void _Ready()
        {
            _enemy = GetParent<EnemyBehaviour3D>();
            _ray = new RayCast3D { Enabled = false };
            _ray.AddException(_enemy);
            AddChild(_ray);
        }

        public bool IsPlayerVisible()
        {
            _ray.CollisionMask = World.occluderLayers;
            _ray.TargetPosition = ToLocal(World.PlayerPosition);
            _ray.ForceRaycastUpdate();
            return !_ray.IsColliding();
        }

        public bool PlayerInRadius(float radius) => GlobalPosition.DistanceSquaredTo(World.PlayerPosition) <= radius * radius;

        public bool IsPlayerInVisionSector(float sectorAngleDeg)
        {
            var toPlayer = ToLocal(World.PlayerPosition);
            return Mathf.Abs(Mathf.Atan2(toPlayer.X, -toPlayer.Z)) <= Mathf.DegToRad(sectorAngleDeg / 2f);
        }

        public bool CanSeePlayer() => PlayerInRadius(visionReactionRange) && IsPlayerInVisionSector(visionSector) && IsPlayerVisible();

        public bool CanHearPlayer() => PlayerInRadius(noiseReactionRange);

        public void SetTrigger(Trigger t)
        {
            switch (t)
            {
                case Trigger.EnemyCollision:
                    _enemyCollision = true;
                    break;
                case Trigger.PlayerCollision:
                    _playerCollision = true;
                    break;
                case Trigger.PlayerOnTop:
                    _playerOnTop = true;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(t), t, null);
            }
        }

        public void ResetSensoryTriggers()
        {
            _playerOnTop = false;
            _playerCollision = false;
            _enemyCollision = false;
            _playerAudible = CanHearPlayer();
            _playerInSight = CanSeePlayer();
        }

        public enum Trigger
        {
            PlayerCollision,
            EnemyCollision,
            PlayerOnTop,
        }
    }
}
