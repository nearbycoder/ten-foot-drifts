# Code contract
Plain, compact C#. Core (`unity/Assets/Core`, no UnityEngine) holds every rule. Game (`unity/Assets/Game`) shows it. Read first: `Core/Basics.cs`, `Core/CountyTypes.cs`, `Core/SnowTypes.cs`, `Core/RulesTypes.cs`, `Core/Upgrades.cs`, `Game/G.cs`, `Game/Boot.cs`, `Resources/Shaders/Tenfoot.hlsl`, `docs/DESIGN.md`, `models/MATERIALS.md`. Signatures written there in comments are binding.

## Rules for everybody
- You own only the files listed for you. Stubs exist for every class: replace the body of yours, keep the public members (you may add more). Need something from another class: use the contract; if it is missing, null-check and carry on.
- One scene, `Scenes/County.unity`, with one object (`Boot`). Everything is built from code. Nothing is assigned in the inspector. Load with `Resources.Load`: `Resources/Shaders/*.shader` (name them "TenFoot/<File>"), `Resources/Models/<name>.bytes` (through `Models`), `Resources/Textures`, `Resources/Audio/{Sfx,Music}/<name>`, `Resources/Fonts`.
- Frame order (Boot.Update): Inp.Step, Truck.Step (calls R.Plough), R.Tick, events raised through `G.On`, Acts, World, Life, Land, Look, Eye, Fx, Snd, UI, Depot.
- Web (WebGL 2, single thread, IL2CPP) and Android are first-class. No compute shaders, no geometry shaders, no structured buffers, no async readback dependence, `#pragma target 3.5`, at most 16 samplers per pass (share samplers), no Texture2D.Load on filtered half-float surprises: test fallbacks. No per-frame garbage. No LINQ in frames. No reflection. No threads.
- Instance what repeats: `Graphics.RenderMeshInstanced` or merged static meshes per 64 m cell. Budgets for a frame on desktop: 1.5 M triangles, 400 draws. Web/phone: a third of that.
- Vertex format of all models: position float3; normal snorm8 x4 (w = occlusion 0 open..1 dark); color unorm8 x4 (sRGB base colour, a glow); texcoord0 unorm8 x4 (x = layer number/255, y pattern strength, z smoothness, w metal).
- Units metres. Unity yaw in degrees = V2.Yaw * Rad2Deg.
- Vehicle: truck model origin on the ground at its middle, blade edge 4.1 m ahead, axles z = +2.15 and -1.75, wheel radius .55.
- All text on screen is short, dry and warm (see DESIGN.md). No emojis, no exclamation marks except on road signs.
- Write robust code: nothing may throw in a frame. Handle resize, zero dt, dt spikes (clamp to .05), missing assets (log once, skip).

## Fast compile check (no editor)
`tools/check.sh` compiles Core, Game and Editor with Unity's own Roslyn against the engine assemblies in about 5 s and prints only errors. Errors in files you do not own: ignore them (others are mid-edit) unless they persist and block you.

## Seeing it
`tools/shot.sh out.png [scene arguments]` (from about 10:35) runs the real game in the editor in play mode and saves a picture. Two editor copies are shared by all agents through a queue, so be frugal: check your maths first, take several pictures per run (`-poses`), never leave an editor running. Shader-only agents may also use it with `-lab`.

## Late news from the lead
- 10:20: the kit's Setup (unity/Assets/Kit/Editor/Setup.cs) makes the four URP tiers in Assets/Settings/Kit (quality levels 0..3) and adds every ScriptableRendererFeature in namespace TenFoot to them (optional `public void OnKitSetup(string tier)`). `LookSetup.Run()` is called after it for texture arrays and tuning. Renderer index 1 is a plain mirror renderer.
- `Rules.Refit()` works T out again after levels change. `Shots.cs` is the scripted camera (`tools/shot.sh`). `Boot.Arg("name")` reads the command line and the page address. `Shots.Steering/Stick/Boost/Flame` override Inp (world-space direction), `Shots.Posed` overrides the camera.
- 10:48: the shared disk was choking on copies. `unity/Library` is now its own btrfs subvolume and `tools/build.sh` snapshots it, so a dev build no longer copies files. If your `tools/shot.sh` run was cut off at 10:46, that was the lead: run it again after 10:55. Private bloodshot checkouts: do not make second copies.
- 10:48: `Ev.Towed` moves the truck in `Acts.Tow` (lead). Nobody else needs to.
- 11:25: first full autopilot run: opens the village, then sits for ever at (394.6, 212.1) at Church Street / the bus shelter #19 (last piece not reachable, or the truck is wedged against a solid). acts: fix in Auto; drive: the same place is a good stuck test; world: check that solid and that every site can be finished.
- 11:38 ui: the radio card now sits at the top left ON TOP of the money sign (build/tour/t1.png, lane.png): nothing may ever cover the money. Give the radio its own free place in every layout.
- 11:38: models are packed for release with tools/packmodels.py (TFM2, half the download); Models reads both forms. The fast autopilot reaches the credits with errors=0.
- 11:41 depot: the depot is now moody but TOO DARK (build/depot/a1..a6.png): the pegboard and its parts, the gable and the cards must read at a glance on a phone in daylight. Roughly double the light on the board and the truck, keep the warm/cold contrast, keep the view of the town through the door. Cards ("Bunting") fade in very faint: check they reach full opacity.
- 11:41 ui: in the depot the radio card covers the station buttons Front/Back/Engine (a4.png). In the depot put the radio at the bottom left (or hide it to a small lamp) so that it never covers a button or a card.
- 11:43 EVERYBODY: new hard stop. All agents must be FINISHED BY 11:53 with files saved and `tools/check.sh` green (the session restarts at about 12:00 and unfinished work is lost). Start nothing new after 11:48: finish what is open, leave the game in a state that compiles, write what is left over into docs/LEFTOVERS.md (one line each, append, do not rewrite others' lines), then report. film and stills: make sure `tools/films.sh` and `tools/stills.sh` run by themselves with one command by 11:53; the lead runs them at the end.
