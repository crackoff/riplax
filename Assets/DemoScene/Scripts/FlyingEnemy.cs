using Riplax;
using UnityEngine;

public class FlyingEnemy : MonoBehaviour, IEnemyContext2D
{
    private int _hp = 2;
    
    public bool TookDamageInThisFrame { get; set; }
    public bool Exhausted { get; set; }
    public (float reduction, float hitCost) DamageReduction { get; set; }
    
    public bool IsDead() => _hp <= 0;

    public bool CanAttack() => true;

    public void AttackCallback(string attackName, float cost)
    {
        
    }
    public void Heal(float hp)
    {
        
    }
}
