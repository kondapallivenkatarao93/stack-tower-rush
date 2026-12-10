# STACK TOWER RUSH

A vibrant, hyper-casual 3D neon arcade stacking game built for **Unity 6 LTS (`6000.4.8f1`)** with **URP**, targeting **60 FPS portrait mobile (Android first, iOS compatible)**.

## Project Architecture

### Folder Structure
- `Assets/Art/Materials/` — Custom URP `SkyGradient.shader`, 8 PBR beveled neon block materials, circular platform & neon ring materials, Sky City environment & collectible materials, transparent additive VFX materials.
- `Assets/Art/Models/` — Procedural beveled 3D `.obj` models (`Block_Beveled.obj`, `TowerBase.obj`, `TowerBase_NeonRing.obj`, `Collectible_Gem.obj`, `Collectible_Crown.obj`, `Collectible_Coin.obj`, `Collectible_Star.obj`, `SkyBuilding_Spire.obj`, `SkyBuilding_Twin.obj`, `SkyBuilding_Tech.obj`, `Cloud_Fluffy.obj`, `Cloud_Wide.obj`, `FloatingPlatform.obj`).
- `Assets/Art/Textures/` — Block edge-glow emission mask (`T_Block_EdgeGlow.png`), glossy detail map (`T_Block_Detail.png`), circular platform tech plate (`T_Platform_Tech.png`).
- `Assets/Art/Icons/` — 9-slice rounded neon button & panel sprites, vector-rendered UI icons, and transparent `Logo_Crown.png`.
- `Assets/Art/VFX/` — Soft glow circle, shockwave ring, and sparkle textures.
- `Assets/Audio/SFX/` & `Assets/Audio/Music/` — 10 synthesized PCM WAV sound effects (`tap`, `block_move`, `block_drop`, `block_land`, `perfect_hit`, `block_slice`, `combo`, `game_over`, `button_click`, `gem_collect`) and 2 seamless music loops (`menu_music`, `gameplay_music`).
- `Assets/Scripts/` (`StackTowerRush.Runtime` assembly):
  - `Core/` — `GameManager`, `GameStateController`, `InputController`, `IGameStateListener`, `Ease`
  - `Gameplay/` — `TowerManager`, `BlockSpawner`, `MovingBlock`, `TowerBlock`, `BlockDropController`, `BlockSlicingSystem`, `FragmentController`, `BeveledBlockMeshBuilder`, `ScoreManager`, `ComboManager`, `DifficultyManager`, `CollectibleController`
  - `Camera/` — `CameraFollow`
  - `UI/` — `UIManager`, `MainMenuController`, `SkinItemView`, `SafeAreaFitter`
  - `Audio/` — `AudioManager`
  - `Effects/` — `VFXManager`, `FloatingEnvironmentAnimator`, `PopupTextAnimator`
  - `Data/` — `GameSettings`, `GamePalette`, `GameState`, `SkinDefinition`, `SaveData`, `SaveManager`
- `Assets/Editor/StackTowerRushBuilder.cs` — Deterministic Unity Editor builder for settings, asset importers, materials, prefabs, scenes (`MainMenu.unity`, `Gameplay.unity`), screenshot previews, QA test execution, and Android APK build.
- `Assets/Tests/EditMode/` & `Assets/Tests/PlayMode/` — Automated NUnit QA test suites covering slicing math, alternating X/Z axes, perfect snapping, combo & difficulty progression, save persistence, pause/resume, restart cleanup, and extended 32-layer gameplay.

## Gameplay & Controls
- **Touch / Mouse Left-Click / Space / Enter**: Drop the active moving block onto the tower.
- **Alternating Axes**: Odd layers move along **X**; even layers move along **Z**.
- **Scoring**:
  - Normal placement: **+1**
  - Good placement (high overlap): **+2**
  - Perfect placement (within `perfectThreshold`): **+5**, snaps to previous center, preserves full size, increments combo
  - Combo bonuses: **x2 (+10), x3 (+15), x4 (+20), x5 (+25)**
- **Difficulty Tiers**: Easy (1–5) → Normal (6–10) → Fast (11–20) → Very Fast (21–30) → Extreme (31+), driven by an Inspector-configurable `AnimationCurve` on `GameSettings`.
- **Cosmetic Skins**: `Neon`, `Candy`, `Ocean`, `Sunset`, and `Emerald`, unlockable using locally saved Gems.

## Setup & Scene Generation
1. Open the project in **Unity 6000.4.8f1**.
2. In the Unity Editor top menu, run:
   - **`Stack Tower Rush > 1. Build Complete Project`** (imports TMP Essentials, configures Portrait & Android IL2CPP ARM64 settings, creates materials, prefabs, `MainMenu.unity` & `Gameplay.unity`, and registers both scenes in Build Settings).
   - **`Stack Tower Rush > 2. Run EditMode & PlayMode QA Tests`** (runs the automated test suite via Unity Test Runner).
   - **`Stack Tower Rush > 3. Capture Verification Screenshots`** (renders `MainMenu` and `Gameplay` previews to `Screenshots/`).
   - **`Stack Tower Rush > 4. Build Android Development APK`** (builds `Builds/Android/StackTowerRush-dev.apk`).
3. Or run headlessly via CLI (when no GUI Editor holds the project lock):
   ```powershell
   "C:\Program Files\Unity\Hub\Editor\6000.4.8f1\Editor\Unity.exe" -batchmode -quit -projectPath "E:\STACK TOWER RUSH\StackTowerRush" -executeMethod StackTowerRush.Editor.StackTowerRushBuilder.BuildAndroidFromBatchMode -logFile Logs/BatchBuild.log
   ```

## Asset Attribution & Licensing
- All 3D `.obj` models, PBR textures, UI 9-slice buttons/icons, VFX textures, shaders, and synthesized WAV sound effects/music loops were procedurally authored inside this repository for **Stack Tower Rush** (royalty-free, zero third-party licensing restrictions).
- `Assets/Art/Icons/Logo_Crown.png` was alpha-extracted from the project's supplied `Assets/Reference/Stack Tower Rush Crown Logo.png`.
