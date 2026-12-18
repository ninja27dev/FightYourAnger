# MUGSHOT MAYHEM - Game Design Document & Architecture Guide

---

## 1. Game Design Summary

**Title:** MUGSHOT MAYHEM  
**Genre:** 2.5D Slapstick Photo Brawler & Fighting Simulator  
**Style/Inspiration:** Punch-Out!! meets Fall Guys — vibrant, comedic, over-the-top cartoon physics  
**Target Platforms:** PC (Windows / Mac) and Mobile (Android / iOS)  
**Target Audience:** Casual & Midcore players, families, party-game enthusiasts, streamers  

### High Concept
"MUGSHOT MAYHEM" is a side-scrolling slapstick fighting simulator where the signature hook is **Your Face in the Fight**. Players upload a photo of their own face—cropped into a circular mugshot and dynamically warped with animated cartoon expressions (Normal, Angry, Hurt, Dizzy, Victory)—which is mapped directly onto their character's head. Furthermore, players can upload a photo of a friend, coworker, or celebrity caricature into the **Rival Face slot**, turning the mini-bosses and multi-phase final boss into a personal slapstick grudge match.

### Core Gameplay Loop
1. **Prepare & Customize:** Pick or adjust your Mugshot and your Rival's Mugshot with scale, rotation, positioning, and brightness sliders.
2. **Brawl in 2.5D Lanes:** Walk, shift depth lanes (foreground / background), jump, punch, heavy hook, dodge/dash, and guard against waves of street thugs and ninja acrobats.
3. **Build Combos & Juice:** String together hits to trigger screen shakes, hit-stop frame freezes, and comic-book word bubbles ("BONK!", "POW!", "OOF!", "WHAM!", "KAPOW!").
4. **Comedic Defeats:** Enemies are knocked out with spinning cartoon stars, "poof" clouds, and fly backwards off-screen in exaggerated arcs. No gore, blood, or realistic violence.
5. **Level Up & Progress:** Earn coins and XP across 3 character tiers (Rookie $\rightarrow$ Fighter $\rightarrow$ Legend), unlocking 3-hit combos, invulnerable dashes, shields, special flurries, golden champion outfits, and the cinematic Megaton Finisher.
6. **Conquer 3 Stages:** Battle through Back Alley, Neon Rooftop hazards, and the 3-phase Rival's Fortress climax.

---

## 2. Complete Folder & Asset Structure

```
app/
├── Assets/
│   ├── Editor/
│   │   └── CraftBuild.cs          # Automated procedural scene generator & player builder
│   ├── Resources/                 # Fonts, procedural materials, default avatars
│   ├── Scenes/
│   │   └── MainGame.unity         # Master game scene with 2.5D arena, lighting, UI canvas
│   └── Scripts/
│       ├── CameraFollow.cs        # 2.5D camera tracking, dynamic hit zoom, screen shake, parallax
│       ├── CombatSystem.cs        # Hit registration, damage scaling, combo counter, hit-stop
│       ├── ComicPopups.cs         # Floating comic popups ("POW!"), dizzy stars, poof particles
│       ├── EnemyAI.cs             # Thugs, Ninjas, Mini-Bosses, 3-Phase Rival Boss AI
│       ├── FaceSystem.cs          # Local photo loader, circular crop, expression warper, storage
│       ├── GameManager.cs         # State machine, pause, difficulty modes, CLI runners
│       ├── LevelManager.cs        # 3 Stages, wave spawner, boss transitions, victory triggers
│       ├── PlayerController.cs    # 2.5D lane movement, jumping, 3 progression tier combat moves
│       ├── ProgressionSystem.cs   # XP, coins, gym upgrades, level-up unlocks
│       ├── SelfTestRunner.cs      # Automated verification runner for --screenshot & --self-test
│       ├── SoundManager.cs        # Procedural funk chiptune BGM, slapstick SFX, mobile haptics
│       ├── StageHazard.cs         # Rooftop steam vents, falling AC units, neon hazards
│       ├── UIManager.cs           # Main menu, HUD, Face Customizer, Upgrades screen, Touch controls
│       └── VisualCharacter.cs     # 2.5D puppet assembly, outfit variations, dynamic face swaps
├── Build/
│   ├── Game.exe                   # Compiled standalone Windows 64-bit executable
│   └── UnityPlayer.dll
├── Logs/
│   └── build.log                  # Compiler and asset pipeline diagnostics
├── Packages/
│   └── manifest.json              # Package dependencies (uGUI, audio, physics, image conversion)
├── ProjectSettings/
│   └── ProjectVersion.txt         # Unity version definition (6000.5.6f1)
├── MECHANICS.md                   # Full numeric parameters and balance specifications
├── mechanics.json                 # Machine-readable mechanics schema for automated tests
└── DESIGN_SUMMARY.md              # Complete design document and architecture specification
```

