using System;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Riplax
{
    public class SensorySystem : MonoBehaviour
    {
        public float visionReactionRange = 6f;
        public float visionSector = 45f;
        public float noiseReactionRange = 3f;
        public float attackRange = 0.2f;
        
        // Contexts and components
        public IEnemyContext2D EnemyContext { get; private set; }
        public WorldContext2D World { get; private set; }
        public Collider2D Collider { get; private set; }
        
        // Public information
        public bool PlayerInSight => _playerInSight;
        public bool PlayerAudible => _playerAudible;
        public bool PlayerOnTop => _playerOnTop;
        public bool PlayerCollision => _playerCollision;
        public bool EnemyCollision => _enemyCollision;

        // Sensory triggers
        private bool _playerInSight;
        private bool _playerAudible;
        private bool _playerOnTop;
        private bool _playerCollision;
        private bool _enemyCollision;
        

        private void Awake()
        {
            Collider = GetComponent<Collider2D>();
            EnemyContext = GetComponent<IEnemyContext2D>();
            World = FindFirstObjectByType<WorldContext2D>();
        }
        
        public bool IsPlayerVisible()
        {
            var hit = Physics2D.Linecast(Collider.bounds.center, World.PlayerPosition, World.occluderLayers);
            return !hit.collider;
        }
        
        public bool PlayerInRadius(float radius) => Physics2D.OverlapCircle(Collider.bounds.center, radius, World.playerLayer);

        public bool IsPlayerInVisionSector(float sectorAngleDeg)
        {
            Vector2 toPlayer = World.PlayerPosition - Collider.bounds.center;
            Vector2 lookDirection = Mathf.Sign(transform.localScale.x) > 0 ? Vector2.right : Vector2.left;
            return Vector2.Angle(lookDirection, toPlayer) <= sectorAngleDeg / 2f;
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

        #region Gizmos
        #if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (EnemyContext?.IsDead() ?? false) return;
            if (!Collider) Collider = GetComponent<Collider2D>();
        
            // Vision sector
            var eyePos = Collider.bounds.center;
            var lookDir = Mathf.Sign(transform.localScale.x) > 0 ? Vector3.right : Vector3.left;
            var halfAngle = visionSector / 2f;
    
            var leftEdge = Quaternion.Euler(0, 0, halfAngle) * lookDir * visionReactionRange;
            var rightEdge = Quaternion.Euler(0, 0, -halfAngle) * lookDir * visionReactionRange;
    
            Gizmos.color = Color.red;
            Gizmos.DrawLine(eyePos, eyePos + leftEdge);
            Gizmos.DrawLine(eyePos, eyePos + rightEdge);
            Handles.color = new Color(1f, 0f, 0f, 0.1f);
            Handles.DrawSolidArc(eyePos, Vector3.forward, rightEdge.normalized, visionSector, visionReactionRange);
    
            // Noise range
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(Collider.bounds.center, noiseReactionRange);
        }
        #endif
        #endregion
    }
}