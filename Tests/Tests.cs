using System;
using Godot;
using Riplax;

public partial class Tests : Node
{
    private TestPlayer _player;
    private WorldContext3D _world;
    private int _checks;

    public override void _Ready()
    {
        try
        {
            _player = new TestPlayer { Position = Vector3.Forward };
            _world = new WorldContext3D { player = _player };
            AddChild(_player);
            AddChild(_world);
            Chains();
            Ground();
            Paths();
            Regressions();
            Decisions();
            Events();
            Movement();
            GD.Print($"PASS {_checks} checks");
            GetTree().Quit();
        }
        catch (Exception ex)
        {
            GD.PrintErr(ex);
            GetTree().Quit(1);
        }
    }

    private void Check(bool condition, string name)
    {
        if (!condition) throw new Exception(name);
        _checks++;
    }

    private TestEnemy Enemy(params ActionChain3D[] chains)
    {
        return Enemy(new TestEnemy(), chains);
    }

    private TestEnemy Enemy(TestEnemy e, params ActionChain3D[] chains)
    {
        e.World = _world;
        e.actionChains = chains;
        e.flying = true;
        e.parameters = [new EnemyParameter { parameterName = "Energy", maxValue = 1, recoverySpeed = 2 }];
        e.AddChild(new SensorySystem { Name = "Sensors", noiseReactionRange = 0.5f });
        e.AddChild(new RandomDecisionSystem { Name = "DecisionSystem" });
        e.AddChild(new NavigationAgent3D { Name = "Agent" });
        AddChild(e);
        return e;
    }

    private void Chains()
    {
        var wait = new WaitTimeAction { timeSeconds = 0.5f };
        var chain = new ActionChain3D
        {
            trigger = EnemyActionTrigger.NoticedPlayerSight,
            actions = [new YellAction(), new FlyToPlayerAction(), new AttackAction(), wait],
        };
        var e = Enemy(chain);
        var other = Enemy(chain);
        e._PhysicsProcess(0.1);
        Check(e.CurrentAction is YellAction, "Yell on sight");
        e._PhysicsProcess(0.1);
        Check(e.attacks == 1, "Fly then attack");
        e._PhysicsProcess(0.1);
        Check(e.CurrentAction == wait && other.CurrentAction == null, "Separate queues");
        Check(e.DecisionSystem.Pick([new ActionChain3D(), new ActionChain3D { probability = 1 }]).probability == 1, "Weights");
    }

    private void Ground()
    {
        _player.Position = Vector3.Back * 8;
        var idle = new ActionChain3D { actions = [new ReturnHomeAction(), new PatrolAction()] };
        var noise = new ActionChain3D
        {
            trigger = EnemyActionTrigger.NoticedPlayerNoise,
            actions = [new StopAction(), new TurnToPlayerAction(), new WaitTimeAction { timeSeconds = 2 }],
        };
        var e = Enemy(idle, noise);
        e.flying = false;
        e.patrolPoints = [_player, _world];
        e._PhysicsProcess(0.1);
        Check(e.CurrentAction is PatrolAction, "Return home then patrol");
        _player.Position = Vector3.Back * 0.3f;
        e._PhysicsProcess(0.1);
        Check(e.CurrentAction is WaitTimeAction, "Stop, turn and wait on noise");
        Check(e.GlobalBasis.Z.Z < 0, "Turn to player");
    }

    private void Paths()
    {
        var field = new Riplax.AStar3D.Node[18, 4, 18];
        for (var x = 0; x < 18; x++)
        for (var y = 0; y < 4; y++)
        for (var z = 0; z < 18; z++)
            field[x, y, z] = new Riplax.AStar3D.Node { x = x, y = y, z = z, o = x == 8 && z < 14 };

        var a = new Riplax.AStar3D(field);
        var s = field[0, 0, 0];
        var tgt = field[17, 3, 5];
        Check(a.TryFindPath(tgt, s, out var path) && path[0] == s && path[^1] == tgt, "3D path");
        var start = Time.GetTicksUsec();
        var bytes = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 100; i++) a.TryFindPath(tgt, s, out _);
        bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
        GD.Print($"100 routes: {Time.GetTicksUsec() - start} us, {bytes} B");
        var end = field[1, 1, 1];
        Check(a.TryFindPath(end, s, out path) && Mathf.IsEqualApprox(end.g, Mathf.Sqrt(3)), "Diagonal cost");
        field[1, 1, 0].o = true;
        Check(a.TryFindPath(end, s, out path) && path.Count > 2, "No diagonal through edge");
        field[1, 0, 0].o = field[0, 1, 0].o = field[0, 0, 1].o = true;
        Check(!a.TryFindPath(end, s, out _), "No diagonal through faces");
        field = new Riplax.AStar3D.Node[7, 1, 7];
        for (var x = 0; x < 7; x++)
        for (var z = 0; z < 7; z++)
            field[x, 0, z] = new Riplax.AStar3D.Node { x = x, z = z };
        foreach (var (x, z) in new[] { (4, 5), (0, 2), (3, 5), (3, 1), (5, 4), (6, 3) })
            field[x, 0, z].o = true;

