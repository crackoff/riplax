using Godot;
using Riplax;

public partial class Player : CharacterBody3D, IPlayerContext3D
{
    [Export] public float moveSpeed = 5f;
    [Export] public float jumpForce = 6.5f;

    private float _invulnerable;
    public int Hp { get; set; } = 8;

    public bool IsDead() => Hp <= 0;
    public Vector3 GetCenter() => GlobalPosition + Vector3.Up * 0.75f;

    public void Hit()
    {
        if (_invulnerable > 0 || IsDead()) return;
        Hp--;
        _invulnerable = 1;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (IsDead()) return;
        _invulnerable -= (float)delta;
        var x = (Input.IsKeyPressed(Key.D) ? 1 : 0) - (Input.IsKeyPressed(Key.A) ? 1 : 0);
        var z = (Input.IsKeyPressed(Key.S) ? 1 : 0) - (Input.IsKeyPressed(Key.W) ? 1 : 0);
        var input = Input.GetVector("ui_left", "ui_right", "ui_up", "ui_down");
        var v = new Vector3(x + input.X, 0, z + input.Y).LimitLength() * moveSpeed;
        if (v.LengthSquared() > 0.01f) LookAt(GlobalPosition + v);

        v.Y = Input.IsKeyPressed(Key.Space) && IsOnFloor() ? jumpForce : Velocity.Y + GetGravity().Y * (float)delta;
        Velocity = v;
        var grounded = IsOnFloor();
        MoveAndSlide();
        if (!grounded && IsOnFloor())
        {
            for (var i = 0; i < GetSlideCollisionCount(); i++)
            {
                var hit = GetSlideCollision(i);
                if (hit.GetNormal().Y > 0.5f && hit.GetCollider() is EnemyBehaviour3D e)
                    e.Sensors.SetTrigger(SensorySystem.Trigger.PlayerOnTop);
            }
        }
        if (Position.Y < -4) Position = new Vector3(0, 0.1f, 6);
    }
}
