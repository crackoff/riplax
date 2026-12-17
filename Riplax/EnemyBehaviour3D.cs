using System;
using System.Collections;
using System.Collections.Generic;
using Godot;
using Interrupt = Riplax.EnemyAction3D.Interrupt;

namespace Riplax
{
    public partial class EnemyBehaviour3D : CharacterBody3D
    {
        [Export] public WorldContext3D World { get; set; }
        [Export] public ActionChain3D[] actionChains = [];
        [Export] public Node3D[] patrolPoints = [];
        [Export] public EnemyParameter[] parameters = [];
        [Export] public float jumpForce = 6f;
        [Export] public bool flying;

        [ExportGroup("Pathfinding")]
        [Export] public float repathDistance = 0.5f;
        [Export] public float repathInterval = 0.25f;

        [Export] public float stuckTime;
        [Export] public int stuckRetries = 1;

        [ExportGroup("Decisions")]
        [Export] public int randomSeed;
        [Export] public Godot.Collections.Array<EnemyActionTrigger> triggerPriorities = new();
        [Export] public float decisionInterval;
        [Export] public float farDistance;
        [Export] public float farInterval = 0.5f;
        [Export] public float sleepDistance;
        [Export] public float memoryTime;
        [Export] public float reactionDelay;
        [Export] public float communicationRange;
        [Export] public bool investigateSounds;
        [Export] public float leashDistance;
        [Export(PropertyHint.Range, "0,1,0.01")] public float aggression = 1;

        [Signal] public delegate void ActionEndedEventHandler(EnemyAction3D action, EnemyActionState state);

        // Contexts
        public IEnemyContext3D EnemyContext { get; private set; }

        // Actions handling
        private readonly Dictionary<EnemyActionTrigger, List<ActionChain3D>> _actionChains = new();
        private List<(Func<bool>, EnemyActionTrigger)> _actionTriggers;
        private readonly Queue<EnemyAction3D> _actionsQueue = new();
        private IEnumerator _currentCoroutine;
        private EnemyAction3D _currentAction;
        public EnemyAction3D CurrentAction => _currentAction;
        public float ActionTime { get; private set; }
        public float Delta { get; private set; }

        public EnemyActionState ActionState { get; private set; }
        public Random Random { get; private set; }
        public Vector3 LastKnownPosition { get; private set; }
        public Vector3 SoundPosition { get; private set; }
        public bool RemembersPlayer => _memoryUntil > _time;
        public Vector3 PursuitTarget => memoryTime > 0 && !Sensors.Detected ? LastKnownPosition :
            flying ? World.PlayerPosition : World.player.GlobalPosition;

        private readonly List<ActionChain3D> _available = new();
        private readonly Dictionary<EnemyAction3D, double> _cooldowns = new();
        private double _time;
        private double _memoryUntil;
        private float _decisionT;
        private float _elapsed;
        private bool _sound;
        private bool _urgent;
        private bool _handlingHit;
        private bool _unreachable;
        private bool _detected;
        private bool _sleeping;
        private bool _avoidance;
        private ReturnHomeAction _returnHome;

        // Components
        public AnimationNodeStateMachinePlayback Animator { get; private set; }
        public AudioStreamPlayer3D Audio { get; private set; }
        public SensorySystem Sensors { get; private set; }
        public DecisionSystem DecisionSystem { get; private set; }
        public NavigationAgent3D Agent { get; private set; }
        public Vector3 Speed { get; set; }

        // Other variables
        public Vector3 HomePosition { get; private set; }
        private bool _jumpRequested;
        private bool _playerContact;
        private bool _topContact;
        private bool _enemyContact;
        private readonly Dictionary<string, float> _currentParamValues = new();

