using Godot;
using Riplax;

public partial class TestPlayer : CharacterBody3D, IPlayerContext3D
{
    public bool IsDead() => false;
    public Vector3 GetCenter() => GlobalPosition;
}
