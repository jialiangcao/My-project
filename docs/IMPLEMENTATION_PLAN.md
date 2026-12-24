# Implementation plan

A 1v1 arena FPS (2v2 later), hosted by one of the players, built around drugs that change
your stats and what you see. Each part ends in something you can play and check.

| Part | Goal | Status |
|---|---|---|
| 1. Movement | Walk, jump, slide and look around a gray-box arena | Done |
| 2. Networking | Two players see each other move | Built, needs a test with a friend |
| 3. Combat | Rifle, health, death, respawn | Built, needs a feel check |
| 4. Match loop | Rounds, score, winner | Skipped for now |
| 5. Drug core | Pickups, stat changes, meter | Built, needs a feel check |
| 6. Perception | Drugs that alter what you see | Built, needs a feel check |
| 7. Content and polish | More drugs, balance, sound, art | Next, unless Part 4 comes first |
| 8. Later | 2v2, more weapons, Steam | |

## Rules for every part

- **The host decides** health, damage, score, drugs and the meter. Each player controls their own movement and aim.
- **Perception can lie; game state can't.** Visual effects never change real values or hitboxes.
- **Tuning lives in data files** (ScriptableObjects), not in code.
- **Never write `player1` / `player2`.** Use a list of players with a `teamId`.
- **One job per component.** Only `PlayerInputReader` knows about keys.

## Part 1: Movement

- `PlayerInputReader`: turns keyboard, mouse and gamepad into simple values.
- `PlayerMotor`: walking, jumping, sliding, gravity.
- `PlayerStance`: lowers the collider, body and camera during a slide.
- Slide: loses speed, unless timed with a landing. Jump late in a slide to leave at the speed you entered it.
- `PlayerLook`: body turning, camera tilt, cursor lock.
- `MovementSettings`: speed, jump height and other tuning values.
- `Player` prefab and `Arena` scene: nine small rooms with 4 m walls and offset doorways, the same when turned halfway round so both sides are fair.

**Done when:** you can run, jump on the low crates, climb the ramps, and it feels good to you.

## Part 2: Networking

- Netcode for GameObjects syncs the game. One player hosts and runs the match.
- `ConnectionManager`: the only class that hosts, joins or leaves. Steam plugs in here later.
  - Online: Unity's relay with a join code, so nobody needs port forwarding.
  - Local: by IP address, for the same Wi-Fi or testing offline.
- `ConnectionMenu`: host, join, and the Esc menu.
- `NetworkPlayer`: input, movement and camera run only on the player you own. Syncs sliding.
- `SpawnPoints`: one spot per player.
- `TwoPlayers` scenario: runs two players in one editor.

**Done when:** two players join by code and see each other move smoothly.

## Part 3: Combat

- `WeaponDefinition` data: damage, fire rate, magazine, spread, recoil. First one: `Rifle`.
- `WeaponController`: the shooter's screen decides what was hit; the host checks it is believable and applies damage.
- `Health`: changed only by the host.
- `Respawner`: brings a dead player back at the spawn furthest from their opponent. `MatchManager` will control this in Part 4.
- `ShotEffects`: muzzle flash, tracer, spark.
- `GameHud`: crosshair, health, ammo, hit marker, death message.

**Done when:** either player can kill the other, and both screens agree on health.

## Part 4: Match loop

- `MatchManager` (host decides): warmup, round, round end, match end.
- One life per round, first to 5 round wins.
- `teamId` for each player, score per team, spawn selection, round reset (health, ammo, position).
- `Respawner` currently brings players back after 3 seconds. `MatchManager` takes over when that happens.
- HUD: score, round countdown, round and match winner, rematch.
- Handle a player leaving mid-match.

**Done when:** a full match plays from start to winner to rematch.

## Part 5: Drug core

- `DrugDefinition` data: name, color, duration, meter cost, list of stat changes. First two: `Rush` and `Iron`.
- `DrugCatalog`: the list of every drug. A new drug must be added here, or it can't be picked up.
- `DrugSettings`: how fast the meter falls, and when overdose starts.
- `PlayerStats`: multiplies all active changes together, starting from 1 each time. `PlayerMotor` and `WeaponController` read from it.
- `DrugSystem`: carried drugs, active drugs and the 0-100 meter, owned by the host.
- `DrugPickup`: six mirrored spots, so never more than six drugs on the map. Each refills after 12 seconds with a random drug, chosen from the ones the map has fewest of.
- Every drug lasts 15 seconds.
- `DrugHud`: meter, carried drugs, active drugs with time left.

**Done when:** two overlapping drugs both apply, and your stats return exactly to normal afterwards.

## Part 6: Perception

- `PerceptionController`: reads your own drugs and meter, and fades screen effects in and out. Runs on your computer only.
- `Acid`: heals 5 health a second, but shifts colors so crates look player-purple and players look blue.
- `Mirage`: hits harder, but `HudLies` shows false health and ammo.
- The meter adds distortion from 30 upwards, getting stronger smoothly as it climbs.
- `PerceptionSettings`: distortion, lie sizes and timing. Looks are Volume Profiles in `Data/Perception`.
- "Reduce flashing and distortion" checkbox in both menus, saved per computer. It leaves Acid's colors and Mirage's lies alone, because those are the drug's downside.
- Adding a drug with a look or a lying display needs no code: set `View` or `Lies About Hud` on it.

**Done when:** your screen lies to you while your opponent's stays normal and hits stay correct.

## Extra: Practice bot