        #region Event functions
        public override void _Ready()
        {
            var tree = GetNodeOrNull<AnimationTree>("AnimationTree");
            Animator = tree?.Get("parameters/playback").As<AnimationNodeStateMachinePlayback>();
            Audio = GetNodeOrNull<AudioStreamPlayer3D>("Audio");
            Sensors = GetNode<SensorySystem>("Sensors");
            DecisionSystem = GetNode<DecisionSystem>("DecisionSystem");
            Agent = GetNodeOrNull<NavigationAgent3D>("Agent");
            EnemyContext = (IEnemyContext3D)this;
            HomePosition = GlobalPosition;
            Random = randomSeed == 0 ? new Random() : new Random(randomSeed);
            DecisionSystem.Enemy = this;
            _decisionT = decisionInterval * (GetInstanceId() % 31) / 31f;
            if (leashDistance > 0) _returnHome = new ReturnHomeAction { timeoutSec = 30 };
            if (investigateSounds) World.Noise += OnNoise;
            if (communicationRange > 0) World.Alert += OnAlert;
            if (Agent != null)
            {
                _avoidance = Agent.AvoidanceEnabled;
                Agent.LinkReached += OnLinkReached;
                Agent.VelocityComputed += OnVelocityComputed;
            }
            if (flying) MotionMode = MotionModeEnum.Floating;

            _actionTriggers = CreateTriggerConditions();
            for (var i = triggerPriorities.Count - 1; i >= 0; i--)
            {
                var trigger = triggerPriorities[i];
                var j = _actionTriggers.FindLastIndex(t => t.Item2 == trigger);
                if (j < 0) continue;
                var item = _actionTriggers[j];
                _actionTriggers.RemoveAt(j);
                _actionTriggers.Insert(0, item);
            }

            foreach (var c in actionChains)
            {
                if (c == null || c.actions.Length == 0) continue;
                if (!_actionChains.TryGetValue(c.trigger, out var chains)) _actionChains[c.trigger] = chains = new();
                chains.Add(c);
            }

            foreach (var p in parameters) _currentParamValues[p.parameterName] = p.maxValue;
        }

        public override void _ExitTree()
        {
            if (IsInstanceValid(World))
            {
                World.Noise -= OnNoise;
                World.Alert -= OnAlert;
            }
            if (_currentAction != null) ClearActionChain();
        }

        private void OnNoise(Vector3 position, float intensity)
        {
            if (GlobalPosition.DistanceTo(position) > Sensors.noiseReactionRange * intensity) return;
            SoundPosition = position;
            _sound = _urgent = true;
        }

        private void OnAlert(EnemyBehaviour3D sender, Vector3 position)
        {
            if (sender == this || _detected || GlobalPosition.DistanceTo(sender.GlobalPosition) > sender.communicationRange) return;
            SoundPosition = position;
            _sound = _urgent = true;
        }

        public override void _PhysicsProcess(double delta)
        {
            if (EnemyContext.IsDead())
            {
                ClearActionChain();
                if (Agent != null) Agent.AvoidanceEnabled = false;
                Velocity = Vector3.Zero;
                showGizmos = false;
                DrawGizmos();
                SetPhysicsProcess(false);
                return;
            }

            Delta = (float)delta;
            _time += delta;
            _elapsed += Delta;
            _decisionT -= Delta;
            if (_currentAction != null)
            {
                ActionTime += Delta;
                if (_currentAction.Timeout > 0 && ActionTime >= _currentAction.Timeout)
                    ClearActionChain(EnemyActionState.Failed);
            }

            var urgent = EnemyContext.TookDamageInThisFrame || Sensors.PlayerOnTop;
            if (_decisionT <= 0 || _urgent || (urgent && !_handlingHit))
            {
                _urgent = false;
                var player = World.PlayerPosition;
                var distance = Sensors.GlobalPosition.DistanceTo(player);
                _decisionT = farDistance > 0 && distance > farDistance ? farInterval : decisionInterval;
                var sleep = sleepDistance > 0 && distance > sleepDistance && !_sound && !EnemyContext.TookDamageInThisFrame;
                if (sleep != _sleeping)
                {
                    _sleeping = sleep;
                    if (sleep)
                    {
                        ClearActionChain();
                        Velocity = Vector3.Zero;
                        if (_label != null) _label.Visible = _lines.Visible = false;
                    }
                    if (Agent != null) Agent.AvoidanceEnabled = !sleep && _avoidance;
                }
                if (!_sleeping) Decide(player, distance);
                _handlingHit = EnemyContext.TookDamageInThisFrame || Sensors.PlayerOnTop;
                _elapsed = 0;
            }
            if (_sleeping) return;
            RunCurrentAction();
            if (showGizmos || _label != null && _label.Visible) DrawGizmos();

            foreach (var p in parameters)
            {
                if (_currentParamValues[p.parameterName] < p.maxValue)
                    _currentParamValues[p.parameterName] = Mathf.Min(p.maxValue, _currentParamValues[p.parameterName] + p.recoverySpeed * Delta);
            }

            _awaitingVelocity = Agent != null && Agent.AvoidanceEnabled && _link == null && !Speed.IsZeroApprox();
            if (_awaitingVelocity) Agent.Velocity = Speed;
            else
            {
                if (Agent != null && Agent.AvoidanceEnabled) Agent.Velocity = Vector3.Zero;
                Move(Speed);
            }
        }

