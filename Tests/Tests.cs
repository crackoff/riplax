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
        var e = new TestEnemy { World = _world, actionChains = chains, flying = true };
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
    }
}
