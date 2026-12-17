using System;
using Godot;

namespace Riplax
{
    [GlobalClass]
    public partial class SensorySystem : Node3D
    {
        [Export] public float visionReactionRange = 6f;
        [Export] public float visionSector = 45f;
        [Export(PropertyHint.Range, "0,180")] public float verticalSector = 180f;
        [Export] public bool useProximityArea;
        [Export] public bool useAttackVolume;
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
        private Area3D _proximity;
        private ShapeCast3D _attack;
        public bool InAttackRange { get; private set; }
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

            if (useProximityArea)
            {
                var radius = Mathf.Max(visionReactionRange, Mathf.Max(noiseReactionRange, attackRange));
                _proximity = new Area3D { CollisionLayer = 0, CollisionMask = World.playerLayer };
                _proximity.AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = radius } });
                AddChild(_proximity);
            }

            if (useAttackVolume)
            {
                _attack = new ShapeCast3D
                {
                    Enabled = false, CollisionMask = World.playerLayer, TargetPosition = Vector3.Zero,
                    Shape = new SphereShape3D { Radius = attackRange },
                };
                AddChild(_attack);
            }
        }

        private bool _visible;
        private bool _seen;
        private bool _heard;
        public float Distance { get; private set; }
        public bool Detected => _seen || _heard;
        public bool Noticed => (_seen && !_playerInSight) || (_heard && !_playerAudible);
        public bool Lost => !Detected && (_playerInSight || _playerAudible);
        private float _reactionT;

        internal void UpdateSensors(Vector3 player, float distance, float elapsed)
        {
            Distance = distance;
            _heard = _seen = _visible = InAttackRange = false;
            if (World.IsPlayerDead || (_proximity != null && !_proximity.OverlapsBody(World.player)))
            {
                _reactionT = 0;
                return;
            }
            _heard = Distance <= noiseReactionRange;
            InAttackRange = Distance <= attackRange;
            if (_attack != null && Distance <= attackRange + 2f)
            {
                _attack.ForceShapecastUpdate();
                InAttackRange = false;
                for (var i = 0; i < _attack.GetCollisionCount(); i++)
                    if (_attack.GetCollider(i) == World.player) { InAttackRange = true; break; }
            }
            var local = ToLocal(player);
            var inSector = Distance <= visionReactionRange && InSector(local, visionSector);
            _visible = (inSector || InAttackRange) && CheckVisibility(local);
            _seen = inSector && _visible;
            if (!Detected) _reactionT = 0;
            else if ((_reactionT += elapsed) < _enemy.reactionDelay) _seen = _heard = false;
        }

        private bool CheckVisibility(Vector3 local)
        {
            _ray.CollisionMask = World.occluderLayers;
            _ray.TargetPosition = local;
            _ray.ForceRaycastUpdate();
            return !_ray.IsColliding();
        }

        public bool IsPlayerVisible() => _visible;

        public bool PlayerInRadius(float radius) => Distance <= radius;

        public bool IsPlayerInVisionSector(float sectorAngleDeg) => InSector(ToLocal(World.PlayerPosition), sectorAngleDeg);

        private bool InSector(Vector3 toPlayer, float sectorAngleDeg)
        {
            var horizontal = new Vector2(toPlayer.X, toPlayer.Z).Length();
            return (horizontal < 0.001f || Mathf.Abs(Mathf.Atan2(toPlayer.X, -toPlayer.Z)) <= Mathf.DegToRad(sectorAngleDeg / 2f)) &&
                   Mathf.Abs(Mathf.Atan2(toPlayer.Y, horizontal)) <= Mathf.DegToRad(verticalSector / 2f);
        }

        public bool CanSeePlayer() => _seen;

        public bool CanHearPlayer() => _heard;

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
