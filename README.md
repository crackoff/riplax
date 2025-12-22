<p align="center">
  <img src="Assets/Docs/RiplaxLogo.png" alt="Riplax Logo" width="280"/>
</p>

# Riplax

A Unity 2D behavior AI framework for enemies. Features action chains with triggers, A* pathfinding, sensory systems (sight/hearing), and ScriptableObject-based actions.

---

## Minimal Setup

### 1. Create Enemy Context

Implement `IEnemyContext2D` on your enemy script:

```csharp
public class MyEnemy : MonoBehaviour, IEnemyContext2D
{
    public bool TookDamageInThisFrame { get; set; }
    public bool Exhausted { get; set; }
    public (float reduction, float hitCost) DamageReduction { get; set; }
    
    public bool IsDead() => hp <= 0;
    public bool CanAttack() => attackCooldown <= 0;
    public void AttackCallback(string attackName, float cost) { /* handle attack */ }
    public void Heal(float hp) { /* heal logic */ }
}
```

### 2. Add Required Components

Add to your enemy GameObject:
- `EnemyBehaviour2D`
- `SensorySystem`
- `DecisionSystem` (use `RandomDecisionSystem`)
- `Collider2D`
- `Rigidbody2D`
- `Animator`

> **Note:** Currently only `RandomDecisionSystem` is implemented, which selects action chains by probability. More sophisticated decision systems (utility AI, behavior trees) are a point for future enhancement.

### 3. Create Action Chains

1. **Create actions**: `Right-click → Create → Riplax → [Action Type]`
2. **Create chain**: `Right-click → Create → Riplax → Action Chain 2D`
3. Configure chain:
   - Set **Trigger** (e.g., `NoticedPlayerSight`)
   - Set **Probability** (0-1)
   - Add **Actions** to the list

### 4. Configure EnemyBehaviour2D

- Assign **Action Chains** list
- Set **Patrol Points** (optional)
- Configure **Pathfinding** range
- Add **Parameters** if needed

### 5. Implement Player Context

Implement `IPlayerContext2D` on your player script:

```csharp
public class MyPlayer : MonoBehaviour, IPlayerContext2D
{
    public bool IsDead() => hp <= 0;
    public Vector3 GetCenter() => collider.bounds.center;
}
```

### 6. World Context

Add `WorldContext2D` to your scene with:
- Player reference (must implement `IPlayerContext2D`)
- Occluder layers (walls/obstacles)
- Player layer

---

## Example

See [Assets/DemoScene/](Assets/DemoScene/) for a complete working example with multiple enemy types and action configurations.

> **Note:** Demo scene uses assets from [Prehistoric Platformer](https://www.gamedevmarket.net/asset/prehistoric-platformer-1-and-2-5284) by GameDev Market.

---

## Available Actions

| Action | Description |
|--------|-------------|
| `PatrolAction` | Walk between patrol points |
| `AttackAction` | Trigger attack animation |
| `RunToPlayerAction` | Chase player with pathfinding |
| `FlyToPlayerAction` | Fly toward player |
| `DefendAction` | Reduce incoming damage |
| `HealAction` | Restore health |
| `YellAction` | Alert animation/sound |
| `StopAction` | Halt movement |
| `WaitTimeAction` | Pause for duration |
| `WaitParameterAction` | Wait based on parameter |
| `ReturnHomeAction` | Go back to spawn |
| `TurnToPlayerAction` | Face the player |

---

## Triggers

| Trigger | Fires When |
|---------|------------|
| `NothingToDo` | Idle state, no active behavior |
| `NoticedPlayerSight` | Player enters vision cone |
| `NoticedPlayerNoise` | Player enters noise range |
| `PlayerIsStillNear` | Player remains detected |
| `PlayerHasGone` | Player left detection |
| `TookDamage` | Enemy receives damage |
| `PlayerOnTop` | Player jumps on enemy |
| `PlayerCollision` | Physical contact with player |
| `EnemyCollision` | Contact with another enemy |
| `Exhausted` | Stamina depleted |

---

## Architecture

```mermaid
flowchart TB
    subgraph EnemyBehaviour2D
        SS["SensorySystem<br/>• Vision cone<br/>• Noise range<br/>• Collisions"]
        DS["DecisionSystem<br/>• Picks chain by<br/>trigger & probability"]
        AS["AStar2D<br/>• Pathfinding<br/>• Ground tiles"]
        
        SS --> T
        DS --> T
        
        T["EnemyActionTrigger<br/>NothingToDo, NoticedPlayerSight,<br/>PlayerCollision, TookDamage, ..."]
        T --> AC
        
        AC["ActionChain2D"]
        subgraph AC["ActionChain2D"]
            A1["Action 1"] --> A2["Action 2"] --> A3["Action 3"]
        end
    end
    
    subgraph Actions["EnemyAction2D - ScriptableObjects"]
        PatrolAction
        AttackAction
        RunToPlayerAction
        FlyToPlayerAction
        YellAction
        DefendAction
        HealAction
        StopAction
        WaitAction
        ReturnHomeAction
    end
    
    AC -.-> Actions
```

---

## License

This project is licensed under the [Riplax License](LICENSE) — free for personal and commercial use with attribution required.