        private void OnVelocityComputed(Vector3 v)
        {
            if (!_awaitingVelocity) return;
            _awaitingVelocity = false;
            Move(v);
        }

        private void Move(Vector3 v)
        {
            if (!flying && _link == null) v.Y = _jumpRequested ? jumpForce : Velocity.Y + GetGravity().Y * Delta;
            _jumpRequested = false;
            Velocity = v;
            MoveAndSlide();
            if (_link != null && _linkT >= _link.duration)
            {
                _link = null;
                _hasPath = false;
                Velocity = Vector3.Zero;
            }

            var player = false;
            var top = false;
            var enemy = false;
            if (IsOnWall() || IsOnCeiling())
            {
                for (var i = 0; i < GetSlideCollisionCount(); i++)
                {
                    var hit = GetSlideCollision(i);
                    var other = hit.GetCollider();
                    if (other == World.player)
                    {
                        if (hit.GetNormal().Y < -0.5f) top = true;
                        else player = true;
                    }
                    else if (other is EnemyBehaviour3D) enemy = true;
                }
            }

            if (player && !_playerContact) Sensors.SetTrigger(SensorySystem.Trigger.PlayerCollision);
            if (top && !_topContact) Sensors.SetTrigger(SensorySystem.Trigger.PlayerOnTop);
            if (enemy && !_enemyContact) Sensors.SetTrigger(SensorySystem.Trigger.EnemyCollision);
            _playerContact = player;
            _topContact = top;
            _enemyContact = enemy;
        }
        #endregion

        #region Action handling
        private List<(Func<bool>, EnemyActionTrigger)> CreateTriggerConditions() => new()
        {
            (() => EnemyContext.Exhausted,                                  EnemyActionTrigger.Exhausted),
            (() => EnemyContext.TookDamageInThisFrame,                      EnemyActionTrigger.TookDamage),
            (() => Sensors.PlayerOnTop,                                     EnemyActionTrigger.PlayerOnTop),
            (() => Sensors.PlayerCollision,                                 EnemyActionTrigger.PlayerCollision),
            (() => Sensors.EnemyCollision,                                  EnemyActionTrigger.EnemyCollision),
            (() => _unreachable,                                            EnemyActionTrigger.Unreachable),
            (() => Sensors.CanHearPlayer() && !Sensors.PlayerAudible,       EnemyActionTrigger.NoticedPlayerNoise),
            (() => Sensors.CanSeePlayer() && !Sensors.PlayerInSight,        EnemyActionTrigger.NoticedPlayerSight),
            (() => Sensors.Detected && (Sensors.PlayerInSight || Sensors.PlayerAudible),
                                                                            EnemyActionTrigger.PlayerIsStillNear),
            (() => _sound,                                                  EnemyActionTrigger.SuspiciousSound),
            (() => Sensors.Lost,                                            EnemyActionTrigger.PlayerHasGone),
            (() => _currentAction == null,                                  EnemyActionTrigger.NothingToDo),
        };

        private void Decide(Vector3 player, float distance)
        {
            Sensors.UpdateSensors(player, distance, _elapsed);
            if (Sensors.Detected)
            {
                LastKnownPosition = flying ? player : World.player.GlobalPosition;
                _memoryUntil = _time + memoryTime;
                if (!_detected && communicationRange > 0) World.Notify(this, LastKnownPosition);
            }
            _detected = Sensors.Detected;

            if (leashDistance > 0 && GlobalPosition.DistanceTo(HomePosition) > leashDistance && _currentAction != _returnHome)
            {
                ClearActionChain();
                _actionsQueue.Enqueue(_returnHome);
                return;
            }

            if (_currentAction != null && _currentAction != _returnHome && CheckInterruption()) ClearActionChain();
            if (_currentAction == null) InitActionChain();
        }

