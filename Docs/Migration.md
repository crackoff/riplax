# Riplax migration

## Conventions

From the framework, sample scripts, chains and demo at `184b80d`

- Keep one type per file, block namespace Riplax, four spaces, braces on their own line. Demo scripts live outside the framework namespace.
- Use camelCase for public configuration fields, PascalCase for methods and properties, leading underscores for private runtime fields. Keep short local names, var, early returns and expression-bodied members.
- Group components, context, actions and auxiliary functions as in EnemyBehaviour2D. Keep brief comments and XML summaries for contracts.
- Keep the compact A* layout, including the aligned neighbour checks, b, s, tgt, g, h, f, o, parent, Add and the reusable path.
- Keep the action contracts, iterator-local execution state, ordered trigger checks, FIFO queue, replaceable Pick and the game's ownership of damage, cost and healing.

## Plan

1. Port the contexts, behaviour, actions, sensors, decisions and pathfinder to Godot 3D and C#. Replay the original chains with a physics tick driving Execute.
2. Check the port against the original triggers and action contracts. Correct the confirmed defects with regression tests.
3. Connect ground navigation, links, crowd movement, flight routing, detection volumes and animation transitions. Add optional behaviour and debug settings.
4. Exercise the demo and tests, profile 10, 50 and 100 enemies, then remove the previous engine project and update the setup guide.

## Source review

The ground demo queues Return Home then Patrol when idle and Stop, Turn To Player, Wait (2 s) on noise. The flyer queues Yell, Fly To Player, Attack, Wait (0.5 s) on sight. Both use RandomDecisionSystem. The example attack and heal callbacks are empty.

- AStar2D.Add skips discovered nodes, including cheaper routes. Manhattan distance exceeds diagonal travel cost. Open sorting, both Contains calls and the reconstruction stack add work. Diagonals ignore the neighbouring faces.
- Each pursuit iteration rebuilds the grid with one or two overlaps per cell. The code forces endpoints open and returns the target on failure. RunToPlayer uses scale and player direction even when the waypoint lies behind it.
- EnemyBehaviour2D stops checking on an unconfigured trigger. Loss tests previous contact alone, and continued contact requires previous sight. Condition, interruption and reset repeat the queries. Death skips cleanup, recovery can overshoot and both sensor and behaviour import editor types.
- WaitTime and TurnToPlayer expire at their requested duration. Defend can also reach its timeout at the end of the hold. WaitParameter's ternary includes the lookup in its condition. The animation helper can return before entry when a transition takes more than one frame.
- Patrol and ReturnHome assume one horizontal axis. Instant or rejected coroutines can finish while the caller is still assigning its coroutine handle.
