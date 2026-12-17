using System;
using Godot;

public partial class Performance : Node
{
    private const int WarmUp = 120;
    private readonly ulong[] _frames = new ulong[600];
    private int _frame;
    private int _count;
    private long _bytes;
    private ulong _start;

    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        _count = args.Length > 0 ? int.Parse(args[0]) : 10;
        var demo = new Demo();
        AddChild(demo);
        demo.Player.Hp = 1000;
        for (var i = 3; i < _count; i++)
        {
            var x = i % 18 * 1.25f - 11;
            var z = 7 - i / 18 * 1.25f;
            if (z < 4) z -= 6.5f;
            var fly = i % 4 == 3;
            var p = new Vector3(x, fly ? 3.5f : 0, z);
            demo.Spawn(fly, p, new Vector3(-x, p.Y, z > 0 ? -5 : 6));
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (++_frame < WarmUp) return;
        var now = Time.GetTicksUsec();
        if (_frame == WarmUp)
        {
            _bytes = GC.GetAllocatedBytesForCurrentThread();
            _start = now;
            return;
        }

        var i = _frame - WarmUp;
        _frames[i - 1] = now - _start;
        _start = now;
        if (i < _frames.Length) return;

        var bytes = GC.GetAllocatedBytesForCurrentThread() - _bytes;
        Array.Sort(_frames);
        ulong total = 0;
        foreach (var t in _frames) total += t;
        GD.Print($"{_count} enemies, {i} frames: mean {total / (1000.0 * i):0.000} ms, p95 {_frames[i * 95 / 100 - 1] / 1000.0:0.000} ms, {bytes / i} B/frame on main managed thread");
        GetTree().Quit();
    }
}
