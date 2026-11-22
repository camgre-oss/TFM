# Art and audio generators

Re-runnable scripts that write the stand-in sprites, textures and sounds straight into `Assets/_Project/`.
Requirements: Python 3.10+ with `numpy` and `Pillow`. Output is deterministic, so re-running only changes files whose generator changed.

Run from anywhere, passing the Unity project root (the folder that contains `Assets/`):

- `python make_sprites.py <project_root> [contact_sheet.png]`: character frames (`2D/Characters/<Folder>/<Name>_<dir>_<anim>_<index>.png`, 32x48, Warden 40x56, pivot bottom centre at 32 px per unit). The optional second argument also writes a 4x contact sheet for review.
- `python make_textures.py <project_root>`: VFX textures (`VFX/`), HUD, map and prompt textures (`UI/`). Prints the alpha range of each one.
- `python make_audio.py <project_root>`: mono 16-bit 22050 Hz WAV effects (`Audio/SFX/`) and two seamless 12 s ambience loops (`Audio/Music/`). Reads every file back and checks peak level and loop seam.

Each script asserts its own output (canvas size, feet on the bottom row, non-empty alpha, peak, seam) and stops on the first failure. None of them touch `.meta` files.
