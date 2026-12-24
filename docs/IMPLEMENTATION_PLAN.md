# Implementation plan

A 1v1 arena FPS (2v2 later), hosted by one of the players, built around drugs that change
your stats and what you see. Each part ends in something you can play and check.

| Part | Goal | Status |
|---|---|---|
| 1. Movement | Walk, jump, slide and look around a gray-box arena | Done |
| 2. Networking | Two players see each other move | Built, needs a test with a friend |
| 3. Combat | Rifle, health, death, respawn | |
| 4. Match loop | Rounds, score, winner | |
| 5. Drug core | Pickups, stat changes, meter | |
| 6. Perception | Drugs that alter what you see | |
| 7. Content and polish | More drugs, balance, sound, art | |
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
- `Player` prefab and `Arena` scene.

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

- `WeaponDefinition` data: damage, fire rate, magazine, spread, recoil.
- `WeaponController`: instant local muzzle flash; the host validates the shot.
- `Health`: changed only by the host. Death and respawn.
- Basic HUD: crosshair, health, ammo.

**Done when:** either player can kill the other, and both screens agree on health.

## Part 4: Match loop

- `MatchManager`: warmup, round, round end, match end.
- `teamId` for each player, score per team, spawn selection, round reset.
- Handle a player leaving mid-match.

**Decide first:** one life per round (suggested), or respawns to a kill count.
**Done when:** a full match plays from start to winner to rematch.

## Part 5: Drug core

- `DrugDefinition` data: name, duration, meter cost, list of effects.
- `PlayerStats`: base value times all active modifiers. `PlayerMotor` and the weapon read from it.
- `DrugSystem`: active drugs and the 0-100 meter, owned by the host.
- `DrugPickup` in the arena, plus a meter on the HUD.
- One speed drug, and overdose damage at a high meter.

**Decide first:** carry and use on demand (suggested), or use on pickup.
**Done when:** two overlapping drugs both apply, and your stats return exactly to normal afterwards.

## Part 6: Perception

- `PerceptionController`: reads the active drugs and meter; runs effects on your machine only.
- One color drug using URP Volumes.
- One lying drug: false HUD numbers or fake enemies.
- Meter tiers add distortion as it climbs.
- Setting to reduce flashing and distortion, for motion and photosensitivity.

**Done when:** your screen lies to you while your opponent's stays normal and hits stay correct.

## Part 7: Content and polish

- More drugs, meter balance, sound, animation, a real arena, settings menu.

**Done when:** friends ask for another match.

## Part 8: Later

- 2v2 with team spawns and friendly-fire rules, more weapons, Steam invites.