- "Practice against a bot" in the start menu. You host a private game that only your computer can reach.
- `PlayerControls`: what a player wants to do. `PlayerInputReader` fills it from keys, `BotInput` from simple rules. Everything else can't tell the difference.
- `BotInput`: fights when it sees you; otherwise heads for your rough area, a drug or a spawn point. `BotNavigation` scans the arena when practice starts and plans routes, so there is nothing to update when the map changes.
- `BotSettings` (`Data/Bots/Bot`): aim, reaction time, distance and so on.
- "Bot fights back" in the Esc menu: turn it off and the bot stands still.
- `Bot.prefab` is a variant of `Player.prefab`, so player changes carry over.

## Part 7: Content and polish

- More drugs, meter balance, sound, animation, a real arena, settings menu.

**Done when:** friends ask for another match.

## Part 8: Later

- 2v2 with team spawns and friendly-fire rules, more weapons, Steam invites.

# Handoff notes

Last updated 2026-12-24. Parts 1, 2, 3, 5 and 6 are built on the `prototype` branch (not pushed).
Part 4 was skipped for now. Either Part 4 or Part 7 comes next.
The practice bot is built too. The user is now playtesting and tuning feel and balance.

## Decisions

Agreed:

- Unity 6.7, URP, Netcode for GameObjects 3.3.1. One player hosts.
- Online play uses Unity Relay with join codes. Steam may come later. Local play by IP stays for testing.
- Each player controls their own movement (not cheat-proof, fine among friends).
- The shooter's screen decides hits; the host checks they are believable.
- Rounds (when Part 4 is built): one life each, first to 5.
- Slide: friction slows it. Pressed within 0.15 s of landing, it keeps full speed for 0.6 s. Jumping 0.4 s or more into a slide leaves at the entry speed; earlier keeps only the current speed.

Suggested, not yet agreed:

- The drug meter partly carries over between rounds.
- Built this way, easy to change: carry up to two drugs and use them with 1 and 2. The same drug twice restarts its time. Dying clears drugs and meter.

## Balance right now

- Rifle: 10 damage (halved from 20 at the user's request), so 10 hits to kill.
- Rush: 40% faster, 30% higher jump. Iron: half damage taken, 15% slower. Acid: heals 5 a second, shifts colors. Mirage: 30% more damage, false numbers.
- All drugs last 15 seconds, and there are at most six on the map (both the user's choice).

Raised with the user, not decided:

- Acid's healing exactly cancels overdose damage. Overdosing could block healing.
- Iron may be too strong now that bullets do half damage: 20 hits to kill.
- Rush has no downside of its own.
- The bot's aim (`Aim Error`) was tuned before the damage was halved.

## Not tested yet

- Two separate computers, or a built app (everything so far ran in the editor on one Mac).
- Gamepad.
- Sliding along a wall at an angle.
- How movement and combat feel to a person. There is no sound.
- Unity Relay is free only up to a limit; check it in the Unity dashboard before sharing widely.

## Things that will bite you

- **Fonts must be Static.** A dynamic TextMesh Pro font re-imports itself when a new character appears, which crashes the Player 2 editor. Only standard keyboard characters are stored now.
- **`CharacterController` stays off until the player is placed.** Switched on earlier, it drags the player back to where it was enabled.
- **Slide is Left Shift or C, not Ctrl.** macOS uses Ctrl+Space to switch input source, which swallowed the jump.
- **Player components are off in the prefab on purpose.** `NetworkPlayer` switches them on for the owner.
- Each editor copy signs in with its own profile (`ConnectionManager.SignIn`); otherwise two test players count as one person.
- **Player 2 can keep an old copy of the scene after you edit it.** `FreshSceneForPlayer2` (editor only) reloads it before play. Without that, new network objects fail with "NetworkPrefab hash was not found".
- **"NetworkConfig mismatch" when joining** means the two sides disagree on network prefabs. Check that `GlobalObjectIdHash` in `Player.prefab` and `DrugPickup.prefab` isn't 0. Editing a prefab from a script (`LoadPrefabContents`) can save it as 0; load the prefab asset, mark its NetworkObject dirty and save it again.
- The sober look is the empty `NormalView` profile, set on `PC_RPAsset`. Unity's template profile there added motion blur, bloom and vignette.
- **A bot shares the host's client id.** To tell players apart use `NetworkPlayer.All`, not `ConnectedClientsList` or `OwnerClientId`. `Health.Died` still passes a client id, so Part 4 must change that before counting kills.
- `Stat` values are saved as numbers in the drug files, so add new stats at the end.
- Players are on layer 8, `Player`. `WeaponController.wallLayers` is everything else.
- Red errors in Player 2 about `File/New Scene` or "cannot be used during play mode" come from Unity's own template and tools.

## Testing with two players

Pressing Play runs the `TwoPlayers` scenario (`Assets/_Game/Settings`), which opens a second player window.

From the command line, the `unity` CLI drives the open editor:

- `unity command script recompile`, then poll `script recompile_status`.
- `unity command editor.playmode start_scenario` / `stop_scenario`. Save the scene first, or a dialog blocks it.
- Player 2 is its own editor: `--project-path "Library/VP/<id>"`, with the id from `editor.playmode list_instances`.
- `unity command script eval --file <file.cs>` runs C# inside either player.
- `unity command netcode.gameobjects audit` finds network setup mistakes.
- Unfocused windows ignore simulated keys and clicks. For combat tests, disable `PlayerInputReader` and set its properties directly.
- Check nobody is playing before stopping play mode.
