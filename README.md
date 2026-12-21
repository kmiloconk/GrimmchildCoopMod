
# GrimmchildCoopMod

<img width="1672" height="941" alt="Imagen de ChatGPT 21 dic 2026, 03_51_13 p m" src="https://github.com/user-attachments/assets/f3be852b-faa6-477f-8cd5-e03606e368e1" />

**Version 1.5.0**

GrimmchildCoopMod turns the original Grimmchild into a fully playable companion controlled by a second player.

Designed for local cooperative play while preserving Grimmchild's original appearance, animations, sounds, and abilities as much as possible.

**Play with a keyboard and one controller, or with two controllers.** The Knight and Grimmchild can explore, fight, and collect Geo together.

<img width="1919" height="1079" alt="Grimmchild Co-op HUD" src="https://github.com/user-attachments/assets/c430024f-c5d0-4397-b94d-0fb1cff5ad31" />

---

## Features

- **Flexible local co-op controls:**
  - **One controller:** The Knight uses the keyboard and Grimmchild uses the controller automatically.
  - **Two controllers:** Assign either controller to Grimmchild; the other controls the Knight.
  - Connected controller names are displayed in the in-game settings menu.
- Full manual control of Grimmchild's movement and attacks.
- **Directional target selection** with the Right Stick:
  - Automatically targets the nearest available enemy.
  - Switches to an enemy in the direction indicated by the Right Stick.
  - Automatically selects a new target when the current one dies, disappears, or moves too far away.
  - Displays a red target marker using Hollow Knight's original map cursor sprite.
  - Grimmchild's original fireballs are aimed at the selected enemy.
- **Phase Dodge** with RT:
  - Grimmchild disappears and can move while invisible and temporarily invulnerable.
  - Uses the original teleport animations, sounds, and visual effects.
  - Has a short cooldown.
- Automatic teleport when Grimmchild gets too far from the Knight.
- **Shared Geo collection:** Grimmchild can pick up dropped Geo, which is added to the Knight's total, with collection sounds and particle effects.
- Grimmchild sleeps alongside the Knight when resting at a bench.
- Optional vulnerability to enemies, projectiles, and hazards.
- Complete health, death, and revival system for Grimmchild.
- Custom Grimmchild health HUD based on the original Grimm Troupe visuals.
- Grimmchild's maximum health scales with the Knight's maximum health.
- Grimmchild loses one flame from the HUD whenever damage is taken.
- Grimmchild's health and HUD persist between rooms.
- Health is fully restored when resting at a bench.
- If Grimmchild is defeated, they remain dead between rooms until revived.
- Grimmchild revives when the Knight rests at a bench.
- If the Knight dies while Grimmchild is defeated, both respawn together.
- Grimmchild uses the original disappearance animation, effects, and sounds when defeated.
- Configurable damage:
  - Original Level 4 Grimmchild damage.
  - Damage scales with the Knight's current Nail.
- Grimmchild remains permanently at Level 4.
- The Grimmchild charm is always equipped and does not consume any notches.

---

## Requirements

