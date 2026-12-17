# Configuring Riplax

## World and characters

The demo uses metres and seconds, +Y up, and local −Z forward. Keep physics bodies at unit scale. Put the ground character origin at its feet and the flyer origin at its centre. Set the player's collision layer to 2, terrain to 1, and enemies to 3 in the Inspector. In code these are bit masks 2, 1 and 4. Include the layers that can collide with each body in its collision mask.

Add a `WorldContext3D`. Assign `player` to a `CharacterBody3D` implementing [IPlayerContext3D](../Riplax/IPlayerContext3D.cs). `GetCenter()` supplies the sight and flight target. The player's body origin is the ground destination. Set `occluderLayers` to walls and terrain and `playerLayer` to the player. Keep the player node alive while enemies use it. Have `IsDead()` return true when it dies.

Use this scene structure for an enemy. Child names are case sensitive.

```text
Guard (CharacterBody3D with Guard.cs)
  CollisionShape3D
  Sensors (SensorySystem)
  DecisionSystem (RandomDecisionSystem or UtilityDecisionSystem)
  Agent (NavigationAgent3D, ground only)
  Audio (AudioStreamPlayer3D, optional)
  AnimationPlayer (optional)
  AnimationTree (optional)
```

Assign `World` on the enemy before it enters the tree. Put Sensors at eye height. Set `patrolPoints` to two or more markers outside the moving body. Enemy roots inherit physics, queue and sensing logic. If you override `_Ready`, `_PhysicsProcess` or `_ExitTree`, call the base implementation.

### Custom enemy

Save this example as `Guard.cs`. The game decides how a hit changes health and what an attack costs. The signal lets another script apply the effect.

```csharp
using Godot;
using Riplax;

public partial class Guard : EnemyBehaviour3D, IEnemyContext3D
{
    [Signal] public delegate void AttackedEventHandler(string attackName);
    [Export] public float hp = 5;

    public bool TookDamageInThisFrame { get; set; }
    public bool Exhausted { get; set; }
    public (float reduction, float hitCost) DamageReduction { get; set; }

    public bool IsDead() => hp <= 0;
    public bool CanAttack() => !IsDead();
    public void Heal(float amount) => hp += amount;

    public void AttackCallback(string attackName, float cost)
    {
        TryDeductFromParam("Stamina", cost);
        EmitSignal(SignalName.Attacked, attackName);
    }

    public void Hit(float damage)
    {
        hp -= damage * (1 - DamageReduction.reduction);
        TryDeductFromParam("Stamina", DamageReduction.hitCost);
        TookDamageInThisFrame = true;
    }
}
```

Add an `EnemyParameter` named Stamina to `parameters` and set `maxValue` and `recoverySpeed`. Each enemy starts at the maximum and recovers per second up to that cap. Explicit deductions can take a value below zero. Use `TryGetParamValue`, `TryGetParamMaxValue`, `TrySetParamValue` and `TryDeductFromParam`. Set `Exhausted` from your game rules.

## Chains and decisions

Build the solution before creating resources. Add an `ActionChain3D` to `actionChains`. Configure the trigger and create each action resource in the `actions` array. Save reusable resources as .tres files or keep them embedded. Treat configuration as read-only during play. Chains are grouped at startup. Timers, queues, parameter values, paths, memory and random generators belong to the enemy.

The default trigger order is shown below. Add triggers to `triggerPriorities` to put them first in your chosen order. Unlisted triggers keep their relative order. An absent, empty, unavailable or cooling-down chain allows a lower priority choice.

| Trigger | Condition |
|---|---|
| Exhausted, TookDamage | Context flag set by the game |
| PlayerOnTop, PlayerCollision, EnemyCollision | Contact on top, another player contact, or contact with another enemy |
| Unreachable | Path request failed or stuck retries ran out |
| NoticedPlayerNoise, NoticedPlayerSight | First audible or visible contact |
| PlayerIsStillNear | Continuing contact through either sense |
| SuspiciousSound | A heard noise event or an ally alert |
| PlayerHasGone | Previously detected, now neither visible nor audible |
| NothingToDo | Idle fallback, also used when the player is dead |

