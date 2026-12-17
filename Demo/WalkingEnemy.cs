using Godot;
using Riplax;

public partial class WalkingEnemy : EnemyBehaviour3D, IEnemyContext3D
{
    [Export] public float hp = 3;
    public bool TookDamageInThisFrame { get; set; }
    public bool Exhausted { get; set; }
    public (float reduction, float hitCost) DamageReduction { get; set; }

    public override void _Ready()
    {
        Demo.Model(this, flying ? "74deff" : "ff8b4c", flying);
        base._Ready();
    }

    public bool IsDead() => hp <= 0;

    public bool CanAttack() => true;

    public void AttackCallback(string attackName, float cost)
    {
        if (Sensors.InAttackRange) ((Player)World.player).Hit();
        TryDeductFromParam("Stamina", cost);
    }

    public void Heal(float amount) => hp += amount;

    public void Hit()
    {
        TookDamageInThisFrame = true;
        hp -= 1 - DamageReduction.reduction;
        if (IsDead()) QueueFree();
    }
}
