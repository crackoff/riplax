using System;
using System.Collections;
using System.Collections.Generic;
using Godot;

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
            if (Agent != null)
            {
                Agent.LinkReached += OnLinkReached;
                Agent.VelocityComputed += OnVelocityComputed;
            }
            if (flying) MotionMode = MotionModeEnum.Floating;

            _actionTriggers = CreateTriggerConditions();
            foreach (var c in actionChains)
            {
                if (!_actionChains.TryGetValue(c.trigger, out var chains)) _actionChains[c.trigger] = chains = new();
                chains.Add(c);
            }

            foreach (var p in parameters) _currentParamValues[p.parameterName] = p.maxValue;
        }

        public override void _PhysicsProcess(double delta)
        {
            if (EnemyContext.IsDead())
            {
                ClearActionChain();
                if (Agent != null) Agent.AvoidanceEnabled = false;
                Velocity = Vector3.Zero;
                SetPhysicsProcess(false);
                return;
            }

            Sensors.UpdateSensors();
            Delta = (float)delta;

            if (_currentAction != null)
            {
                ActionTime += Delta;
                if (CheckInterruption()) ClearActionChain();
            }

            if (_currentAction == null) InitActionChain();
            RunCurrentAction();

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

            for (var i = 0; i < GetSlideCollisionCount(); i++)
            {
                var hit = GetSlideCollision(i);
                if (hit.GetCollider() == World.player)
                    Sensors.SetTrigger(hit.GetNormal().Y < -0.5f ? SensorySystem.Trigger.PlayerOnTop : SensorySystem.Trigger.PlayerCollision);
                else if (hit.GetCollider() is EnemyBehaviour3D)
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
            (() => (Sensors.CanSeePlayer() || Sensors.CanHearPlayer()) && (Sensors.PlayerInSight || Sensors.PlayerAudible),
                                                                            EnemyActionTrigger.PlayerIsStillNear),
            (() => (Sensors.PlayerInSight || Sensors.PlayerAudible) && !Sensors.CanSeePlayer() && !Sensors.CanHearPlayer(),
                                                                            EnemyActionTrigger.PlayerHasGone),
            (() => _currentAction == null,                                  EnemyActionTrigger.NothingToDo),
        };

        private void InitActionChain()
        {
            foreach (var (condition, trigger) in _actionTriggers)
            {
                if (!_actionChains.TryGetValue(trigger, out var chains) || !condition()) continue;
                var chain = DecisionSystem.Pick(chains);
                if (chain == null || chain.actions.Length == 0) continue;
                foreach (var t in chain.actions) _actionsQueue.Enqueue(t);
                break;
            }

            EnemyContext.Exhausted = false;
            EnemyContext.TookDamageInThisFrame = false;
            Sensors.ResetSensoryTriggers();
        }

        private bool CheckInterruption()
        {
            var newNotice = (Sensors.CanSeePlayer() && !Sensors.PlayerInSight) || (Sensors.CanHearPlayer() && !Sensors.PlayerAudible);
            return (_currentAction.Timeout > 0 && ActionTime >= _currentAction.Timeout) ||
                   ((Sensors.PlayerOnTop || Sensors.PlayerCollision) && _currentAction.InterruptibleByCollision) ||
                   (newNotice && _currentAction.InterruptibleByNotice) ||
                   (EnemyContext.TookDamageInThisFrame && _currentAction.InterruptibleByCollision);
        }

        private void ClearActionChain()
        {
            _currentAction?.Break(this);
            (_currentCoroutine as IDisposable)?.Dispose();
            Stop();
            _currentCoroutine = null;
            _currentAction = null;
            _actionsQueue.Clear();
        }

        private void RunCurrentAction()
        {
            while (_currentCoroutine != null || _actionsQueue.Count > 0)
            {
                if (_currentCoroutine == null)
                {
                    ActionTime = 0;
                    _currentAction = _actionsQueue.Dequeue();
                    if (!_currentAction.CanExecute(this)) { ClearActionChain(); return; }
                    _currentCoroutine = _currentAction.Execute(this);
                }

                if (_currentCoroutine.MoveNext()) return;
                _currentCoroutine = null;
                _currentAction = null;
            }
        }
        #endregion

        #region Pathfinding
        private bool _awaitingVelocity;
        private bool _hasPath;
        private float _repathT;
        private float _turnT;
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
            if (flying && World.flightGrid == null || !flying && Agent == null) return false;
            if (!flying && NavigationServer3D.MapGetIterationId(Agent.GetNavigationMap()) == 0) return true;

            _repathT -= Delta;
            if (!_hasPath || (flying && _revision != World.flightGrid.Revision) ||
                (_repathT <= 0 && Target.DistanceSquaredTo(target) > repathDistance * repathDistance))
            {
                Target = target;
                if (flying)
                {
                    if (!World.flightGrid.TryFindPath(GlobalPosition, target, _path)) return false;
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
                if (!Agent.IsTargetReachable()) return false;
                next.Y = GlobalPosition.Y;
            }

            var delta = next - GlobalPosition;
            if (delta.Dot(GlobalBasis.Z) > 0.01f && (_turnT += Delta) < turnoverTime) return true;
            _turnT = 0;
            TurnTo(next);
            Speed = delta.LimitLength(speed * Delta) / Delta;
            return true;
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
            _turnT = 0;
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