- Hollow Knight **1.5.78.11833**
- Hollow Knight Modding API ([Lumafly](https://themulhima.github.io/Lumafly/) recommended)
- **At least one XInput-compatible controller** for Grimmchild
- A keyboard for the Knight when using only one controller, **or a second XInput-compatible controller**

---

## Manual Installation

1. Install the Hollow Knight Modding API.
2. Create a folder named `GrimmchildCoopMod` inside the game's `Mods` folder.
3. Copy `GrimmchildCoopMod.dll` into that folder.
4. Connect your controller(s) and launch Hollow Knight.
5. If you are using one controller, control the Knight with the keyboard and Grimmchild with the controller. With two controllers, configure the assignment in the mod settings.

---

## Gameplay Mechanics

### Knight

- **One controller connected:** The Knight uses the keyboard.
- **Two controllers connected:** The Knight uses the controller not assigned to Grimmchild.

The Knight retains their normal gameplay mechanics and shares the Geo balance with Grimmchild.

### Grimmchild

The second player takes direct control of Grimmchild using an XInput-compatible controller.

### Movement

Use the **Left Stick** to freely move Grimmchild.

<img width="384" height="288" alt="Movement" src="https://github.com/user-attachments/assets/fdc01ce6-9f93-4e27-9952-b96d1da3cb98" />

### Attack

Press the Xbox **X** button to fire Grimmchild's original projectile attack.

<img width="384" height="288" alt="Attack" src="https://github.com/user-attachments/assets/3a21adbe-aeed-44af-ab1d-24b4c574e18e" />

### Target Selection

Use the **Right Stick** to choose which enemy Grimmchild attacks.

<img width="384" height="288" alt="select" src="https://github.com/user-attachments/assets/4e7c6bff-8493-479a-aae6-54bd8a4cfd2f" />.

<img width="384" height="288" alt="ataqueSelect" src="https://github.com/user-attachments/assets/7ee26385-397b-4b09-bf8d-98bb41aa19db" />

### Phase Dodge

Press **RT (Right Trigger)** to perform a short teleport-style dodge.

<img width="384" height="288" alt="dogetp" src="https://github.com/user-attachments/assets/a3b9c5cd-5aac-4c1a-be76-0a58aa932651" />

### Automatic Teleport

If Grimmchild gets too far away from the Knight, the original Grimmchild teleport sequence is triggered automatically to bring them back.

<img width="384" height="288" alt="Automatic teleport" src="https://github.com/user-attachments/assets/0a9e9c2f-ac4d-4298-ac27-9918a34b727e" />

### Shared Geo Collection

Grimmchild can collect dropped Geo by moving close to it. The collected amount is added directly to the **Knight's Geo total**, so both characters share the same balance.

<img width="384" height="288" alt="coin" src="https://github.com/user-attachments/assets/7ebd7436-36f4-4370-a884-235da04d440e" />

### Resting

When the Knight rests at a bench, Grimmchild lands and sleeps beside them.

Grimmchild's health is fully restored while resting.

<img width="306" height="116" alt="Grimmchild resting animation" src="https://github.com/user-attachments/assets/9fd33d52-03f4-427f-adfd-3a4e04eeb30e" />.

<img width="384" height="288" alt="Grimmchild sleeping" src="https://github.com/user-attachments/assets/f2e71050-54a7-47db-bc38-72407ab6803b" />

### Health

When **Grimmchild Vulnerability** is enabled, Grimmchild has their own health system.

Grimmchild's maximum health is based on the Knight's current maximum health. Taking damage removes one health point and one flame from the Grimmchild HUD.

Lost flames are restored when Grimmchild recovers health at a bench. Grimmchild's remaining health persists when moving between rooms.

<img width="384" height="288" alt="Grimmchild taking damage" src="https://github.com/user-attachments/assets/d064a7a3-31f2-4c16-8f1d-2f2e581bc38e" />

### Death

When Grimmchild reaches zero health, they are defeated and disappear using their original despawn animation, sound, and visual effect.

Grimmchild remains defeated when moving between rooms and cannot be controlled until revived.

Resting at a bench revives Grimmchild with full health.

If the Knight dies while Grimmchild is already defeated, Grimmchild will respawn alongside the Knight. Grimmchild initially appears sleeping beside the Knight and wakes up when the Knight leaves the bench.

<img width="384" height="288" alt="Grimmchild defeated" src="https://github.com/user-attachments/assets/ce50436f-b02b-4c15-922e-54db52f3a781" />

---

## Controller Layout

| Input | Grimmchild action |
| --- | --- |
| **Left Stick** | Move |
| **X** (Xbox controller) | Fireball attack |
| **Right Stick** | Select target in the indicated direction |
| **RT** | Phase Dodge |

The Knight uses the normal Hollow Knight keyboard controls in single-controller mode, or their assigned controller in two-controller mode.

---

## Grimmchild HUD

Grimmchild has a dedicated health display inspired by the original Grimm Troupe interface.

The flames represent Grimmchild's remaining health:

- Each flame represents one HP.
- Taking damage removes one flame.
- Lost flames return when health is restored.
- The HUD updates automatically if the Knight gains additional permanent health.
- Grimmchild's current health and flames persist between rooms.
- When Grimmchild is defeated, the HUD reflects their defeated state.

<img width="1916" height="256" alt="Grimmchild health HUD" src="https://github.com/user-attachments/assets/513fdec0-60e0-4859-acf7-ee62ec786ec2" />.
<img width="1919" height="254" alt="Grimmchild full health HUD" src="https://github.com/user-attachments/assets/f310123c-0602-46ce-aff4-5fc9def9df6a" />

---

## In-Game Options

The mod includes an in-game settings menu where you can customize controller assignment, damage, and vulnerability.

<!-- TODO: Replace with an updated v1.5.0 settings screenshot. -->

### Grimmchild Controller

- **One controller connected:** Assignment is automatic. The Knight uses the keyboard and Grimmchild uses the connected controller. The selection is locked to **Automatic**.
- **Two controllers connected:** Choose which controller Grimmchild uses. The other controller is assigned to the Knight.

### Grimmchild Damage

Choose how much damage Grimmchild deals.

- **Original** — Uses the original Level 4 Grimmchild damage.
- **Scale with Nail** — Grimmchild deals the same damage as the Knight's current Nail.

### Grimmchild Vulnerability

Choose whether Grimmchild can take damage.

- **Off** — Grimmchild cannot be damaged.
- **On** — Grimmchild can take damage from enemies, projectiles, and hazards and uses the health, death, and revival systems.

<!-- TODO: Add an updated screenshot showing the v1.5.0 options menu. -->

---

## Controller Detection

With **one connected controller**, GrimmchildCoopMod automatically assigns that controller to Grimmchild and leaves the Knight on keyboard controls. With **two connected controllers**, both characters use separate controllers according to the setting selected in the mod menu.

Hollow Knight may occasionally behave inconsistently when handling controllers, particularly in menus. This behavior can also occur without GrimmchildCoopMod installed.

If a controller is not detected or assigned correctly, try reconnecting it or restarting the game with the controller(s) already connected. If using Steam Input, check whether the game is detecting an unexpected virtual controller.

### Known Issue: Controller Vibration

Hollow Knight may send controller vibration to the wrong player, especially when using keyboard + controller or two controllers. This does **not** affect movement, attacks, or controller assignments.

**Optional workaround:** If unwanted vibration occurs, you can disable controller rumble for Hollow Knight:

1. Close the game.
2. Open `hollow_knight_Data/Config.ini` in the game installation directory.
3. Under `[Accessibility]`, set `ControllerRumbleMultiplier=0`.
4. Save the file and restart Hollow Knight.

This disables controller vibration globally for the game. You do not need to change this setting if vibration works correctly for you.

---

## Known Limitations

- At least one XInput-compatible controller is required to control Grimmchild. A single controller must be paired with a keyboard for the Knight; two-controller play is also supported.
- Controller vibration may be assigned to the wrong player (see the optional workaround above).
- **Grimm Troupe quest progression can be skipped or broken.** Because the mod forces the Grimmchild charm to Level 4, Grimm may treat the questline as already completed: he can give the charm again and disappear without the usual quests or boss fights.
- Grimmchild currently uses the original Level 4 sprites.
- Hollow Knight can occasionally behave inconsistently when handling controllers, especially in menus.
- On a brand-new save file, you may need to save, quit, and reload once for Grimmchild to appear correctly.

---

## Planned Features

- General improvements and polish.

---

## License

This project is licensed under the MIT License.

---

## Credits

- Team Cherry for Hollow Knight.
- The Hollow Knight Modding community.
- Lumafly.
