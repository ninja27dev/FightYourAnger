# Mugshot Mayhem - Gameplay Mechanics Specification

This document defines all numeric constants, control schemes, combat physics, enemy behavior thresholds, and progression formulas shaping "Mugshot Mayhem".

---

## 1. Movement & Lane Traversal (2.5D)

| Parameter | Value | Unit | Source / Note |
|:---|:---:|:---:|:---|
| Walk Speed (X-axis) | 6.0 | m/s | estimated (brawler standard responsive walk) |
| Depth Traversal Speed (Z-axis) | 4.0 | m/s | estimated (tactical lane switching speed) |
| Dash Speed | 14.0 | m/s | estimated (invulnerable burst movement) |
| Dash Duration | 0.25 | s | estimated |
| Dash Cooldown | 0.8 | s | estimated (prevents spamming) |
| Jump Initial Velocity | 11.0 | m/s | estimated (snappy arcade jump) |
| Gravity Acceleration | -28.0 | m/s² | estimated (punchy, non-floaty fall) |
| Lane Z-Bound Min | -2.0 | m | estimated (front lane depth) |
| Lane Z-Bound Max | 2.0 | m | estimated (back lane depth) |
| Arena X-Bound Left | -18.0 | m | estimated |
| Arena X-Bound Right | 18.0 | m | estimated |

---

## 2. Player Stats & Progression

| Level / Stat | Value | Unit | Source / Note |
|:---|:---:|:---:|:---|
| Level 1 "Rookie" Max HP | 100.0 | HP | User Request specification |
| Level 1 Abilities | Basic Punch / Kick | - | User Request specification |
| Level 2 "Fighter" Max HP | 150.0 | HP | estimated (progression curve) |
| Level 2 Upgrade Cost | 100 | coins | estimated |
| Level 2 Abilities | Combos, Dash, Block, Special Move | - | User Request specification |
| Level 3 "Legend" Max HP | 220.0 | HP | estimated (cinematic endgame build) |
| Level 3 Upgrade Cost | 300 | coins | estimated |
| Level 3 Abilities | Golden Aura, Slapstick Finisher, +50% Special Gain | - | User Request specification |

---

## 3. Combat System & Combos

| Action | Damage | Hitstun (s) | Hit-Stop (s) | Meter Gain |
|:---|:---:|:---:|:---:|:---:|
| Light Attack 1 (Jab) | 12.0 | 0.25 | 0.05 | 10.0 |
| Light Attack 2 (Cross) | 14.0 | 0.28 | 0.06 | 12.0 |
| Light Attack 3 (Uppercut) | 20.0 | 0.45 | 0.10 | 18.0 |
| Heavy Attack (Wind-up Hook) | 28.0 | 0.50 | 0.12 | 22.0 |
| Special Move (Haymaker Frenzy) | 75.0 | 0.80 | 0.25 | 0.0 (consumes 100) |
| Level 3 Ultimate Finisher | 120.0 | 1.20 | 0.35 | 0.0 (consumes 100) |
| Block Damage Reduction | 75.0 | % | - | estimated (defensive guard) |
| Special Meter Maximum | 100.0 | pts | - | estimated |
| Combo Reset Timeout | 2.2 | s | - | estimated |

---

## 4. Camera & Juice FX

| Parameter | Value | Unit | Source / Note |
|:---|:---:|:---:|:---|
| Default Camera FOV | 50.0 | deg | estimated (cinematic 2.5D perspective) |
| Heavy Hit Impact Zoom FOV | 42.0 | deg | estimated (punch punch-in) |
| Screen Shake Base Duration | 0.2 | s | estimated |
| Screen Shake Base Magnitude | 0.35 | m | estimated |
| Final Blow Slow-Mo Scale | 0.15 | factor | estimated (dramatic slapstick KO) |
| Slow-Mo Duration | 1.8 | s | estimated |

---

## 5. Enemy AI & Stages

| Enemy / Boss Type | Health (HP) | Move Speed (m/s) | Attack Dmg (HP) | Telegraph Window (s) |
|:---|:---:|:---:|:---:|:---:|
| Alley Thug (Stage 1) | 45.0 | 3.5 | 8.0 | 0.65 |
| Mini-Boss (Stage 1 Boss) | 110.0 | 3.8 | 18.0 | 0.55 |
| Rooftop Brawler (Stage 2) | 60.0 | 4.8 | 12.0 | 0.50 |
| Rooftop Ranged Spitter (Stage 2) | 35.0 | 5.2 | 10.0 | 0.70 |
| Final Boss "Rival" Phase 1 | 90.0 | 4.2 | 22.0 | 0.50 |
| Final Boss "Rival" Phase 2 (Speed Rush) | 110.0 | 5.0 | 16.0 | 0.40 |
| Final Boss "Rival" Phase 3 (Enraged Final Stand) | 130.0 | 4.6 | 26.0 | 0.50 |

---

## 6. Economy & Rewards

| Event | Coins Reward | XP Reward |
|:---|:---:|:---:|
| Basic Thug Defeat | 15 | 25 |
| Ninja / Ranged Defeat | 25 | 40 |
| Mini-Boss Defeat | 80 | 150 |
| Stage Clear Bonus | 100 | 200 |
| Rival Final Boss Defeat | 250 | 500 |

---

## 7. Face System & Photo Pipeline

| Parameter | Value | Unit | Source / Note |
|:---|:---:|:---:|:---|
| Face Circular Crop Resolution | 256 | px | source: FaceSystem.ApplyCircularCrop |
| Max Crop Radius Ratio | 0.47 | ratio | anti-aliased edge masking |
| Min Face Scale | 0.4 | factor | customizer zoom out |
| Max Face Scale | 2.5 | factor | customizer zoom in |
| Rotation Range | ±60.0 | deg | angle alignment |
| Offset Range (X/Y) | ±0.45 | normalized | placement centering |
| Brightness Range | 0.4 - 1.8 | factor | illumination correction |
| Photo Upload Formats | PNG, JPG, JPEG, BMP | types | native file picker + file path load |
| Photo Slots | Player (Hero) & Rival (Boss) | slots | saved locally on device |
| Cartoon Expression Overlays | Angry, Hurt, Dizzy, Victory | states | procedural expression warp pipeline |
