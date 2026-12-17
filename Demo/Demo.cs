using System.Collections.Generic;
using Godot;
using Riplax;

public partial class Demo : Node3D
{
    [Export] public float terrainCost = 2;
    [Export] public float soundIntensity = 4;

    public WorldContext3D World { get; private set; }
    public Player Player { get; private set; }
    public readonly List<WalkingEnemy> enemies = new();
    private readonly List<Aabb> _walls = new();
    private PackedScene _ground;
    private PackedScene _flyer;
    private Label _status;
    private NavigationObstacle3D _obstacle;
    private float _time;
    private bool _debug;
    private int _hp = -1;

    public override void _Ready()
    {
        _ground = GD.Load<PackedScene>("res://Demo/WalkingEnemy.tscn");
        _flyer = GD.Load<PackedScene>("res://Demo/FlyingEnemy.tscn");

        Player = new Player { Position = new Vector3(0, 0.02f, 6), CollisionLayer = 2, CollisionMask = 5 };
        Player.AddChild(new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 0.35f, Height = 1.5f }, Position = Vector3.Up * 0.75f });
        AddChild(Player);
        Model(Player, "9bff9a", false);
        World = new WorldContext3D { player = Player };
        AddChild(World);

        Arena();
        Lights();
        Hud();
        Spawn(false, new Vector3(-8, 0, 3), new Vector3(-2, 0, 3));
        Spawn(false, new Vector3(8, 0, -4), new Vector3(8, 0, 5));
        Spawn(true, new Vector3(-6, 3.5f, -3), new Vector3(5, 3.5f, -3));
    }

    public WalkingEnemy Spawn(bool fly, Vector3 from, Vector3 to)
    {
        var e = (fly ? _flyer : _ground).Instantiate<WalkingEnemy>();
        e.World = World;
        e.Position = from;
        var a = new Marker3D { Position = to };
        var b = new Marker3D { Position = from };
        AddChild(a);
        AddChild(b);
        e.patrolPoints = [a, b];
        e.randomSeed += enemies.Count;
        enemies.Add(e);
        AddChild(e);
        return e;
    }

    #region Arena
    private void Arena()
    {
        Floor(new Vector3(0, -0.4f, 1), new Vector3(26, 0.8f, 15), "394b60");
        Wall(new Vector3(-4, 1.1f, -0.5f), new Vector3(4, 2.2f, 2));
        Wall(new Vector3(4, 1.1f, 1.5f), new Vector3(2, 2.2f, 4));
        Wall(new Vector3(0, 0.65f, -3), new Vector3(2, 1.3f, 1));
        Region(-12, 12, -6, 8, 0, 1);

        for (var i = -1; i <= 1; i++)
        {
            var x = i * 8;
            var y = i == 0 ? 3 : 1.5f;
            Floor(new Vector3(x, y / 2 - 0.4f, -9.5f), new Vector3(5, y + 0.8f, 4), "425b74");
            Region(x - 2, x + 2, -11, -8, y, terrainCost);
            var color = i == 0 ? "f48a89" : "8de7db";
            Box(this, new Vector3(x, y + 0.02f, -7.65f), new Vector3(4.9f, 0.04f, 0.2f), color);
            AddChild(new Label3D
            {
                Text = i < 0 ? "1   /   JUMP" : i == 0 ? "2   /   ISOLATED" : "3   /   CLIMB",
                FontSize = 42, PixelSize = 0.012f, Position = new Vector3(x, y + 0.08f, -9.6f),
                RotationDegrees = new Vector3(-90, 0, 0), Modulate = new Color(color),
            });
            if (i == 0) continue;
            AddChild(new TraversalLink3D
            {
                NavigationLayers = 2, StartPosition = new Vector3(x, 0, -6), EndPosition = new Vector3(x, y, -8),
                movement = i < 0 ? TraversalLink3D.Traversal.Jump : TraversalLink3D.Traversal.Climb,
            });
        }

        _obstacle = new NavigationObstacle3D { Radius = 0.65f, Height = 1, AvoidanceEnabled = true };
        Box(_obstacle, Vector3.Up * 0.24f, new Vector3(1, 0.48f, 1), "edb85b");
        AddChild(_obstacle);

        var grid = new FlightGrid3D { Position = new Vector3(-13, 0, -12), size = new Vector3I(26, 8, 21) };
        foreach (var box in _walls) grid.obstacles.Add(new Aabb(box.Position - grid.Position, box.Size).Grow(0.3f));
        for (var i = -1; i <= 1; i++)
            grid.obstacles.Add(new Aabb(new Vector3(10.5f + i * 8, 0, 0.5f), new Vector3(5, i == 0 ? 3 : 1.5f, 4)));
        World.flightGrid = grid;
        AddChild(grid);
    }

    private void Region(int left, int right, int back, int front, float y, float cost)
    {
        var mesh = new NavigationMesh();
        var width = right - left + 1;
        var vertices = new Vector3[width * (front - back + 1)];
        for (var z = back; z <= front; z++)
        for (var x = left; x <= right; x++)
            vertices[(z - back) * width + x - left] = new Vector3(x, y, z);

        mesh.Vertices = vertices;
        for (var z = back; z < front; z++)
        for (var x = left; x < right; x++)
        {
            var blocked = false;
            foreach (var box in _walls)
                if (box.Grow(0.45f).Intersects(new Aabb(new Vector3(x, y, z), Vector3.One))) { blocked = true; break; }
            if (blocked) continue;
            var p = (z - back) * width + x - left;
            mesh.AddPolygon([p, p + 1, p + width + 1, p + width]);
        }
        AddChild(new NavigationRegion3D { NavigationMesh = mesh, NavigationLayers = 1, TravelCost = cost });
    }

    private void Floor(Vector3 p, Vector3 size, string color)
    {
        var body = new StaticBody3D { Position = p };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        Box(body, Vector3.Zero, size, color);
        AddChild(body);
    }

    private void Wall(Vector3 p, Vector3 size)
    {
        _walls.Add(new Aabb(p - size / 2, size));
        Floor(p, size, "71869b");
        Box(this, p + Vector3.Up * size.Y / 2, new Vector3(size.X, 0.03f, size.Z), "adc3cf");
    }

    private static void Box(Node parent, Vector3 p, Vector3 size, string color)
    {
        parent.AddChild(new MeshInstance3D
        {
            Position = p, Mesh = new BoxMesh { Size = size },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(color) },
        });
    }

    public static void Model(Node3D body, string color, bool fly)
    {
        var model = new Node3D { Name = "Model", Position = Vector3.Up * (fly ? 0 : 0.72f) };
        body.AddChild(model);
        Box(model, Vector3.Zero, new Vector3(0.72f, fly ? 0.58f : 1.38f, 0.72f), color);
        Box(model, new Vector3(0, fly ? 0 : 0.32f, -0.38f), new Vector3(0.6f, 0.22f, 0.12f), "152230");
        Box(model, new Vector3(0, fly ? 0.3f : 0.7f, -0.22f), new Vector3(0.35f, 0.04f, 0.2f), "ffffff");
        if (fly) Box(model, Vector3.Zero, new Vector3(1.8f, 0.14f, 0.45f), color);
        if (body is Player) return;

        var player = new AnimationPlayer { Name = "AnimationPlayer" };
        var library = new AnimationLibrary();
        var machine = new AnimationNodeStateMachine();
        string[] states = ["Idle", "Walk", "Run", "Fly", "Attack", "Yell", "Heal", "Defend"];
        foreach (var state in states)
        {
            var a = new Animation { Length = state == "Yell" ? 0.85f : 0.5f };
            if (state is "Walk" or "Run" or "Fly" or "Idle") a.LoopMode = Animation.LoopModeEnum.Linear;
            var track = a.AddTrack(Animation.TrackType.Value);
            a.TrackSetPath(track, "Model:scale");
            a.TrackInsertKey(track, 0, Vector3.One);
            var scale = state switch
            {
                "Idle" => new Vector3(1, 1.03f, 1),
                "Attack" => new Vector3(1.2f, 0.85f, 2),
                "Yell" => new Vector3(1.4f, 1.5f, 1.4f),
                "Defend" => new Vector3(1.3f, 0.7f, 1.3f),
                _ => new Vector3(1, 1.14f, 1),
            };
            a.TrackInsertKey(track, a.Length / 2, scale);
            a.TrackInsertKey(track, a.Length, Vector3.One);
            library.AddAnimation(state, a);
            machine.AddNode(state, new AnimationNodeAnimation { Animation = state });
        }

        foreach (var state in states)
        {
            if (state == "Idle") continue;
            machine.AddTransition("Idle", state, new AnimationNodeStateMachineTransition { XfadeTime = 0.08f });
            machine.AddTransition(state, "Idle", new AnimationNodeStateMachineTransition { XfadeTime = 0.08f });
        }

        player.AddAnimationLibrary("", library);
        body.AddChild(player);
        var tree = new AnimationTree { Name = "AnimationTree", TreeRoot = machine, AnimPlayer = "../AnimationPlayer" };
        body.AddChild(tree);
        tree.Active = true;
        tree.Get("parameters/playback").As<AnimationNodeStateMachinePlayback>().Start("Idle");
    }
    #endregion

    private void Lights()
    {
        AddChild(new WorldEnvironment { Environment = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color("101b2a"),
            AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = Colors.White, AmbientLightEnergy = 0.2f,
        } });
        AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-54, -32, 0), ShadowEnabled = true, LightEnergy = 0.42f, DirectionalShadowMaxDistance = 46 });
        var camera = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, KeepAspect = Camera3D.KeepAspectEnum.Width, Size = 38 };
        AddChild(camera);
        camera.LookAtFromPosition(new Vector3(0, 24, 18), new Vector3(0, 0, -2));
    }

    private void Hud()
    {
        var layer = new CanvasLayer();
        AddChild(layer);
        _status = new Label { Position = new Vector2(24, 12) };
        _status.AddThemeFontSizeOverride("font_size", 21);
        layer.AddChild(_status);
        layer.AddChild(new Label
        {
            Position = new Vector2(850, 16), Text = "GREEN   Player      ORANGE   Patrol      BLUE   Flyer",
        });
        layer.AddChild(new Label
        {
            Position = new Vector2(24, 676),
            Text = "WASD   Move     SPACE   Jump     N   Noise     F   Hit     1–3   Platforms     0   Floor     G   Debug     R   Restart",
        });
    }

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta;
        _obstacle.Position = new Vector3(Mathf.Sin(_time) * 3, 0, 3);
        _obstacle.Velocity = Vector3.Right * Mathf.Cos(_time) * 3;
        if (_hp == Player.Hp) return;
        _hp = Player.Hp;
        _status.Text = Player.IsDead() ? "RIPLAX     /     Press R to restart" : $"RIPLAX     /     HP  {_hp}";
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true, Echo: false } key) return;
        switch (key.Keycode)
        {
            case Key.R: GetTree().ReloadCurrentScene(); break;
            case Key.N: World.MakeNoise(Player.Position, soundIntensity); break;
            case Key.F:
                foreach (var e in enemies)
                    if (IsInstanceValid(e) && e.Sensors.GlobalPosition.DistanceTo(Player.GetCenter()) < 2.5f) e.Hit();
                break;
            case Key.G:
                _debug = !_debug;
                foreach (var e in enemies) if (IsInstanceValid(e)) e.showGizmos = _debug;
                break;
            case Key.Key0: Player.Position = new Vector3(0, 0.1f, 6); break;
            case Key.Key1: Player.Position = new Vector3(-8, 1.55f, -9); break;
            case Key.Key2: Player.Position = new Vector3(0, 3.05f, -9); break;
            case Key.Key3: Player.Position = new Vector3(8, 1.55f, -9); break;
        }
    }
}
