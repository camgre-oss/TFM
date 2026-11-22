# Our Liberty - TFM vertical slice

2.5D action RPG (pixel-art sprites in lit 3D environments) set in the Latin American wars of independence. This repository holds the playable demo "La fuga": Sombra escapes the Quito panopticon and reaches the colonial city.

Team: Byron Freire, Carlos Llatas, Johnson Olaya.

## Stack
- Unity 6000.3.9f1, URP 17.3 (Forward+), Input System 1.18 (new input only), Cinemachine 3.1.7, AI Navigation 2.0, ProBuilder 6.1, 2D Sprite, 2D Animation 13, uGUI + TextMesh Pro.
- C#, single Assembly-CSharp. Git LFS for heavy binaries (see `.gitattributes`): `.wav` and `.ttf` files go through it.

## Open the project
1. Install Unity **6000.3.9f1** and Git LFS (`git lfs install`, once per machine).
2. Clone, then open the `TFM/` folder in Unity Hub. The first import rebuilds `Library/` (a few minutes).
3. Open `Assets/_Project/Scenes/MainMenu.unity` and press Play, or play any demo scene directly.

`Library/`, `Temp/`, `Logs/`, `UserSettings/`, builds and IDE files are never committed.

## Controls
| Action | Key |
|---|---|
| Move (sideways / depth) | A D / W S |
| Run | Shift |
| Interact | E |
| Observe ("Instinto de Sombra") | Tab |
| Attack / Block | Left / Right mouse |
| Sweep | Q |
| Dodge | Left Alt |
| Bandage | R (or 1) |
| Map | M |
| Dialogue options / continue | W A S D / Space |
| Pause | Esc |

The same list is in the game under Options > View controls. Language (English / Español) is also in Options.

## Regenerating and checking the graybox
- `Our Liberty > Build Demo` rebuilds materials, prefabs, UI and the three scenes, and fails if any reference is left unassigned. It overwrites scenes and prefabs; tuning assets (stats, dialogue, sprite sets) are kept.
- `Our Liberty > Run Smoke Test` plays the whole demo by itself and reports each check in the Console.
