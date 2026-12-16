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
        var e = new TestEnemy { World = _world, actionChains = chains, flying = true,
            parameters = [new EnemyParameter { parameterName = "Energy", maxValue = 1, recoverySpeed = 2 }] };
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
}
