# Cave-In — Final Project Guide

Midterm → Final: the midterm built everything from code at runtime in one scene (no prefabs, OnGUI text, no audio).
The final keeps the same core idea (dodge falling rocks, gold = points but raises DANGER) and rebuilds it with
proper Unity systems. The midterm scripts are still in `Assets/Scenes/CaveIn_Simple` (switched off by
`MidtermVersion.asmdef`, so they don't compile) and a full copy is in `D:\Downloads\unity\cavein3D_MIDTERM_BACKUP`.

**Play it:** open `Assets/CaveIn/Scenes/MainMenu.unity` and press Play, or run `Build/CaveIn.exe`.
**Controls:** WASD / arrows to move, ESC or P to pause, SPACE on the menu to start.

## Folder layout
```
Assets/CaveIn/
  Scripts/Managers   GameManager.cs, AudioManager.cs
  Scripts/Gameplay   Player, Rock, Boulder, Pickup, FallMarker, Spawner, LevelSettings
  Scripts/Effects    CameraShake, TorchFlicker, Effects (particle spawn helper)
  Scripts/UI         UIManager (HUD), MenuUI, EndScreenUI
  Prefabs/ (+Effects/)  all prefabs
  Audio/             generated .wav sound effects + 2 music loops
  Animations/        Player_Idle, Player_Run, Pickup_Spin + 2 Animator Controllers
  Materials/         URP Lit materials + a no-friction Physics Material for the player
  Scenes/            MainMenu, Level1, Level2, Level3, GameOver, Victory
  Editor/CaveInBuilder.cs   editor tool: menu "Cave-In > Rebuild Project Assets" / "Build Windows Game"
```

## Requirement → where it is

### 1. Scene Management (SceneManager)
- 6 scenes, registered in Build Settings in this order: MainMenu(0), Level1, Level2, Level3, GameOver, Victory.
- `GameManager.LoadLevel()` / `NextLevel()` / `GoToMainMenu()` call `SceneManager.LoadScene(name)`.
- `SceneManager.sceneLoaded += OnSceneLoaded` — after every load, GameManager looks for a `LevelSettings`
  object. Found → it's a level, start the timer. Not found → set state from the scene name (menu / game over / victory).
- **Q: How does data survive a scene change?** `DontDestroyOnLoad(gameObject)` on GameManager and AudioManager,
  so lives, gold and the playing music are kept.
- **Q: Why is there a GameManager in every scene?** So any scene can be tested by pressing Play on it. The
  Singleton check in `Awake` destroys the extra copy if one already exists.

### 2. Prefabs and reusable GameObjects
- Prefabs: Player, Rock, Boulder, Gold, Heart, Pillar, Torch, LandingMarker, CaveDust, GameManager,
  AudioManager, and particle prefabs (RockDust, HitSparks, GoldSparkle, HeartSparkle, Celebration).
- `Spawner` has prefab references (`public Rock rockPrefab` …) and calls `Instantiate(prefab, position, rotation, parent)`.
- Reuse examples: **one `Pickup` script → two prefabs** (Gold and Heart, different `type`); the Torch and Pillar
  prefabs are placed many times in every level; the same Player prefab is in all scenes.
- Spawned objects are children of the Spawner, so `HandleStateChanged` can destroy them all at once.

### 3. Particle Systems / visual effects
- **RockDust**: burst when a rock hits the floor. **HitSparks**: player hit. **GoldSparkle / HeartSparkle**: on pickup.
- **Flame** (inside Torch prefab, looping) + flickering point light (`TorchFlicker`, Perlin noise).
- **CaveDust**: looping ambient dust in every level. **Celebration**: looping on the Victory screen.
- One-shot effects use *Stop Action = Destroy*, so they delete themselves; `Effects.Spawn()` instantiates them.
- Other feedback: `CameraShake`, red screen flash, player flashing red/yellow/green, blink while invulnerable,
  growing landing circles (`FallMarker`).

### 4. Audio Manager, music, sound effects
- `AudioManager` = Singleton + DontDestroyOnLoad with **two AudioSources**: `musicSource` (looping) and `sfxSource`.
- `PlaySFX("Gold")` looks up a `Sound` (name, clip, volume, random pitch) in an Inspector array and uses `PlayOneShot`
  (so sounds can overlap). Small random pitch stops repeated sounds sounding robotic.
- `PlayMusic` doesn't restart a clip that's already playing → menu music continues between Menu/GameOver/Victory.
- Volume slider in the menu sets `AudioListener.volume` and saves it with `PlayerPrefs`.
- Sounds: Gold, Heart, Hit, RockLand, Boulder, Click, LevelComplete, GameOver, Victory + MenuMusic, LevelMusic.
  All were synthesized by the editor tool (sine/square/noise waves written to .wav), so there are no copyright issues.

### 5. Game Manager and game state
- `enum GameState { MainMenu, Playing, Paused, LevelComplete, GameOver, Victory }`, changed only in `SetState()`.
- C# events: `OnStateChanged`, `OnGoldCollected`, `OnPlayerHit`, `OnLifeGained`. UIManager and Spawner **subscribe**
  instead of checking every frame (Observer pattern). They unsubscribe in `OnDestroy`.
- Pause: `Time.timeScale = 0` (freezes physics, animation, `Time.deltaTime`). UI uses `Time.unscaledDeltaTime` and
  `WaitForSecondsRealtime` so it still animates while paused.
- Greed mechanic: `Danger = startDanger + elapsed * dangerPerSecond + LevelGold * dangerPerGold`.
  Rocks' fall speed and spawn rate are multiplied/divided by Danger.
- High score saved with `PlayerPrefs` (only when you escape — gold is lost if you die).

### 6. UI Management and player feedback (uGUI Canvas)
- Canvas with CanvasScaler (Scale With Screen Size, 1920×1080) so it fits any resolution.
- HUD (`UIManager`): gold, heart icons (one Image per life), DANGER text that grows & turns yellow when you take gold,
  time Slider used as an escape progress bar, level name, fading level banner (CanvasGroup alpha).
- Panels: Pause (Resume / Main Menu), Level Complete (stats + Next Level), How To Play.
- Buttons are wired in the Inspector (Button → OnClick) to public methods like `UIManager.Resume()`.
- EventSystem uses `InputSystemUIInputModule` because the project uses the new Input System.

### 7. Animations, physics, collisions, triggers
- **Animator**: Player prefab → child "Visual" has an Animator with `Player.controller`: states Idle and Run,
  float parameter `Speed`, transitions `Speed > 0.1` / `Speed < 0.1`. `Player.Update` calls
  `animator.SetFloat("Speed", input.magnitude)`. Gold/Heart use `Pickup.controller` (spin + float loop).
  The Animator is on a child so the animation never fights the Rigidbody moving the root.
- **Physics**: Player has a Rigidbody (rotation frozen, interpolation) moved by setting `linearVelocity` in
  `FixedUpdate`; a zero-friction Physics Material lets it slide along walls. Walls and pillars are colliders.
  Rocks are Rigidbodies with constant downward velocity. Boulders (Level 3) use real gravity + friction: launched
  once with `Launch(velocity)`, then they roll and bounce off pillars.
- **Collisions** (`OnCollisionEnter`): Rock hits Player → `TakeHit()`; Rock hits floor → dust + sound + shake.
  Boulder hits Player → damage; hits a "Wall"-tagged collider → breaks.
- **Triggers** (`OnTriggerEnter`): Gold/Heart have *Is Trigger* colliders + kinematic Rigidbody; walking through them collects.
- Tags used: Player, Ground, Wall. Components found with `GetComponentInParent<Player>()`.

### 8. Gameplay flow, levels, challenges, win/lose
Menu → Level 1 → Level 2 → Level 3 → Victory, or GameOver whenever lives reach 0.

| Level | Time | Rock interval | Extra challenge |
|---|---|---|---|
| 1 The Upper Tunnels | 30 s | 0.55 s | — |
| 2 The Deep Shaft | 40 s | 0.45 s | 2 pillars block movement, heart pickups |
| 3 The Great Collapse | 45 s | 0.4 s | 3 pillars + rolling boulders every 3.5 s |

- Level difference = only `LevelSettings` values in each scene (data-driven, no new code per level).
- **Win a level:** survive the timer. **Win the game:** clear Level 3. **Lose:** lives reach 0 ("BURIED!", gold lost).
- Fairness: 1 s invulnerability after a hit, landing circles warn you, pickups blink before disappearing.

## Likely exam questions (short answers)
- *Update vs FixedUpdate?* Update = every frame (input, timers, UI). FixedUpdate = fixed physics step (Rigidbody velocity).
- *Collision vs Trigger?* Collision = solid, objects push each other, `OnCollisionEnter(Collision)`. Trigger = no pushing,
  just detection, `OnTriggerEnter(Collider)`. At least one object needs a Rigidbody.
- *What is a Singleton?* A class with one shared instance (`static Instance`) reachable from anywhere.
- *What is a prefab?* A saved GameObject template; changing the prefab updates every instance.
- *Why `Time.deltaTime`?* Makes movement frame-rate independent.
- *How do you add a Level 4?* Duplicate Level3 scene, change its LevelSettings, add "Level4" to Build Settings and to
  `GameManager.levelScenes`.
- *What does `DontDestroyOnLoad` do?* Moves the object to a special scene that isn't unloaded on `LoadScene`.

## Editor tool
`Cave-In > Rebuild Project Assets` regenerates all materials, audio, animations, prefabs and scenes (it overwrites manual
scene edits!). `Cave-In > Build Windows Game` builds `Build/CaveIn.exe`.