For a player landing on a stationary body, forward the landing contact from the player as in [Player.cs](../Demo/Player.cs). You can also call `Sensors.SetTrigger` from your own collision code.

- `RandomDecisionSystem` uses nonnegative relative `probability` weights. All zero gives a uniform choice. A nonzero `randomSeed` repeats the random stream for the same sequence of decisions.
- `UtilityDecisionSystem` picks the highest score. Start at `score`, add `nearPlayer` times proximity (1 at the enemy, falling linearly to 0 at vision range), add `inSight` for visible contact, then add `parameterWeight` times current value divided by maximum for the named parameter. Ties keep the first chain.
- To replace the picker, subclass `DecisionSystem`, override `Pick(List<ActionChain3D> items)` and optionally `Score`. Read the current `Enemy`. The candidate list is reused.
- `aggression` is the per-decision probability of admitting each Aggressive chain. A value of 1 admits all. A positive `leashDistance` excludes aggressive choices aimed beyond that distance from home and sends an enemy home if it strays outside.

### Action lifecycle

An action passes `CanExecute` before starting. Keep that check free of side effects because the picker also checks the first action. Successful completion starts the next queued action. Timeouts, failures and cancellations discard the rest of the chain. `ClearActionChain()` cancels it explicitly. Death cancels the chain and disables physics processing. `CurrentAction`, `ActionState` and the `ActionEnded` signal expose progress. On action end its `cooldown` starts, including after cancellation or failure.

Keep `overrideInterruptions` off for the original collision and notice rules. Enable it to select any combination of Collision, Damage, Notice, Lost, Sound, Exhausted and Enemy in `interruptOn`. An empty selection blocks those interruptions. Timeout, death and leash handling still apply.

| Action | Setup |
|---|---|
| ReturnHomeAction, PatrolAction | Return to spawn, or cycle through patrol points with a stop at each. Both use the actor's navigation mode. |
| RunToPlayerAction, FlyToPlayerAction | Use on a ground or flying actor respectively. Set speed, turn delay and timeout. Queue AttackAction next. |
| AttackAction | Requires permission and a clear sight line. Calls AttackCallback with the resource name and cost at attack start. Set the resource name for distinct attacks. |
| DefendAction | Holds damage reduction and hit cost for a random time. Clearing the action restores both to zero. |
| HealAction, YellAction | Heal after the animation or play an alert. Audio clips are optional. |
| StopAction, TurnToPlayerAction | Halt or face the sampled player position after a delay. |
| WaitTimeAction, WaitParameterAction | Wait for a duration, a full parameter or a value above zero. |
| InvestigateAction | Visit a sound, then turn to search. Enable searchLastPosition for a PlayerHasGone chain and set memoryTime. |
| JumpBackAction | Jump away from the current facing direction with jumpForce and horizontalSpeed. |

For animation use a root state machine in `AnimationTree` with playback at `parameters/playback`. Add Idle and the states named on your actions. Connect them with transitions. Attack, Heal and Yell expect non-looping states. Keep their timeouts longer than entry, playback and exit. Without a tree these actions continue on the next physics tick. The demo builds a small state machine in `Demo.Model`.

### Custom action

Save as `LookAroundAction.cs` and rebuild. Add the new resource to a chain. Use locals in `Execute` for progress. The same resource can run on many enemies.