        private void InitActionChain()
        {
            var dead = World.IsPlayerDead;
            foreach (var (condition, trigger) in _actionTriggers)
            {
                if (dead && trigger != EnemyActionTrigger.NothingToDo) continue;
                if (!_actionChains.TryGetValue(trigger, out var chains) || !condition()) continue;
                _available.Clear();
                foreach (var c in chains)
                {
                    if (c.nature == EnemyActionNature.Aggressive)
                    {
                        if (leashDistance > 0 && HomePosition.DistanceTo(World.player.GlobalPosition) > leashDistance) continue;
                        if (aggression < 1 && Random.NextSingle() >= aggression) continue;
                    }
                    if (ReadyToRun(c)) _available.Add(c);
                }

                if (_available.Count == 0) continue;
                var chain = DecisionSystem.Pick(_available);
                if (chain == null) continue;
                _trigger = trigger;
                foreach (var t in chain.actions) _actionsQueue.Enqueue(t);
                break;
            }

            _sound = _unreachable = false;
            EnemyContext.Exhausted = false;
            EnemyContext.TookDamageInThisFrame = false;
            Sensors.ResetSensoryTriggers();
        }

        private bool ReadyToRun(ActionChain3D chain)
        {
            foreach (var a in chain.actions)
                if (a == null || (_cooldowns.TryGetValue(a, out var until) && _time < until)) return false;
            return chain.actions[0].CanExecute(this);
        }

        private bool CheckInterruption()
        {
            if (!_currentAction.overrideInterruptions)
                return ((Sensors.PlayerOnTop || Sensors.PlayerCollision || EnemyContext.TookDamageInThisFrame) && _currentAction.InterruptibleByCollision) ||
                       (Sensors.Noticed && _currentAction.InterruptibleByNotice);

            var flags = _currentAction.interruptOn;
            return ((flags & Interrupt.Collision) != 0 && (Sensors.PlayerOnTop || Sensors.PlayerCollision)) ||
                   ((flags & Interrupt.Damage) != 0 && EnemyContext.TookDamageInThisFrame) ||
                   ((flags & Interrupt.Notice) != 0 && Sensors.Noticed) ||
                   ((flags & Interrupt.Lost) != 0 && Sensors.Lost) ||
                   ((flags & Interrupt.Sound) != 0 && _sound) ||
                   ((flags & Interrupt.Exhausted) != 0 && EnemyContext.Exhausted) ||
                   ((flags & Interrupt.Enemy) != 0 && Sensors.EnemyCollision);
        }

        public void ClearActionChain(EnemyActionState state = EnemyActionState.Cancelled)
        {
            _actionsQueue.Clear();
            _awaitingVelocity = _jumpRequested = false;
            _currentAction?.Break(this);
            Stop();
            if (_currentAction != null) EndAction(state);
        }

        private void EndAction(EnemyActionState state)
        {
            var action = _currentAction;
            if (action.cooldown > 0) _cooldowns[action] = _time + action.cooldown;
            ActionState = state;
            (_currentCoroutine as IDisposable)?.Dispose();
            _currentCoroutine = null;
            _currentAction = null;
            EmitSignal(SignalName.ActionEnded, action, (int)state);
        }

        private void RunCurrentAction()
        {
            while (_currentCoroutine != null || _actionsQueue.Count > 0)
            {
                if (_currentCoroutine == null)
                {
                    ActionTime = 0;
                    _currentAction = _actionsQueue.Dequeue();
                    if (!_currentAction.CanExecute(this) || (_cooldowns.TryGetValue(_currentAction, out var until) && _time < until))
                    {
                        ClearActionChain(EnemyActionState.Failed);
                        return;
                    }
                    ActionState = EnemyActionState.Running;
                    _currentCoroutine = _currentAction.Execute(this);
                }

                if (_currentCoroutine.MoveNext())
                {
                    if (_currentCoroutine.Current is EnemyActionState state) ClearActionChain(state);
                    return;
                }
                EndAction(EnemyActionState.Succeeded);
            }
        }
        #endregion

        #region Pathfinding
        private bool _awaitingVelocity;
        private bool _hasPath;
        private float _repathT;
        private float _syncT;
        private float _turnT;
        private float _stuckT;
        private int _retries;
        private Vector3 _lastPosition;
        private int _revision;
        private int _next;
        private readonly List<Vector3> _path = new();
        private TraversalLink3D _link;
        private Vector3 _from;
        private Vector3 _to;
        private float _linkT;
        public Vector3 Target { get; private set; }
        public bool Traversing => _link != null;