---

## 3. Core Scripts Architecture & Class Responsibilities

1. **`FaceSystem.cs`**
   - Signature photo-mapping engine.
   - Circular crop algorithm with bilinear sampling and anti-aliased edge feathering.
   - Expression warping overlays: `Normal`, `Angry` (tinted flush + brow lines), `Hurt` (bruise tint + bandaid + sweat tear), `Dizzy` (spiral swirling eyes), `Victory` (gleaming smile + blush).
   - Local on-device storage in `Application.persistentDataPath/MugshotFaces/`. No network or remote server transmissions.
   - Built-in safety notice modal and face removal/report reset options.

2. **`PlayerController.cs`**
   - 2.5D lane navigation: Left/Right ($X \in [-18, 18]$) and Depth lanes ($Z \in [-2.0, 2.0]$).
   - Jump arc with $-28\,\text{m/s}^2$ snappy arcade gravity.
   - Level 1 "Rookie": 100 HP, basic jab & kick.
   - Level 2 "Fighter": 150 HP, 3-hit combo chain, invincible dash, 75% damage-reducing guard, special flurry.
   - Level 3 "Legend": 220 HP, golden outfit, radiant aura, +50% meter gain, cinematic Megaton Finisher.
   - Cross-platform input (Keyboard/Mouse + Mobile Virtual Analog Stick and action buttons).

3. **`EnemyAI.cs`**
   - State machine: `Patrol`, `Approach`, `Telegraph`, `Attack`, `Retreat`, `HitStun`, `KnockedOut`.
   - Visual telegraph indicator: Comic exclamation mark `!` and body shudder before striking.
   - 3-Phase Rival Boss:
     - Phase 1: Heavy boxer brawl & counter-attacks.
     - Phase 2: Rapid rush punches & aggressive lane charging.
     - Phase 3: Enraged giant slapstick slam (enlarged caricature, massive slam radius).
   - Comedic non-graphic defeat: spinning stars, poof cloud, and high-arc parabolic flight off-screen.

4. **`CombatSystem.cs`**
   - Central combat arbitrator: Calculates damage reductions, applies hit-stop micro-freezes (`Time.timeScale = 0.02f` for 0.05s–0.22s), triggers screen shake and camera impact zoom.
   - Manages combo counter and special meter accumulation.

5. **`SoundManager.cs`**
   - Zero external dependency procedural audio synthesizer.
   - Synthesizes 128 BPM funky slapstick chiptune music loop with syncopated bass, kick, and snare.
   - Synthesizes punch whacks, cartoon bonks, whooshes, coin chimes, and crowd cheers on the fly.
   - Handles mobile haptic vibrations (`Handheld.Vibrate()`).

6. **`LevelManager.cs` & `StageHazard.cs`**
   - Manages 3 stages: Back Alley (waves + mini-boss), Neon Rooftop (speedy ninjas + steam vent hazards), Rival's Fortress (3-phase final duel).
   - Orchestrates wave spawning, announcement banners, and victory sequences.

7. **`UIManager.cs`**
   - Responsive multi-screen UI: Main Menu, HUD, Face Customizer with real-time sliders, Gym Upgrades with stat comparison, Settings (Difficulty selector: Easy/Normal/Hard), Pause Menu, Victory Screen with screenshot sharing.

---

## 4. Free Asset Suggestions & Placeholder Mapping

