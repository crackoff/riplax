using Riplax;

public partial class TestEnemy : EnemyBehaviour3D, IEnemyContext3D
{
    public bool dead;
    public int attacks;
    public float restored;

    public bool TookDamageInThisFrame { get; set; }
    public bool Exhausted { get; set; }
    public (float reduction, float hitCost) DamageReduction { get; set; }

    public bool IsDead() => dead;
    public bool CanAttack() => true;
    public void AttackCallback(string attackName, float cost) => attacks++;
    public void Heal(float hp) => restored += hp;
}