        public bool MoveTo(Vector3 target, float speed, float turnoverTime = 0)
        {
            if (_link != null) return Traverse();
            Speed = Vector3.Zero;
            if ((flying && World.flightGrid == null) || (!flying && Agent == null)) return Unreachable();
            if (!flying && NavigationServer3D.MapGetIterationId(Agent.GetNavigationMap()) == 0)
                return (_syncT += Delta) < 1f || Unreachable();

            if (stuckTime > 0)
            {
                if (!_hasPath || GlobalPosition.DistanceSquaredTo(_lastPosition) > 0.01f)
                {
                    if (_hasPath) _retries = 0;
                    _lastPosition = GlobalPosition;
                    _stuckT = 0;
                }
                else if ((_stuckT += Delta) >= stuckTime)
                {
                    if (_retries++ >= stuckRetries) return Unreachable();
                    _hasPath = false;
                    _stuckT = 0;
                }
            }

            _repathT -= Delta;
            if (!_hasPath || (flying && _revision != World.flightGrid.Revision) ||
                (_repathT <= 0 && Target.DistanceSquaredTo(target) > repathDistance * repathDistance))
            {
                Target = target;
                if (flying)
                {
                    if (!World.flightGrid.TryFindPath(GlobalPosition, target, _path)) return Unreachable();
                    _revision = World.flightGrid.Revision;
                    _next = 0;
                }
                else Agent.TargetPosition = target;
                _hasPath = true;
                _repathT = repathInterval;
            }

            Vector3 next;
            if (flying)
            {
                while (_next < _path.Count - 1 && GlobalPosition.DistanceTo(_path[_next]) < 0.1f) _next++;
                next = _path[_next];
            }
            else
            {
                next = Agent.GetNextPathPosition();
                if (_link != null) return Traverse();
                // The first map iteration can precede the region update.
                if (!Agent.IsTargetReachable())
                {
                    if ((_syncT += Delta) < 0.2f) return true;
                    return Unreachable();
                }
                _syncT = 0;
                next.Y = GlobalPosition.Y;
            }

            var delta = next - GlobalPosition;
            if (delta.Dot(GlobalBasis.Z) > 0.01f && (_turnT += Delta) < turnoverTime) return true;
            _turnT = 0;
            TurnTo(next);
            Speed = delta.LimitLength(speed * Delta) / Delta;
            return true;
        }

        private bool Unreachable()
        {
            _unreachable = true;
            Speed = Vector3.Zero;
            return false;
        }

        private void OnLinkReached(Godot.Collections.Dictionary details)
        {
            if (!details.TryGetValue("owner", out var owner) || owner.AsGodotObject() is not TraversalLink3D link) return;
            _link = link;
            _from = GlobalPosition;
            _to = details["link_exit_position"].AsVector3();
            _linkT = 0;
            TurnTo(_to);
        }

        private bool Traverse()
        {
            _linkT = Mathf.Min(_linkT + Delta, _link.duration);
            var next = _link.GetPoint(_from, _to, _linkT / _link.duration);
            Speed = (next - GlobalPosition) / Delta;
            return true;
        }
        #endregion

        #region Auxiliary functions
        public bool IsGrounded() => IsOnFloor();

        public void RequestJump() => _jumpRequested = true;

        public void TurnToHome() => TurnTo(HomePosition);

        public bool IsNearHome() => GlobalPosition.DistanceTo(HomePosition) < 0.1f;

        public void TurnTo(Vector3 t)
        {
            t.Y = GlobalPosition.Y;
            if (t.DistanceSquaredTo(GlobalPosition) > 0.0001f) LookAt(t);
        }

        public void Play(string state, AudioStream clip = null)
        {
            if (Animator != null && !string.IsNullOrEmpty(state)) Animator.Travel(state);
            if (Audio == null || clip == null) return;
            Audio.Stream = clip;
            Audio.Play();
        }

        public void Stop()
        {
            Speed = Vector3.Zero;
            _hasPath = false;
            _link = null;
            _turnT = _stuckT = _syncT = 0;
            _retries = 0;
            Audio?.Stop();
            Play("Idle");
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
    }
}
