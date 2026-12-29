# Graphics

Twelve techniques, each with a switch in the game (Menu, Graphics lab) and a pair of pictures from the shipped scenes: same frozen moment, same camera, one switch. Take them again with `tools/stills.sh lab`; the cameras are in `tools/stills/lab.txt`.

| | On | Off | What it does here |
| --- | --- | --- | --- |
| 1 Noise | ![on](graphics/01-noise-on.jpg) | ![off](graphics/01-noise-off.jpg) | Every surface is built from layered noise: gravel, grass, snow, stone, rust, wood grain. No photograph is used anywhere. |
| 2 Normal maps | ![on](graphics/02-normals-on.jpg) | ![off](graphics/02-normals-off.jpg) | Stone joints, wind ridges and weld seams catch the light. Two scales are mixed so nothing repeats. |
| 3 Roughness | ![on](graphics/03-roughness-on.jpg) | ![off](graphics/03-roughness-off.jpg) | Wet tarmac, dry gravel, ice and paint shine differently, and scratches change the shine. |
| 4 Occlusion | ![on](graphics/04-occlusion-on.jpg) | ![off](graphics/04-occlusion-off.jpg) | Baked into every model by ray casting, plus screen-space contact shade: corners, eaves and wheel arches go dark. |
| 5 Soft shadows | ![on](graphics/05-shadows-on.jpg) | ![off](graphics/05-shadows-off.jpg) | A low winter sun, shadows that soften with distance, and cloud shadows that cross the hills. |
| 6 Light inside the snow | ![on](graphics/06-subsurface-on.jpg) | ![off](graphics/06-subsurface-off.jpg) | Subsurface scattering: thin edges glow blue-green, thick drifts stay white. |
| 7 Planar reflection | ![on](graphics/07-reflection-on.jpg) | ![off](graphics/07-reflection-off.jpg) | Lake, polished ice, hot spring and wet streets show the real county upside down, not a stock sky. |
| 8 Caustics | ![on](graphics/08-caustics-on.jpg) | ![off](graphics/08-caustics-off.jpg) | The net of light on the floor of the hot spring and on the walls beside water. |
| 9 Rim light | ![on](graphics/09-rim-on.jpg) | ![off](graphics/09-rim-off.jpg) | Sky and sun creep round the edges of things, strongest against the light. |
| 10 Volumetric fog | ![on](graphics/10-fog-on.jpg) | ![off](graphics/10-fog-off.jpg) | Haze that thickens in the valleys, with sun shafts and headlight cones that shadows cut into. |
| 11 HDR bloom | ![on](graphics/11-bloom-on.jpg) | ![off](graphics/11-bloom-off.jpg) | Neon, headlights and furnace light are brighter than white and spill over. |
| 12 Filmic tone mapping | ![on](graphics/12-filmic-on.jpg) | ![off](graphics/12-filmic-off.jpg) | ACES curve with a channel mix that keeps snow white and shadows blue instead of violet. |

There are four quality levels; the game picks one and steps down by itself if frames are slow. On the lowest, screen-space shade, most reflections and the longest shafts are off.