```csharp
using System.Collections;
using Godot;

namespace Riplax
{
    [GlobalClass]
    public partial class LookAroundAction : EnemyAction3D
    {
        [Export] public float duration = 2f;

        public override bool CanExecute(EnemyBehaviour3D e) => duration > 0;

        public override IEnumerator Execute(EnemyBehaviour3D e)
        {
            e.Stop();
            while (e.ActionTime < duration)
            {
                e.RotateY(Mathf.Tau * e.Delta / duration);
                yield return null;
            }
        }

        public override bool InterruptibleByCollision => true;
        public override bool InterruptibleByNotice => true;
        public override float Timeout => 0;
    }
}
```

Yield `null` for the next physics tick. Finishing the iterator succeeds. Yield `EnemyActionState.Failed` to abort the chain. Override `Break` to undo persistent changes on interruption. A zero timeout disables the independent deadline.

## Detection, memory and cost

`visionSector` and `verticalSector` are full angles in degrees. The ray checks walls. `useProximityArea` adds an Area3D broad phase and `useAttackVolume` adds a spherical ShapeCast3D against the player layer. Otherwise ranges use centre distance. Configure sizes before spawning. Read cached detection via `CanSeePlayer()`, `CanHearPlayer()`, `Detected` and `InAttackRange`.

- `noiseReactionRange` preserves proximity hearing. For distinct sounds enable `investigateSounds`, configure SuspiciousSound and call `world.MakeNoise(position, intensity)`. Hearing radius is range times intensity. Supply a navigable position.
- A positive `communicationRange` opts an enemy into sending and receiving alerts. On contact the sender shares its last known target with nearby listeners. Alerts use the sound chain.
- `reactionDelay` requires sustained contact. With positive `memoryTime` pursuit uses the last known position after loss. Enable Lost interruption to switch immediately to a search. A zero memory time retains direct tracking for an already active chase.
- `decisionInterval` sets seconds between sensory and decision updates. Zero checks every physics frame. Initial checks are staggered. Beyond a positive `farDistance`, use `farInterval`. Beyond a positive `sleepDistance`, idle processing skips movement and avoidance. Damage or noise can wake the actor. Physics and running action timers operate independently of the normal decision interval.

## Navigation

Give a ground actor an Agent. Bake a `NavigationRegion3D` for each terrain cost and set its `TravelCost`, `EnterCost` and `NavigationLayers`. Match the agent's navigation layers to allowed regions and links. Use a mesh with clearance for the actor and tune `PathDesiredDistance` and `TargetDesiredDistance` to its speed. For crowd avoidance set `AvoidanceEnabled`, `Radius`, `MaxSpeed`, `AvoidancePriority`, layers and mask on the agent. Give moving obstacles a `NavigationObstacle3D` and update its velocity. Avoidance steers local motion. A permanently blocked path needs a mesh change.

Place `TraversalLink3D` between reachable points on two regions. Set movement to Jump, Climb or Cross, set duration and jump height, and retain all agent path metadata. The actor follows an arc, vertical climb with a step over the edge, or straight crossing using body movement. Check physical clearance in both directions for bidirectional links. The demo uses layer 1 for regions and 2 for links.

Set `repathDistance` and `repathInterval` to bound target updates. A positive `stuckTime` retries a route after too little progress, up to `stuckRetries`. Configure Unreachable to wait, reposition or choose a different action.

For flight place one `FlightGrid3D` at the minimum corner of the volume. Set cell count `size`, `cellSize` and local-space `obstacles` as bounding boxes expanded by the required clearance. Rebuild with `Rebuild()` after changes. Occupancy is authored separately from physics. Out-of-bounds and occupied endpoints fail. The grid and search buffers are shared on the main thread. Each actor keeps its own route. Specialized movement can call `TryFindPath(from, target, path)` with a reusable `List<Vector3>`.

## Debugging

Enable `showGizmos` in the Inspector or press G in the demo. Coral shows vision, yellow shows hearing, green shows path segments, cyan marks the destination and magenta marks remembered contact. Labels show the queue, current action, trigger, candidate scores, parameter values, navigation and avoidance. Geometry and labels are created on demand and refreshed at 10 Hz.
