using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Riplax
{
    [RequireComponent(typeof(IEnemyContext2D))]
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(SensorySystem))]
    [RequireComponent(typeof(DecisionSystem))]
    public class EnemyBehaviour2D : MonoBehaviour
    {
        [Header("Action chains")]
        public List<ActionChain2D> actionChains;

        [Header("Pathfinding")]
        public int maxPathfindingRange;
        public int pathfindingGridExtension;

        [Header("Ground check settings")]
        public float groundCheckDistance = 0.1f;
        
        [Header("Patrolling")] 
        public Transform[] patrolPoints;
        
        [Header("Parameters")]
        public EnemyParameter[] parameters;
        public float jumpForce;

        // Contexts
        public IEnemyContext2D EnemyContext { get; private set; }
        public WorldContext2D World { get; private set; }

        // Actions handling
        private Dictionary<EnemyActionTrigger, List<ActionChain2D>> _actionChains;
        private List<(Func<bool>, EnemyActionTrigger)> _actionTriggers;
        private readonly Queue<EnemyAction2D> _actionsQueue = new();
        private Coroutine _currentCoroutine;
        private EnemyAction2D _currentAction;
        private float _actionT;
        
        // Pathfinding
        private AStar2D AStarInstance { get; set; }
        private AStar2D.Node[][] FieldCache { get; set; }
        
        // Components
        public Animator Animator { get; private set; }
        public AudioSource Audio { get; private set; }
        public Collider2D Collider { get; private set; }
        public Rigidbody2D Rigidbody { get; private set; }
        public SensorySystem Sensors { get; private set; }
        public DecisionSystem DecisionSystem { get; private set; }
        public Vector2 Speed { get; set; }
        
        // Other variables
        private Vector3 _homePosition;
        private bool _jumpRequested;
        private readonly Dictionary<string, float> _currentParamValues = new();

        #region Event functions 
        private void Awake()
        {
            // Components
            Animator = GetComponent<Animator>();
            Audio = GetComponent<AudioSource>();
            Collider = GetComponent<Collider2D>();
            Rigidbody = GetComponent<Rigidbody2D>();
            Sensors = GetComponent<SensorySystem>();
            DecisionSystem = GetComponent<DecisionSystem>();
            EnemyContext = GetComponent<IEnemyContext2D>();
            World = FindFirstObjectByType<WorldContext2D>();
            
            // Variables
            _homePosition = transform.position;
            
            // Actions
            _actionTriggers = CreateTriggerConditions();
            _actionChains = actionChains.GroupBy(c => c.trigger).ToDictionary(g => g.Key, g => g.Select(c => c).ToList());
            
            // A-star cache
            var size = maxPathfindingRange + pathfindingGridExtension;
            FieldCache = new AStar2D.Node[size][];
            for (var i = 0; i < size; i++)
            {
                FieldCache[i] = new AStar2D.Node[size];
                for (var j = 0; j < size; j++)
                    FieldCache[i][j] = new AStar2D.Node { x = i, y = j };
            }
            AStarInstance = new AStar2D(FieldCache);
            
            // Parameters
            foreach (var p in parameters) _currentParamValues[p.parameterName] = p.maxValue;
        }

        private void Update()
        {
            if (EnemyContext.IsDead()) return;
            
            // Handling currently executed action chain
            if (_currentAction)
            {
                _actionT = Mathf.Clamp(_actionT + Time.deltaTime, 0, _currentAction.Timeout);
                
                if (CheckInterruption())
                {
                    ClearActionChain();
                }
            }
        
            // No action chains are in progress, trying to set up a new one
            if (!_currentAction) InitActionChain();
            
            // Parameters handling
            foreach (var p in parameters)
            {
                if (_currentParamValues[p.parameterName] < p.maxValue) 
                    _currentParamValues[p.parameterName] += p.recoverySpeed * Time.deltaTime;
            }
        }
        
        private void FixedUpdate()
        {
            if (Rigidbody.bodyType == RigidbodyType2D.Static) return;
                    
            // Prevent enemies with gravity from controlling Y-speed
            if (Rigidbody.gravityScale > 0) Speed = new Vector2(Speed.x, Rigidbody.linearVelocity.y); 
            
            // Adding jump if requested
            if (_jumpRequested && jumpForce > 0) { Speed = new Vector2(Speed.x, jumpForce); _jumpRequested = false; }
            
            Rigidbody.linearVelocity = Speed;
        }

        private void OnCollisionEnter2D(Collision2D other)
        {
            if (other.gameObject.CompareTag(World.player.tag))
            {
                var playerCollider = other.gameObject.GetComponent<Collider2D>();
                if (playerCollider && playerCollider.bounds.min.y > Collider.bounds.center.y) 
                    Sensors.SetTrigger(SensorySystem.Trigger.PlayerOnTop);
                else 
                    Sensors.SetTrigger(SensorySystem.Trigger.PlayerCollision);
            }
            else if (other.gameObject.CompareTag(World.enemyTag))
            {
                Sensors.SetTrigger(SensorySystem.Trigger.EnemyCollision);
            }
        }
        #endregion
        
        #region Action handling
        private List<(Func<bool>, EnemyActionTrigger)> CreateTriggerConditions() => new()
        {
            (() => World.IsPlayerDead,                                      EnemyActionTrigger.NothingToDo),
            (() => EnemyContext.Exhausted,                                  EnemyActionTrigger.Exhausted),
            (() => EnemyContext.TookDamageInThisFrame,                      EnemyActionTrigger.TookDamage),
            (() => Sensors.PlayerOnTop,                                     EnemyActionTrigger.PlayerOnTop),
            (() => Sensors.PlayerCollision,                                 EnemyActionTrigger.PlayerCollision),
            (() => Sensors.EnemyCollision,                                  EnemyActionTrigger.EnemyCollision),
            (() => Sensors.CanHearPlayer() && !Sensors.PlayerAudible,       EnemyActionTrigger.NoticedPlayerNoise),
            (() => Sensors.CanSeePlayer() && !Sensors.PlayerInSight,        EnemyActionTrigger.NoticedPlayerSight),
            (() => (Sensors.CanSeePlayer() || Sensors.CanHearPlayer()) && Sensors.PlayerInSight, 
                                                                            EnemyActionTrigger.PlayerIsStillNear),
            (() => Sensors.PlayerInSight || Sensors.PlayerAudible,          EnemyActionTrigger.PlayerHasGone),
            (() => !_currentAction,                                         EnemyActionTrigger.NothingToDo),
        };

        private void InitActionChain()
        {
            foreach (var (condition, trigger) in _actionTriggers)
            {
                if (condition())
                {
                    RunActionChain(trigger);
                    break;
                }
            }

            EnemyContext.Exhausted = false;
            EnemyContext.TookDamageInThisFrame = false;
            Sensors.ResetSensoryTriggers();
        }
        
        private void RunActionChain(EnemyActionTrigger trigger)
        {
            if (!_actionChains.TryGetValue(trigger, out var chains)) return;
            
            var chain = DecisionSystem.Pick(chains);
            foreach (var t in chain.actions)
                _actionsQueue.Enqueue(t);

            TryRunNextAction();
        }

        private bool CheckInterruption()
        {
            var newNotice = (Sensors.CanSeePlayer() && !Sensors.PlayerInSight) || (Sensors.CanHearPlayer() && !Sensors.PlayerAudible);
            return (_currentAction.Timeout > 0 && Mathf.Approximately(_actionT, _currentAction.Timeout)) ||
                   ((Sensors.PlayerOnTop || Sensors.PlayerCollision) && _currentAction.InterruptibleByCollision) ||
                   (newNotice && _currentAction.InterruptibleByNotice) ||
                   (EnemyContext.TookDamageInThisFrame && _currentAction.InterruptibleByCollision);
        }
    
        private void ClearActionChain()
        {
            if (_currentCoroutine != null) StopCoroutine(_currentCoroutine);
            if (_currentAction) _currentAction.Break(this);
            _currentCoroutine = null;
            _currentAction = null;
            _actionsQueue.Clear();
        }
        
        private void TryRunNextAction()
        {
            if (_currentCoroutine != null || _actionsQueue.Count == 0) return;
            _currentCoroutine = StartCoroutine(RunCurrentAction());
        }
        
        private IEnumerator RunCurrentAction()
        {
            _actionT = 0;
            _currentAction = _actionsQueue.Dequeue();
            if (!_currentAction.CanExecute(this)) { ClearActionChain(); yield break; }
            yield return _currentAction.Execute(this);
            _currentCoroutine = null;
            _currentAction = null;
            TryRunNextAction();
        }
        #endregion
        
        #region Pathfinding
        /// <summary>
        /// Calculates path to target using A-Star algorithm and returns the next point to move from this path
        /// Returns target position in case of any issue
        /// </summary>
        public Vector3 FindPathToPosition(Vector3 target)
        {
            if (EnemyContext.IsDead()) return transform.position;
            
            var grid = World.grid;
            if (!grid) return target;
            
            var targetCell = grid.WorldToCell(target);
            var enemyCell = grid.WorldToCell(transform.position);
            
            // Find min/max bounds
            var minX = Mathf.Min(targetCell.x, enemyCell.x) - pathfindingGridExtension;
            var maxX = Mathf.Max(targetCell.x, enemyCell.x) + 1 + pathfindingGridExtension;
            var minY = Mathf.Min(targetCell.y, enemyCell.y) - pathfindingGridExtension;
            var maxY = Mathf.Max(targetCell.y, enemyCell.y) + 1 + pathfindingGridExtension;
            
            // Draw grid lines
            #if UNITY_EDITOR
            for (var x = minX; x <= maxX; x++) { Debug.DrawLine(grid.CellToWorld(new Vector3Int(x, minY, 0)), grid.CellToWorld(new Vector3Int(x, maxY, 0)), Color.powderBlue); }
            for (var y = minY; y <= maxY; y++) { Debug.DrawLine(grid.CellToWorld(new Vector3Int(minX, y, 0)), grid.CellToWorld(new Vector3Int(maxX, y, 0)), Color.powderBlue); }
            #endif
            
            var contact = Physics2D.defaultContactOffset;
            for (var x = minX; x < maxX; x++)
            {
                if (x - minX >= FieldCache.Length) return target;
                for (var y = minY; y < maxY; y++)
                {
                    if (y - minY >= FieldCache[x - minX].Length) return target;
                    
                    var cellCenter = grid.CellToWorld(new Vector3Int(x, y, 0)) + grid.cellSize * 0.5f;
                    var r = Mathf.Clamp(grid.cellSize.x * 0.5f - contact - 0.002f, grid.cellSize.x * 0.25f, grid.cellSize.x * 0.45f);
                    
                    var node = FieldCache[x - minX][y - minY];
                    node.x = x - minX; node.y = y - minY;
                    node.g = 0; node.h = 0;
                    node.parent = null;
                    
                    node.o = Physics2D.OverlapCircle(cellCenter, r, World.occluderLayers);
                    if (!node.o && Rigidbody.gravityScale != 0)
                        node.o = !Physics2D.OverlapCircle(cellCenter, r * 3, World.occluderLayers);
                    
                    #if UNITY_EDITOR
                    if (node.o)
                    {
                        var bl = grid.CellToWorld(new Vector3Int(x, y, 0));
                        var tr = bl + grid.cellSize;
                        Debug.DrawLine(bl, tr, Color.red);
                        Debug.DrawLine(new Vector3(tr.x, bl.y), new Vector3(bl.x, tr.y), Color.red);
                    }
                    #endif
                }
            }

            var s = FieldCache[enemyCell.x - minX][enemyCell.y - minY];
            var tgt = FieldCache[targetCell.x - minX][targetCell.y - minY];
            s.o = false;
            tgt.o = false;
            
            // Try finding a path to target and highlight it
            if (!AStarInstance.TryFindPath(maxY - minY, maxX - minX, tgt, s, out var path)) 
                return target;
            
            // Draw path
            #if UNITY_EDITOR
            for (var i = 0; i < path.Count - 1; i++)
            {
                var from = grid.CellToWorld(new Vector3Int(path[i].x + minX, path[i].y + minY, 0)) + grid.cellSize * 0.5f;
                var to = grid.CellToWorld(new Vector3Int(path[i + 1].x + minX, path[i + 1].y + minY, 0)) + grid.cellSize * 0.5f;
                Debug.DrawLine(from, to, Color.green);
            }
            #endif

            if (path.Count < 2) return target;
            var next = path[1];
            return grid.CellToWorld(new Vector3Int(next.x + minX, next.y + minY, 0)) + grid.cellSize * 0.5f;
        }
        #endregion
        
        #region Auxiulary finctions
        public bool IsGrounded()
        {
            var bounds = Collider.bounds;
            var origin = new Vector2(bounds.center.x, bounds.min.y);
            return Physics2D.Raycast(origin, Vector2.down, groundCheckDistance, World.groundLayer);
        }

        public void RequestJump()
        {
            _jumpRequested = true;
        }
        
        public void TurnToHome() => TurnTo(_homePosition);
        
        public bool IsNearHome() => Vector3.Distance(transform.position, _homePosition) < 0.1f;
        
        public void TurnTo(Vector3 t)
        {
            var dx = t.x - transform.position.x;
            if (Mathf.Abs(dx) < 0.01f) return;

            var scaleX = Mathf.Abs(transform.localScale.x) * Mathf.Sign(dx);
            transform.localScale = new Vector3(scaleX, transform.localScale.y, transform.localScale.z);
        }
        
        public IEnumerator TurnToWithDelay(Vector3 t, float delay)
        {
            yield return new WaitForSeconds(delay);
            TurnTo(t);
        }

        public bool TryGetParamValue(string paramName, out float currentValue)
        {
            foreach (var p in parameters)
            {
                if (p.parameterName != paramName) continue;
                currentValue = _currentParamValues[p.parameterName];
                return true;
            }

            currentValue = 0;
            return false;
        }
        
        public bool TryGetParamMaxValue(string paramName, out float maxValue)
        {
            foreach (var p in parameters)
            {
                if (p.parameterName != paramName) continue;
                maxValue = p.maxValue;
                return true;
            }

            maxValue = 0;
            return false;
        }

        public bool TrySetParamValue(string paramName, float currentValue)
        {
            foreach (var p in parameters)
            {
                if (p.parameterName != paramName) continue;
                _currentParamValues[p.parameterName] = currentValue;
                return true;
            }

            return false;
        }
        
        public bool TryDeductFromParam(string paramName, float delta)
        {
            foreach (var p in parameters)
            {
                if (p.parameterName != paramName) continue;
                _currentParamValues[p.parameterName] -= delta;
                return true;
            }

            return false;
        }
        #endregion

        #region Gizmos
        private GUIStyle _qStyle;
        private StringBuilder _qSb;
        private void OnDrawGizmos()
        {
            if (EnemyContext?.IsDead() ?? false) return;
            
            _qStyle ??= new GUIStyle(EditorStyles.boldLabel)
            {
                normal = { textColor = Color.violet },
                fontSize = 16,
                alignment = TextAnchor.UpperLeft,
                richText = false
            };
            
            _qSb ??= new StringBuilder();
            _qSb.Clear();
            _qSb.AppendFormat("Q: {0}, Current: {1}\n", _actionsQueue.Count, _currentAction?.ToString() ?? "No actions");
            foreach (var a in _actionsQueue.Take(5)) _qSb.AppendLine(a.ToString());

            var offset = new Vector3(0, 3f * World?.grid?.cellSize.y ?? 1, 0);
            Handles.Label(transform.position + offset, _qSb.ToString(), _qStyle);
        }
        #endregion
    }
}