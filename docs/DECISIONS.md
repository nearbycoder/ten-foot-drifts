# Decisions
- **One surface for ground and snow.** The floor and the snow are one displaced clipmap; the shader turns from snow to road where the depth runs out. No second mesh, no z-fighting, and the cut edge is as sharp as the shader wants it.
- **Snow is a quarter-metre height field on the CPU**, in chunks that exist only once touched. The rules, the save and the picture all read the same numbers. No compute shaders, so the browser gets the same snow as the desktop.
- **The city is buried by raising the floor.** Nine metres of packed snow are a second height layer with one number for how much is left. The thaw turns that number down and the streets come up into the light.
- **Prestige is the thaw**, one region at a time, for good. It takes money and half of every tune-up, never bolt-ons, and gives people and a stronger lorry (docs/BALANCE.md has why). Cleared roads never fill in again: the brief says the world is the progress bar, so nothing is ever taken off it.
- **Heat is a leash, not a fail state.** Icing over gets you a tow and a line from Pauline.
- **Why it has not stopped snowing:** the weather follows the forecast, the forecast follows a form, and the form could not be cancelled because the road was closed. Because of the snow.
- **Materials travel in the vertices** (colour, occlusion, pattern layer, gloss, metal, glow), so a whole village is a handful of draw calls with one shader.
- **Hired drivers never fail and never block the road.** They are ghosts to your blade.
- **No PhysX.** One truck, a height field and boxes: a small kinematic model is steadier in the browser and the same at any frame rate.
