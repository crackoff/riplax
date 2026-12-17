<p align="center">
  <img src="Docs/RiplaxLogo.png" alt="Riplax Logo" width="280"/>
</p>

# Riplax

Riplax is a 3D enemy AI framework for Godot 4.8 .NET. Configure action chains in the Inspector, then let each enemy choose a chain in response to sight, sound, collisions, damage or other events. Ground enemies follow navigation meshes. Flyers use the Riplax 3D A* grid.

## Run the demo

Install Godot **4.8 .NET** and the **.NET 10 SDK**. Open [project.godot](project.godot), build the C# solution and press F5. For the command line, set `GODOT` to the Godot .NET executable and run these commands in the checkout.

```sh
dotnet build Riplax.sln
"$GODOT" --headless --editor --import --path .
"$GODOT" --path .
```

The green player starts between two orange patrols. A blue flyer circles above the walls. The moving yellow box is an avoidance obstacle.

| Key | Action |
|---|---|
| WASD or arrows, Space | Move and jump |
| N | Make a noise at the player's feet |
| F | Hit nearby enemies and interrupt pursuit |
| 1, 2, 3 | Move to the jump, isolated or climb platform |
| 0 | Return to the floor |
| G | Toggle debug labels, detection ranges, routes and targets |
| R | Restart |

Press **G**, then **N**. Watch a patrol leave its route to investigate. Approach it, then break sight behind a wall and leave hearing range. Return during the search to interrupt it. Try **1** or **3** and make noise to draw a nearby guard onto a link. **2** is disconnected from the ground mesh. A flyer can still get there.

## Use Riplax in another project

Download `Riplax-X.Y.Z.zip` and its `.zip.sha256` file from [Releases](https://github.com/crackoff/riplax/releases). Verify the digest from the download directory with `shasum -a 256 -c Riplax-X.Y.Z.zip.sha256`. Use the version in the filenames.

Extract the package into the Godot project root and rebuild. It contains only `addons/riplax/` with the framework source, script UIDs and license. The automatic GitHub source archives contain the entire repository. For a development checkout you can also copy [Riplax/](Riplax/) to `addons/riplax/` along with [LICENSE](LICENSE).

Keep the script paths and UIDs stable. For upgrades, replace the whole add-on directory to remove retired files. Store game-specific actions separately. Commit the installed files with the game so a clean checkout works offline.

1. Implement `IPlayerContext3D` on the player. Assign it to a `WorldContext3D` in your level.
2. Derive your enemy from `EnemyBehaviour3D` and implement `IEnemyContext3D`. Assign its world and add a collision shape, a `Sensors` child and a `DecisionSystem` child.
3. Use a navigation region and an `Agent` for ground enemies. For flight set `flying` and assign a `FlightGrid3D` to the world.
4. Create `ActionChain3D` resources. Set each trigger and add actions in execution order. Assign the chains to the enemy.

See the [configuration and extension guide](Docs/Configuration.md) for node types, layers, triggers, action settings, custom enemies and actions. The [walking](Demo/WalkingEnemy.tscn) and [flying](Demo/FlyingEnemy.tscn) scenes contain editable examples. [Demo.cs](Demo/Demo.cs) builds the arena, animation trees and patrol points at runtime.

## Tests

After building the solution, run the core and simulation suites with the same engine executable.

```sh
"$GODOT" --headless --path . --fixed-fps 60 Tests.tscn
"$GODOT" --headless --path . --fixed-fps 60 Tests/Simulation.tscn
```

Both suites print a PASS count and return a nonzero exit code for a failed assertion. See [performance runs](Docs/Performance.md) for 10, 50 and 100 enemies, and [migration notes](Docs/Migration.md) for the original behaviour and confirmed issues.

## Release workflow

Pull requests against `main` and pushes to `main` run the builds, both suites and an installation check. The check opens a separate project with the packaged source, verifies Godot's global class registrations and reloads an action chain from disk. CI uploads the ZIP and SHA-256 file as the `riplax-source` artifact. Branch builds use the placeholder version `0.0.0`.

To run the checks locally on macOS or Linux, install Python 3 and unzip, set `GODOT` to the absolute path of the .NET editor and run `bash tools/verify.sh v1.0.0`. This writes the candidate to `dist/` and does not publish it.

To publish, tag the reviewed commit on `main` with a new stable version like `v1.0.0` and push that tag. GitHub Actions validates the tag, runs the same checks and publishes the tested files with generated release notes. The publishing job uses the repository token. It needs no personal token. Publish fixes under a new version so existing pins remain reproducible.

## License

[Riplax License](LICENSE). Attribution is required. Commercial products must also credit Riplax in their credits, documentation or About section.
