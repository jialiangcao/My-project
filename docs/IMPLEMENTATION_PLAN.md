# Implementation plan

A 1v1 arena FPS (2v2 later), hosted by one of the players, built around abilities on
a hotbar. Each part ends in something you can play and check.

| Part | Goal | Status |
|---|---|---|
| 1. Movement | Walk, jump, crouch and look around a gray-box arena | Done |
| 2. Networking | Two players see each other move | Built, needs a test with a friend |
| 3. Combat | Rifle, health, death, respawn | Built, needs a feel check |
| 4. Match loop | Rounds and an endless score | Built |
| 5. Abilities | Pick 8 of 11 abilities before the game | Built, needs a feel check |
| 6. Perception | Dropped with the drug idea | Removed |
| 7. Content and polish | More abilities, balance, sound, art | Next |
| 8. Later | 2v2, more weapons, Steam | |

## Rules for every part

- **The host decides** health, damage, score, abilities and cooldowns. Each player controls their own movement and aim.
- **Tuning lives in data files** (ScriptableObjects), not in code.
- **Never write `player1` / `player2`.** Use a list of players with a `teamId`.
- **One job per component.** Only `PlayerInputReader` knows about keys.

## Part 1: Movement

- `PlayerInputReader`: turns keyboard, mouse and gamepad into simple values.
- `PlayerMotor`: Counter-Strike movement. 64 times a second on the ground: friction, then acceleration. Air strafing and counter-strafing come from the same formulas.
- `PlayerStance`: standing or crouched collider and eye height.
- `HumanoidBody`: chooses the animation (`Wretch.controller`) from how the player moves, bends the spine to the aim, puts both hands on the gun and moves the hitboxes with the bones. Nothing extra is sent over the network.
- Keys: Shift walks, C crouches.
- `PlayerLook`: body turning, camera tilt, cursor lock.
- `MovementSettings`: in CS units (1 unit = 2.54 cm), with the matching CS2 console setting in each tooltip.
- `Player` prefab and `Arena` scene. The map is a dungeon of about 35 x 45 m: a central hall with a raised platform, a spawn room at each end, and side rooms and corridors looping around. One half is the other turned around, so it's fair. Orange fires are north, blue fires are south.
- The dungeon is under `Dungeon` in the scene, on a 5 m grid. Each piece holds its model and its colliders, so moving the piece moves both. Models are at 1.25 scale and share `Dungeon.mat`.
- Look: the `Look` object holds a global Volume with `Settings/DungeonLook.asset` (tonemapping, bloom, colour, vignette, grain, ambient occlusion). Nearly all light comes from the fires; ambient light is set in Lighting > Environment.
- `VolumetricFogFeature` on `Assets/Settings/PC_Renderer` draws the lit fog at a quarter of the resolution, using `Shaders/VolumetricFog.shader`. Tune it on `DungeonFog.mat`. URP 17.7 contains an unannounced fog of its own behind `VOLUMETRIC_FOG`; it's off by default, so we don't use it. The Mobile quality level has neither fog nor ambient occlusion.
- `Art/DungeonMaps`: maps made from the pack's textures. `Dungeon_Mask` is occlusion (green) and smoothness (alpha), `Dungeon_Cavity` darkens cracks in direct light too, `FogNoise` is the 3D noise for the fog.
- `LiveLight` makes fires flicker and marks flashes. Both obey "Reduce flashing". Players glow faintly so they can be seen in the dark.
- Lights with shadows are the main cost. Ceilings and floors don't cast any, to save time.
- Character, animations and AK-47 are CC0 (free for any use); sources and licenses are in `Art/Wretch` and `Art/AK47`. Effect textures in `Art/Effects` were made for this project.
- Effects are prefabs in `Prefabs/Effects` and materials in `Materials/Effects`. `OneShotEffect` plays once (impacts, explosion, heal). `AppearingEffect` grows in, stays and leaves (statuses, storm, bomb); the status ones are under `StatusFX` in the Player prefab, wired up in `StatusVisuals`.
- Own shaders: `Game/Effect Particle`, `Game/Growing` (roots, vines, ice crystals), `Game/Energy Shell` (shield, ice, bomb), `Game/Screen Effect` (what covers your own screen).
- Dungeon models: free demo of "PSX / Modern Retro Modular Dungeon Assets" by 046Games (https://046games.itch.io/psx-dungeon), in `Art/ModularDungeon` with its license. Fine to ship in a game, but the raw files must not be shared, so take them out before making the repo public. They are glTF files, imported by the `com.unity.cloud.gltfast` package. Meshes named `colonly` are hidden on purpose.

**Done when:** you can run, jump and crouch, and it feels good to you.

## Part 2: Networking

- Netcode for GameObjects syncs the game. One player hosts and runs the match.
- `ConnectionManager`: the only class that hosts, joins or leaves. Steam plugs in here later.
  - Online: Unity's relay with a join code, so nobody needs port forwarding.
  - Local: by IP address, for the same Wi-Fi or testing offline.
- `ConnectionMenu`: host, join, and the Esc menu.
- `NetworkPlayer`: input, movement and camera run only on the player you own. Syncs crouching.
- `SpawnPoints`: one spot per player.
- `TwoPlayers` scenario: runs two players in one editor.

**Done when:** two players join by code and see each other move smoothly.

## Part 3: Combat

- `WeaponDefinition` data: body and head damage, fire rate, recoil. First one: `Rifle`. One shot per click, unlimited ammo.
- `WeaponController`: the shooter's screen decides what was hit; the host checks it is believable and applies damage.
- `Hitbox`: 14 of them on the body parts, about 2.05 m tall and broad (the user asked for bigger than real size) and moving with the pose. Bullets hit these; the wider `CharacterController` is only for bumping into things.
- `Health`: changed only by the host.
- `Respawner`: moves a player to a spawn point when `RoundManager` says so.
- `ShotEffects`: muzzle flash, smoke, flying `Bullet`, casing, and the impact for what was hit. The hit itself is decided instantly by the host; the bullet is only a picture.
- `GunView`: recoil, bolt, sway, casting pose, dropping the gun on death. `ViewArms`: the arms you see on your own gun.
- `GameHud`: crosshair, health, status effects, hit marker (gold for a headshot).

**Done when:** either player can kill the other, and both screens agree on health.

## Part 4: Match loop

- `RoundManager` (on the NetworkManager object, host decides): a death ends the round and gives the opponent a point.
- After 3 seconds everyone goes back to their spawn with full health and all abilities ready. Storms, bleeding and roots are cleared.
- Nobody can be hurt between rounds, so a winner who is still bleeding can't turn it into a draw.
- The score is on `NetworkPlayer`. It never ends, and starts again when a new opponent joins.
- `RoundScreen`: score, the "Foe vanquished" or "You died" banner, and the fade that hides the reset.
- Left for later: `teamId` and team scores (2v2), a winning score, rematch.

**Done when:** rounds follow each other and both screens agree on the score.

## Part 5: Abilities

- `AbilityDefinition` data (`Data/Abilities`): type, description, color, cooldown, amount, duration, radius. `AbilityCatalog` there lists them all.
- `Loadout`: the 8 abilities you bring, saved per computer. `LoadoutMenu` on the start screen changes it. It's sent to the host once, on joining.
- Keys: Q, E, R, F, V, 1, 2, 3.
- `AbilitySystem`: the hotbar, owned by the host. Shield, Heal, Swords, Ice Box and Grasp work at once. Bleed, Root, Storm, Chain, Blind and Explosive load your next shot. The cooldown starts when you fire it, hit or miss. Pressing the key again unloads it; pressing another swaps.
- `StatusEffects`: everything affecting a player and for how long (`StatusType`). `CanAct` and `CanMove` are what frozen, stunned and rooted switch off. `Health` holds the shield, because damage meets it first.
- `GroundZone`: a circle on the floor below where the shot landed. `Storm.prefab` hits every second; `Bomb.prefab` hits once, at the end. Blue is yours, red is theirs.
- `StatusVisuals`: effects on the body. `PlayerBars`: health and effects over opponents you can see, hidden by walls. `StatusRow` and `StatusChip`: the pictures with timers both HUDs share (pictures in `Data/UI/StatusIcons`).
- A new ability needs a new `AbilityType`, a data file in the catalog, and a case in `AbilitySystem`. A new effect needs a `StatusType` and a line in `StatusList`.

**Done when:** they all work for host and guest, and a fight feels fair.

## Extra: Practice bot

- "Practice against a bot" in the start menu. You host a private game that only your computer can reach.
- `PlayerControls`: what a player wants to do. `PlayerInputReader` fills it from keys, `BotInput` from simple rules. Everything else can't tell the difference.
- `BotInput`: fights when it sees you; otherwise heads for your rough area or a spawn point. Uses abilities at random when they make sense. `BotNavigation` scans the arena when practice starts and plans routes, so there is nothing to update when the map changes.
- `BotSettings` (`Data/Bots/Bot`): aim, reaction time, distance and so on.
- "Bot fights back" in the Esc menu: turn it off and the bot stands still.
- `Bot.prefab` is a variant of `Player.prefab`, so player changes carry over.

## Part 7: Content and polish

- More abilities, balance, sound, animation, a real arena, settings menu.

**Done when:** friends ask for another match.

## Part 8: Later

- 2v2 with team spawns and friendly-fire rules, more weapons, Steam invites.

# Handoff notes

## UI look and transitions

- The game is called Dungeons and Dracos.
- Look: simple, after Dark and Darker. Flat near-black panels, thin grey lines, bone-colored text, dark red for health. No gold and no ornament: the user disliked an ornate version.
- Abilities show as muted square pictures: `AbilityDefinition.icon`. Names appear only on the Abilities tab.
- `Prefabs/SettingsPanel` holds the settings: mouse sensitivity, resolution, full screen, reduce flashing, volume, ambience. The Settings tab and the Esc menu each use a copy. `LookSettings` stores the sensitivity, which multiplies the one on the Player prefab. Unity remembers the screen size for built games, and in the editor resolution and full screen do nothing.
- `MenuPages` switches the three tabs. `LoadoutMenu` runs the Abilities tab, and `AbilityCard` is one slot.
- `ScreenTransition` is the fade to black, on its own canvas above everything. Call `Run(...)`. The tips are on the `Transition` object. A new `Run` cancels the one before, so check `IsBusy` first when that matters.
- `docs/ui-art/icons.py` paints pictures into `docs/ui-art/out` (create it first). `frames.py` then mutes them, and makes the line and shade sprites in `Art/UI`.
- Fonts (OFL): IM Fell for headings and buttons, Cormorant Garamond for the rest and all numbers. Its digits were swapped for full-height ones. They hold only basic English characters and must stay Static. After rebuilding one, Player 2's window can show scrambled text until its scripts reload.

## Sound

- The user wants it grounded and realistic, with a clear warning for every spell.
- `SoundCue` (`Data/Sounds`) is one sound: its recordings, volume and how far it carries. Swap a recording by dragging another clip into `clips`. There is no Audio Mixer; `SoundCue` and `SoundSettings` (volume, ambience) do that job.
- `SoundVoice` plays them. Voices are made and reused by themselves. Walls between you and a sound make it duller. Whoever calls `Hold` must call `Stop` once.
- Spell warnings: `AbilityDefinition.warning` plays for everyone nearby when a spell is used or loaded, and `held` for as long as it's loaded. `Spell Release` is added to a shot that carries one. A new ability needs its own warning.
- Where the rest is set: `PlayerSounds` (steps, jump, pain, death), `ShotEffects`, `AppearingEffect`, `OneShotEffect`, `FallingProp`, `ChainLinks`, `Bullet`, `GameHud`, `RoundScreen`, `MenuSounds`, and `ConstantSound` (torches and the `DungeonSound` object, which also has the echo).
- Walking with Shift and crouching are silent, as in Counter-Strike.
- Clips are CC0, cut and evened out by `docs/sound/build.py`. Sources are in `Audio/SOURCES.txt`. The rifle is a real AK-47.

## Holding the gun

- `LeftGrip` and `RightGrip` on the gun place the wrists. `Data/Visuals/LeftHandPose` and `RightHandPose` bend the fingers, for both your own arms and the body others see.
- The poses were made by closing each finger until it touched this gun, so another gun needs new ones.
- `HandLight` on the camera dimly lights your own hands and gun. Its range is about a metre.

## Decisions

Agreed:

- Unity 6.7, URP, Netcode for GameObjects 3.3.1. One player hosts.
- Online play uses Unity Relay with join codes. Steam may come later. Local play by IP stays for testing.
- Each player controls their own movement (not cheat-proof, fine among friends).
- The shooter's screen decides hits; the host checks they are believable.
- Rounds: one life each, and the score counts up forever for now (the user's choice, replacing first to 5).
- Movement copies CS2, and sliding was removed (the user's choice). Values from the CS2 settings dump in SteamDatabase/GameTracking-CS2: accelerate 5.5, friction 5.2, stopspeed 80, airaccelerate 12, air wish speed 30, gravity 800, jump 302, AK-47 speed 215. Formulas from `gamemovement.cpp` in Valve's source-sdk-2013.
- From memory, not confirmed by a Valve source: walk 0.52, crouch 0.34, the 1.1 bunny hop limit, and scaling ground acceleration by run speed even when walking or crouched (without that, crouch speed is below stopspeed and you can't start moving).

Agreed for abilities (user's numbers): body 4, head 8; shield 15 for 5 s; heal 25; bleed 3/s for 8 s; root 3 s; storm 3/s for 8 s; swords 5/s for 5 s; ice box heals 10/s for 4 s; grasp stuns 2 s; blind 3 s; explosive goes off after 2 s.

Chosen while building, not yet confirmed by the user:

- Explosive deals 25 in 4 m, and nothing to its caster. Swords reach 2.6 m. Grasp waits 3 s, works once, and only bullets set it off.
- Ice Box blocks all damage, including bleeding. Effects still land on a frozen player. You can still look around while frozen or stunned.
- Chain pulls the shooter at 22 m/s and stops 2 m away. It lifts you over ledges and waist-high things in the way.
- A bot brings 8 random abilities.
- Run speed is the AK-47's. Moving doesn't make shots less accurate, unlike CS2.
- A shot carrying an ability also does its normal damage.
- Every round starts with all abilities ready, for both players.
- Recoil stays where it kicked; it doesn't drift back.

## Balance right now

- Rifle: 4 shots a second, no spread. 25 body shots (about 6 s) or 13 headshots (about 3 s) to kill, if none miss.
- Cooldowns: Shield 15, Heal 25, Bleed 16, Root 20, Storm 22, Chain 14, Swords 20, Ice Box 35, Grasp 18, Blind 20, Explosive 18 seconds. Healing and shield together undo at most about 3.1 damage a second.
- The bot killed a strafing player who never fought back in about 10 s. `Aim Error` is the main difficulty setting.

## Not tested yet

- Two separate computers, or a built app (everything so far ran in the editor on one Mac).
- Gamepad.
- Bunny hopping and air strafing by hand.
- How movement and combat feel to a person.
- Sound was chosen and balanced by measuring, not by listening. Someone needs to hear it.
- Unity Relay is free only up to a limit; check it in the Unity dashboard before sharing widely.

## Things that will bite you

- **Fonts must be Static.** A dynamic TextMesh Pro font re-imports itself when a new character appears, which crashes the Player 2 editor. Only standard keyboard characters are stored now.
- **`CharacterController` stays off until the player is placed.** Switched on earlier, it drags the player back to where it was enabled.
- **Don't put crouch on Ctrl.** macOS uses Ctrl+Space to switch input source, which swallowed the jump.
- **Player components are off in the prefab on purpose.** `NetworkPlayer` switches them on for the owner.
- Each editor copy signs in with its own profile (`ConnectionManager.SignIn`); otherwise two test players count as one person.
- **Player 2 can keep an old copy of the scene after you edit it.** `FreshSceneForPlayer2` (editor only) reloads it before play. Without that, new network objects fail with "NetworkPrefab hash was not found".
- **"NetworkConfig mismatch" when joining** means the two sides disagree on network prefabs. Check that `GlobalObjectIdHash` in `Player.prefab`, `Bot.prefab`, `Storm.prefab` and `Bomb.prefab` isn't 0. Editing a prefab from a script (`LoadPrefabContents`) can save it as 0; load the prefab asset, mark its NetworkObject dirty and save it again.
- The normal look is the empty `NormalView` profile (`Assets/_Game/Settings`), set on `PC_RPAsset`. Unity's template profile there added motion blur, bloom and vignette.
- **A bot shares the host's client id.** To tell players apart use `NetworkPlayer.All`, not `ConnectedClientsList` or `OwnerClientId`. `Health.Died` passes a client id, so score with `NetworkPlayer.Died` instead.
- `AbilityType` values are saved as numbers in the ability files, so add new ones at the end.
- The body is built 1.83 m tall and scaled by the `Body` object (1.12). `PlayerStance` heights and the camera height must match it by hand.
- Hitboxes are triggers on layer 9, `Hitbox`. Bullets skip the shooter's own.
- Players are on layer 8, `Player`. `WeaponController.wallLayers` is everything else, hitboxes included; wall checks skip those by ignoring triggers.
- Red errors in Player 2 about `File/New Scene` or "cannot be used during play mode" come from Unity's own template and tools.
- After changing Storm or Bomb by script, compare `GlobalObjectIdHash` in the saved file with the loaded prefab. It can be saved stale.
- Dark smoke can't be seen in the dungeon. Give effects some colour of their own.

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
