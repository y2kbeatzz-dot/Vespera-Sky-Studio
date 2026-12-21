# Vespera Sky Studio 1.5.0

**Ksyusha (Ксюша)** · Built-in Render Pipeline · Unity 2022.3.

Open **Vespera → Sky Studio** or **Vespera → Avatar Project**. The second mode is an editor-only Scene view backdrop and does **not** get attached to a VRChat avatar or save the scene.

## Themes

32 color/sky presets, custom panoramic backgrounds, animated stars, clouds, layered rain/snow, and eight lunar phases with optional moon texture. Weather is a **sky shader effect**, not geometry in front of the avatar.

## Saved custom themes

Open **My custom themes** in the editor. **Save as new…** writes a `.mat` file to `Assets/Vespera/Custom Themes/Presets`. You can load, save changes, duplicate, rename, delete, and open the folder. The folder is outside the installed `Packages/` directory, so VCC/ALCOM updates don't overwrite it. Other custom files (moon textures, screenshots) can go in the same Assets/Vespera/Custom Themes tree.

**Do not install a `.unitypackage` copy and the VPM package into the same project.** For an existing Unitypackage installation, back up the project. VPM declares the old editor script, assembly definition and shader as legacy files for migration while retaining their GUIDs. Do not delete `Assets/Vespera Outputs` or `Assets/Vespera/Custom Themes`. If duplicates remain, remove only the old three files. Previously saved material assets anywhere in Assets can be loaded using Material tools and saved into the custom themes folder.

## Worlds

Use World mode for scene changes. Bake a static panorama for standalone Quest worlds, then save the scene. HDR effects may clip on export. VRChat rendering and device performance should be tested before upload.

## Limitations

Supports Built-in Render Pipeline only. Quest/avatar shaders differ: editor-only sky never travels with an uploaded avatar. This package has been archive-checked but cannot be Unity-runtime verified from this environment.
