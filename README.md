# 🌙 Vespera Sky Studio

**Celestial skyboxes for VRChat worlds and Unity avatar editing.** Built by **Ksyusha (Ксюша)**.

**Website:** https://y2kbeatzz-dot.github.io/Vespera-Sky-Studio/

**VPM repository feed (VCC / ALCOM):**
`https://raw.githubusercontent.com/y2kbeatzz-dot/Vespera-Sky-Studio/main/index.json`

Open ALCOM → Packages/Repositories → Add repository, paste the URL, then add **Vespera Sky Studio** to your project. In VCC, use Settings → Packages → Add Repository. VPM format based on [VRChat's repository specification](https://vcc.docs.vrchat.com/vpm/repos/).

**Manual installation:** [Vespera-Sky-Studio-1.5.0.unitypackage](https://raw.githubusercontent.com/y2kbeatzz-dot/Vespera-Sky-Studio/main/dist/Vespera-Sky-Studio-1.5.0.unitypackage). Use this or VPM, never both in the same project.

## Features

- 32 built-in sky presets, stars, moons, rain and snow, moving clouds and panoramic images.
- Editor-only sky for avatar projects: does not modify or need saving your Unity scene.
- World mode: bake static sky material for Quest or save an animated PC sky.
- My Custom Themes: create, load, overwrite, duplicate, rename, delete. Stored at `Assets/Vespera/Custom Themes/Presets` outside the VPM package.
- Built-in Render Pipeline, Unity 2022.3. No VRChat SDK hard dependency.

## Important for upgrades from old `.unitypackage` installations

Back up your project. VPM migration declares only the three old Vespera code, assembly definition and shader files. Keep `Assets/Vespera Outputs` and `Assets/Vespera/Custom Themes`. If the manager leaves duplicate files, remove only those exact old files under Assets/Vespera. The package retains the original shader GUID.

## Status

GitHub package structure and ZIP integrity are verified. Unity and Quest runtime tests still needed. If the sky turns pink or Unity crashes, send the Unity Console error or Editor.log in a GitHub Issue.

## License

MIT. © 2026 Ksyusha (Ксюша).
