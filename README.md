# Silversol - RJW Animations 2.0 & ElToro Bridge (v2)

Allows all 6 Silversol mechanoid mods (`maidnoid`, `Azurtrail`, `Magna Fortress`, `SortieLion`, `Stormmarina`, `Steelvivian`) to use **Rimworld Animations 2.0**, **all ElToro mods**, and animation add-on packs without changing their race from Mechanoid.

## What's New in v2
- Added explicit `loadAfter` entries for ElToro mods (`ElToro.Anims`, `ElToro.BAddon`, `ElToro.Bestiality`, `ElToro.MAddon`).
- Added dynamic Harmony scanning for any loaded `ElToro*` assembly so human/partner validation checks allow Silversol mechanoids automatically.

## How to Build the DLL on GitHub (No PC Needed)
1. Create a new repository on GitHub (e.g. `Silversol_RJWAnim_Bridge`).
2. Extract this ZIP and upload all contents (including the `.github` folder) to the repository.
3. Put `Assembly-CSharp.dll`, `0Harmony.dll`, and `UnityEngine.CoreModule.dll` inside `Source/lib/`.
4. Go to the **Actions** tab on GitHub and wait for the green checkmark (~30 seconds).
5. Download the `SilversolRJWAnimBridge` artifact and place `SilversolRJWAnimBridge.dll` inside `Assemblies/`.
6. Copy `Silversol_RJWAnim_Bridge/` to your RimWorld `Mods/` folder and load it **below** Harmony, RJW, Rimworld Animations 2.0, ElToro mods, and your 6 Silversol mods.