        var maze = new Riplax.AStar3D(field);
        Check(maze.TryFindPath(field[6, 0, 6], field[0, 0, 0], out _) &&
              Mathf.IsEqualApprox(field[6, 0, 6].g, 8 + 2 * Mathf.Sqrt(2)), "Cheaper route to discovered node");
        s.o = true;
        Check(!a.TryFindPath(s, end, out _), "Blocked target");
    }

    private void Regressions()
    {
        _player.Position = Vector3.Back * 0.25f;
        var e = Enemy(
            new ActionChain3D { trigger = EnemyActionTrigger.NoticedPlayerNoise, actions = [new StopAction()] },
            new ActionChain3D { trigger = EnemyActionTrigger.PlayerHasGone, actions = [new WaitTimeAction()] });
        e.TookDamageInThisFrame = true;
        e.TrySetParamValue("Energy", 0.95f);
        e._PhysicsProcess(0.1);
        Check(e.TryGetParamValue("Energy", out var v) && v == 1, "Recovery capped");
        e._PhysicsProcess(0.1);
        Check(e.CurrentAction == null, "Still audible");
        _player.Position = Vector3.Back * 9;
        e._PhysicsProcess(0.1);
        Check(e.CurrentAction is WaitTimeAction, "Lost contact");

        e = Enemy(new ActionChain3D { actions = [
            new WaitTimeAction { timeSeconds = 0.1f }, new TurnToPlayerAction { delay = 0.1f }, new DefendAction()] });
        e.TookDamageInThisFrame = true;
        e._PhysicsProcess(0.1);
        Check(e.CurrentAction is WaitTimeAction, "Missing chain falls through");
        e._PhysicsProcess(0.1);
        e._PhysicsProcess(0.1);
        Check(e.DamageReduction.reduction > 0, "Timed actions advance at boundary");
        e.dead = true;
        e._PhysicsProcess(0.1);
        Check(e.CurrentAction == null && e.DamageReduction.reduction == 0, "Death breaks defence");
    }

    private void Decisions()
    {
        _player.Position = Vector3.Forward;
        var sight = new ActionChain3D { trigger = EnemyActionTrigger.NoticedPlayerSight, actions = [new WaitTimeAction()] };
        var damage = new ActionChain3D { trigger = EnemyActionTrigger.TookDamage, actions = [new DefendAction()] };
        var e = Enemy(new TestEnemy { triggerPriorities = { EnemyActionTrigger.NoticedPlayerSight } }, damage, sight);
        e.TookDamageInThisFrame = true;
        e._PhysicsProcess(0.1);
        Check(e.CurrentAction is WaitTimeAction, "Custom priority");

        var a = Enemy(new TestEnemy { randomSeed = 97 });
        var b = Enemy(new TestEnemy { randomSeed = 97 });
        var same = true;
        for (var i = 0; i < 20; i++)
            same &= a.DecisionSystem.Pick([sight, damage]) == b.DecisionSystem.Pick([sight, damage]);
        Check(same, "Deterministic zero-weight fallback");

        var utility = new UtilityDecisionSystem { Enemy = e };
        AddChild(utility);
        sight.inSight = 2;
        damage.parameterName = "Energy";
        damage.parameterWeight = 3;
        Check(utility.Pick([sight, damage]) == damage, "Utility with full parameter");
        e.TryDeductFromParam("Energy", 1);
        Check(utility.Pick([sight, damage]) == sight, "Utility with empty parameter");

        var attack = new AttackAction { cooldown = 0.5f };
        var chain = new ActionChain3D { nature = EnemyActionNature.Aggressive, actions = [attack] };
        a = Enemy(chain);
        b = Enemy(chain);
        a._PhysicsProcess(0.1);
        a._PhysicsProcess(0.1);
        a._PhysicsProcess(0.1);
        b._PhysicsProcess(0.1);
        Check(a.attacks == 1 && b.attacks == 1 && a.ActionState == EnemyActionState.Succeeded, "Per-enemy cooldown");
        a._PhysicsProcess(0.5);
        Check(a.attacks == 2, "Cooldown expires");
        e = Enemy(new TestEnemy { aggression = 0 }, chain);
        e._PhysicsProcess(0.1);
        Check(e.attacks == 0, "Aggression disabled");

        e = Enemy(new TestEnemy { reactionDelay = 0.2f, memoryTime = 1 }, sight);
        e._PhysicsProcess(0.1);
        Check(!e.Sensors.Detected, "Reaction delay");
        e._PhysicsProcess(0.1);
        Check(e.Sensors.CanSeePlayer() && e.RemembersPlayer, "Delayed sight");
        e.Sensors.verticalSector = 30;
        _player.Position += Vector3.Up * 4;
        e._PhysicsProcess(0.1);
        Check(!e.Sensors.CanSeePlayer() && e.LastKnownPosition == Vector3.Forward, "Vertical angle and memory");
        e._PhysicsProcess(1.1);
        Check(!e.RemembersPlayer, "Memory expires");
    }

    private void Events()
    {
        _player.Position = Vector3.Back * 12;
        var sound = new ActionChain3D { trigger = EnemyActionTrigger.SuspiciousSound, actions = [new WaitTimeAction()] };
        var e = Enemy(new TestEnemy { investigateSounds = true }, sound);
        _world.MakeNoise(Vector3.Left, 1);
        e._PhysicsProcess(0.1);
        Check(e.CurrentAction == null, "Weak noise");
        _world.MakeNoise(Vector3.Left, 3);
        e._PhysicsProcess(0.1);
        Check(e.CurrentAction is WaitTimeAction && e.SoundPosition == Vector3.Left, "Strong noise");

        var ally = Enemy(new TestEnemy { communicationRange = 4, Position = Vector3.Forward * 2 }, sound);
        var far = Enemy(new TestEnemy { communicationRange = 4, Position = Vector3.Left * 12 }, sound);
        var sender = Enemy(new TestEnemy { communicationRange = 4 });
        _player.Position = Vector3.Forward;
        sender._PhysicsProcess(0.1);
        ally._PhysicsProcess(0.1);
        far._PhysicsProcess(0.1);
        Check(ally.CurrentAction is WaitTimeAction && far.CurrentAction == null, "Nearby alert only");

        var wait = new WaitTimeAction { overrideInterruptions = true, interruptOn = EnemyAction3D.Interrupt.Damage };
        var idle = new ActionChain3D { actions = [wait, new HealAction()] };
        e = Enemy(idle, new ActionChain3D { trigger = EnemyActionTrigger.TookDamage, actions = [new StopAction()] });
        var cancelled = false;
        e.ActionEnded += (a, state) => cancelled |= a == wait && state == EnemyActionState.Cancelled;
        e._PhysicsProcess(0.1);
        e.Sensors.SetTrigger(SensorySystem.Trigger.PlayerCollision);
        e._PhysicsProcess(0.1);
        Check(!cancelled, "Collision ignored");
        e.TookDamageInThisFrame = true;
        e._PhysicsProcess(0.1);
        Check(cancelled && e.CurrentAction == null && e.restored == 0, "Damage cancels queue");

        e = Enemy(new ActionChain3D { actions = [new WaitParameterAction { parameterName = "Energy", timeoutSec = 0.1f, cooldown = 1 }, new HealAction()] });
        e.TrySetParamValue("Energy", 0);
        e._PhysicsProcess(0.1);
        e._PhysicsProcess(0.1);
        Check(e.ActionState == EnemyActionState.Failed && e.restored == 0, "Timeout clears queue");
    }

    private void Movement()
    {
        var grid = new FlightGrid3D { Position = -Vector3.One * 5, size = new Vector3I(10, 10, 10) };
        AddChild(grid);
        _world.flightGrid = grid;
        _player.Position = Vector3.Forward * 4;
        var e = Enemy(new TestEnemy { stuckTime = 0.15f, stuckRetries = 1 }, new ActionChain3D
        {
            actions = [new FlyToPlayerAction { flySpeed = 0, cooldown = 1 }, new HealAction()],
        });
        for (var i = 0; i < 4; i++) e._PhysicsProcess(0.1);
        Check(e.CurrentAction is FlyToPlayerAction, "Stuck repath");
        e._PhysicsProcess(0.1);
        Check(e.ActionState == EnemyActionState.Failed && e.restored == 0, "Bounded stuck recovery");

        e = Enemy(new TestEnemy { leashDistance = 2 });
        e.Position = Vector3.Right * 3;
        e._PhysicsProcess(0.1);
        Check(e.CurrentAction is ReturnHomeAction && e.Speed.X < 0, "Leash returns home");
    }
}
