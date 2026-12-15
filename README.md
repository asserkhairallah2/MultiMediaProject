# Sunny Orchard Catcher (`MultiMediaProject`)

A simple, clean, self-contained **2D Fruit Catcher** arcade game built with **Unity 6.3 LTS (`6000.3.30f1`, Universal Render Pipeline 2D)**.

## Gameplay Overview
- **Goal**: Move your basket across the orchard to catch falling fruits and reach the harvest target (`200` points) — or keep beating your Best Score!
- **Controls**:
  - **Keyboard**: `A` / `D` or `Left Arrow` / `Right Arrow`
  - **Mouse / Touch**: Click and drag horizontally anywhere on the playfield
  - **Pause**: `Esc` or the on-screen **Pause** button

## Items
| Item | Type | Effect |
|---|---|---|
| **Apple** | Fruit (Collect) | `+10` Points |
| **Orange** | Fruit (Collect) | `+15` Points |
| **Banana** | Fruit (Collect) | `+20` Points |
| **Golden Star Fruit** | Bonus Fruit (Collect) | `+35` Points |
| **Bomb** | Hazard (Avoid!) | `-1` Life |
| **Rotten Core** | Hazard (Avoid!) | `-1` Life & `-10` Points |

## Project Structure
- `Assets/Scenes/MainGame.unity` — Main playable game scene.
- `Assets/Scripts/` — Modular, easy-to-read C# gameplay, UI, audio, and visual feedback scripts:
  - `Palette.cs` — Single source of truth for all game & UI colors.
  - `Ease.cs` — Lightweight coroutine tween helpers.
  - `GameManager.cs` — Single state machine (`Title`, `Playing`, `Paused`, `Won`, `GameOver`), score, lives, and events.
  - `BasketController.cs` — Responsive horizontal player controller clamped to camera bounds.
  - `FallingItem.cs` — Fruit & hazard falling motion, gentle spin, and trigger handling.
  - `ItemSpawner.cs` — Timed weighted spawner with gentle speed ramp and active item cleanup.
  - `FeedbackManager.cs` — Pooled particle splashes, catch scale pop, floating score popups, and subtle screen kick.
  - `AudioManager.cs` — Synthesized procedural sound effects & soft ambient loop (zero external audio dependencies).
  - `UIManager.cs` — uGUI + TextMeshPro screens (Title, HUD, Pause/Settings, Victory/Game Over).
- `Assets/Prefabs/` — Basket, Fruit, Hazard, and Popup prefabs.
- `Assets/Sprites/` — Crisp procedurally generated 2D sprites.
- `Assets/Settings/` — URP 2D Renderer and Post-Processing Volume assets.

## Opening in Unity
1. Open **Unity Hub**.
2. Add this folder and open with **Unity `6000.3.30f1`** (or compatible Unity 6.3 LTS).
3. Open `Assets/Scenes/MainGame.unity` and press **Play**!
