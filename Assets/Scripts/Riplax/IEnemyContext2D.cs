using System.Collections.Generic;

namespace Riplax
{
    /// <summary>
    /// Context for the action. Should be implemented in enemy script
    /// </summary>
    public interface IEnemyContext2D
    {
        // Triggers and states
        bool TookDamageInThisFrame { get; set; }
        bool Exhausted { get; set; }
        bool IsDead();
        
        // Attack handling
        bool CanAttack();
        void AttackCallback(string attackName, float cost);
        
        // Defend handling
        (float reduction, float hitCost) DamageReduction { get; set; }
        void Heal(float hp);
    }
}