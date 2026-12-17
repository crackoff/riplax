using System;
using System.Collections;
using Godot;
using Riplax;

public partial class Simulation : Node
{
    private Demo _demo;
    private IEnumerator _test;
    private int _frame;
    private int _checks;

    public override void _Ready()
    {
        _demo = new Demo();
        AddChild(_demo);
        _test = Run();
    }

    public override void _PhysicsProcess(double delta)
    {
        try
        {
            _frame++;
            if (_test.MoveNext()) return;
            GD.Print($"PASS {_checks} simulation checks in {_frame} frames");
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

    private WalkingEnemy Patrol(Vector3 from, Vector3 to, bool fly = false)
    {
        var scene = GD.Load<PackedScene>(fly ? "res://Demo/FlyingEnemy.tscn" : "res://Demo/WalkingEnemy.tscn");
        var e = scene.Instantiate<WalkingEnemy>();
        e.World = _demo.World;
        e.Position = from;
        var goal = new Marker3D { Position = to };
        AddChild(goal);
        e.patrolPoints = [goal, _demo];
        e.actionChains = [new ActionChain3D { actions = [
            new PatrolAction { patrolSpeed = 4, stopTime = 20, overrideInterruptions = true }, new HealAction()] }];
        e.decisionInterval = 0.1f;
        e.communicationRange = 0;
        e.leashDistance = 0;
        AddChild(e);
        return e;
    }

    private IEnumerator Run()
    {
        var player = _demo.Player;
        var ground = _demo.enemies[0];
        var flyer = _demo.enemies[2];
        ground.showGizmos = true;
        player.Position = new Vector3(11, 0.02f, 7);
        for (var i = 0; i < 48; i++) yield return null;
        Check(ground.CurrentAction is PatrolAction && ground.Position.X > -7.9f, "Ground patrol / RVO");
        Check(flyer.CurrentAction is PatrolAction && flyer.Position.X > -5.9f, "Flight grid patrol");
        _demo.World.MakeNoise(new Vector3(-7, 0, 1), 2);
        for (var i = 0; i < 12; i++) yield return null;
        Check(ground.CurrentAction is InvestigateAction, "Noise interrupts patrol");
        player.Position = ground.Position - ground.GlobalBasis.Z * 2;
        for (var i = 0; i < 30; i++) yield return null;
        Check(ground.Sensors.Detected && ground.RemembersPlayer, "Area proximity and ray");
        for (var i = 0; i < 260 && player.Hp == 8; i++) yield return null;
        Check(player.Hp < 8, "Combat in attack volume");
        var hp = player.Hp;
        for (var i = 0; i < 12; i++) yield return null;
        Check(ground.CurrentAction is AttackAction && ground.Animator.GetCurrentNode() == "Attack", "Wait through attack transition");
        for (var i = 0; i < 28; i++) yield return null;
        Check(ground.CurrentAction is not AttackAction && player.Hp == hp, "Animation completion");
        player.Position = new Vector3(11, 0.02f, 7);
        for (var i = 0; i < 66; i++) yield return null;
        Check(ground.CurrentAction is InvestigateAction { searchLastPosition: true }, "Search after losing contact");
        player.Position = ground.Position - ground.GlobalBasis.Z * 1.6f;
        for (var i = 0; i < 24; i++) yield return null;
        Check(ground.Sensors.Detected && ground.CurrentAction is not InvestigateAction, "Reacquisition interrupts search");
        foreach (var e in _demo.enemies) e.QueueFree();
        yield return null;

        var lookout = Patrol(new Vector3(-4, 0, 2), new Vector3(-4, 0, 2));
        player.Position = new Vector3(-4, 0, -3);
        for (var i = 0; i < 30; i++) yield return null;
        Check(!lookout.Sensors.CanSeePlayer() && !lookout.Sensors.CanHearPlayer(), "Wall blocks sight");
        player.Position = new Vector3(-4, 0, 1);
        for (var i = 0; i < 30; i++) yield return null;
        Check(lookout.Sensors.CanSeePlayer() && lookout.Sensors.InAttackRange, "Clear ray and volume");
        lookout.QueueFree();
        player.Position = new Vector3(11, 0.02f, 7);
        yield return null;

        var jump = Patrol(new Vector3(-8, 0, -3), new Vector3(-8, 1.5f, -10));
        var climb = Patrol(new Vector3(8, 0, -3), new Vector3(8, 1.5f, -10));
        var blocked = Patrol(new Vector3(0, 0, -5), new Vector3(0, 3, -10));
        var detour = Patrol(new Vector3(-4, 0, 2), new Vector3(-4, 0, -4));
        var air = Patrol(new Vector3(1.5f, 1, 2), new Vector3(7, 1, 2), true);
        var failed = false;
        var arc = false;
        var vertical = false;
        var sideways = false;
        blocked.ActionEnded += (_, state) => failed |= state == EnemyActionState.Failed;

        for (var i = 0; i < 300; i++)
        {
            arc |= jump.Traversing && jump.Position.Y > 2;
            vertical |= climb.Traversing && climb.Position.Y > 1 && climb.Position.Z > -7;
            sideways |= Mathf.Abs(detour.Position.X + 4) > 2;
            yield return null;
        }
        GD.Print($"Jump {jump.Position} climb {climb.Position} isolated {blocked.Position} detour {detour.Position} flight {air.Position}");
        Check(arc && jump.Position.Z < -9, "Jump link and landing");
        Check(vertical && climb.Position.Z < -9, "Climb link and landing");
        Check(failed && blocked.Position.DistanceTo(blocked.HomePosition) < 0.1f && blocked.hp == 3, "No direct fallback or queued heal");
        Check(sideways && detour.Position.Z < -3, "Ground waypoint around wall");
        Check(air.Position.X > 6.5f, "Flight path around wall");
    }
}