| Category | Current Procedural Placeholder | Recommended Free Asset Library | Direct Link / Resource |
|:---|:---|:---|:---|
| **Character Models** | Procedural 2.5D boxy puppet with gloves, boots & face quad | Kenney Animated Characters 2 / Fall Guys style | `kenney.nl/assets/animated-characters-2` |
| **Stage 1 (Alley)** | Procedural brick wall, dumpsters, city silhouette | Kenney City Kit / Urban Assets | `kenney.nl/assets/city-kit-commercial` |
| **Stage 2 (Rooftop)**| Neon signs, steam vents, AC units | OpenGameArt Sci-Fi / Cyberpunk Rooftops | `opengameart.org` (Search: Cyberpunk Rooftop) |
| **Stage 3 (Fortress)**| Golden pillars, regal throne wall | Kenney Castle Kit | `kenney.nl/assets/castle-kit` |
| **UI Icons** | Built-in colored frames & outline fonts | Kenney Game Icons (Punches, Shields, Coins) | `kenney.nl/assets/game-icons` |
| **Comic FX Fonts** | System Arial / LegacyRuntime comic bold | Google Fonts "Bangers" or "Komika Axis" | `fonts.google.com/specimen/Bangers` |
| **Sound Effects** | Procedurally synthesized square & noise wavs | Freesound.org Slapstick Cartoon Pack | `freesound.org` (Search: cartoon punch bonk) |

---

## 5. Build and Export Instructions

### Building for PC (Standalone Windows 64-bit)
1. Ensure Unity 6 (6000.x) is installed.
2. From command line:
   ```cmd
   "E:\unity\6000.5.6f1\Editor\Unity.exe" -batchmode -quit -nographics -projectPath app -executeMethod CraftBuild.Build -logFile app/Logs/build.log
   ```
3. Executable will be produced at `app/Build/Game.exe`.

### Running Verification Tests
- **Capture In-Game Screenshot:**
  ```cmd
  app\Build\Game.exe --screenshot app\shots\gameplay.png
  ```
- **Run Automated Core Loop Self-Test:**
  ```cmd
  app\Build\Game.exe --self-test app\test_results.json
  ```

### Exporting for Mobile (Android / iOS)
1. **Android:**
   - In Unity Build Settings, switch platform to **Android**.
   - Set Scripting Backend to **IL2CPP**, Target Architecture to **ARM64**.
   - Enable Native Camera permissions in AndroidManifest (`android.permission.CAMERA` and `READ_EXTERNAL_STORAGE`).
   - Click **Build** to produce `.apk` or `.aab`.
2. **iOS:**
   - Switch platform to **iOS**.
   - In Player Settings, provide `Camera Usage Description` and `Photo Library Usage Description`: *"Mugshot Mayhem uses your camera and photo library strictly on your device to map your face onto your character."*
   - Build Xcode Project and deploy via Xcode.

---

## 6. Roadmap for 5 Future Updates

### Update 1.0: "Tag-Team Brawlers" (Local & Couch Co-op)
- Add 2-player local co-op on PC and shared WiFi on mobile.
- Players can fight side-by-side using two custom player faces against waves of enemies.
- Team-up combo finishers: toss an enemy into your teammate's heavy uppercut!

### Update 2.0: "Carnival of Clowns & Beach Boardwalk" (New Stages & Hazards)
- **Stage 4: "Funhouse Boardwalk"**: Bumper car hazards, bouncy trampolines, and water cannon traps.
- **Stage 5: "Subway Platform"**: Periodic incoming cartoon trains that rumble the screen and knock out lingering thugs.
- New enemy types: Rolling barrel throwers and pogo bouncers.

### Update 3.0: "Wardrobe & Slapstick Costumes" (Skins & Props)
- 15+ unlockable comic outfits: Luchador Mask, Robot Armor, Pajamas, Detective Trenchcoat, Sumo Suit.
- Weapon pick-ups in stages: Giant rubber chicken, foam noodle bat, cream pie launcher.
- Custom hat and glasses accessories that auto-align with the uploaded face.

### Update 4.0: "Mugshot Studio 2.0" (Augmented Reality & Live Face Tracking)
- Real-time mobile AR camera face alignment using ARKit / ARCore.
- Live mouth-sync: when the player yells into the microphone, their character's mouth opens wide on screen.
- Animated GIF / Video replay export: generate a 3-second animated GIF of the final knockout blow to share directly on messaging apps.

### Update 5.0: "Rival Rumble Online" (Asynchronous PvP Arena)
- Asynchronous Ghost Battles: Fight other players' custom caricatures in an online leaderboard arena.
- Face moderation AI guardrails: On-device lightweight ML filter (using TensorFlow Lite / ONNX) ensuring photos remain friendly, safe, and humorous.
- Global Tournament Mode: Weekly community fight ladders with exclusive cosmetic belts and comic trophy popups.
