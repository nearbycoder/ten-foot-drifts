# Ten Foot Drifts: the design everybody works from

It snowed for ninety days over the County of Mithering, and you have the only working snowplough. 3D, one continuous 1024 x 1024 m map, Unity 7 URP, everything modelled in bloodshot.
Voice: short, dry, warm, specific, British. Nobody dies, nothing is taken away, no timers.

## Verb
Drive and plough. Hold a direction (or drag anywhere): the truck drives and ploughs by itself, blade always down. The blade peels a clean strip off a real height field, a curling bow wave rides on it, snow is thrown to the side as a bank, and what was buried is there. First push happens within 3 seconds of loading: the title hangs over the live scene and the truck is already pointing at a fresh lane.

## World (metres; +X east, +Z north; origin south-west)
| Region | About | Snow | Ends with |
| --- | --- | --- | --- |
| 0 Little Mither (village) | centre (330, 170), ~260 m across, ground y ~20 | 0.5 to 1.4 m loose | bandstand, church, depot |
| 1 Spoon Mere (valley road and frozen lake) | centre (600, 380), lake ellipse 150 x 95 m | 1 to 2 m | ice ploughed to a mirror, skaters |
| 2 The Elbow (mountain pass, hairpins) | centre (300, 600), climbs y 30 to 120 | 1.5 to 3 m, crusts, avalanche slopes | the train that never arrived |
| 3 Great Mither (buried city) | centre (700, 720), streets at y 60 under 9 m of packed snow, so you drive at third-floor height until it is thawed | 1.5 to 3 m on top of the pack | the pack sinks and the streets come back |
| 4 Mount Dither (weather station) | centre (470, 920), climbs to y 190 | 2 to 4 m, blizzard | the Notice is delivered |
One main road joins all five in that order, with side lanes, yards, squares and dead ends worth visiting.

## Loop
1. Plough: paid per square metre uncovered (£), more for depth. Roads are cut into segments of 40 to 60 m. At 90 % the rest puffs away by itself, a chime rings, lamps come on along it, and **traffic starts and pays you every second for ever**.
2. Dig things out: sites (houses, cars, a phone box, a bandstand...) have a footprint. Cleared: lights on, people come out, they pay in **biscuits**.
3. Heat is the leash. It drains outside, faster in blizzard and height, and fills near warm places (depot, every lit house, braziers, the hot spring). At zero the cab ices over: you slow down, the windscreen frosts, and somebody tows you to the nearest warm place with a flask. Nothing is lost.
4. The depot is the shop: a real place. The camera goes inside, the parts hang on the wall and lie on benches, bought parts are bolted to the truck in front of you.
5. Hired drivers repeat routes you drove, exactly as you drove them, and keep roads clear.
6. **Thaw** (prestige, once per region when its main road is open and enough is dug out): spring rolls across that region from the bandstand outwards, for good. Snow melts, water runs, trees green. It costs all your money and half of every tune-up, never your bolt-on parts, and Maureen pushes nearly four times as hard from then on. Its people join you (choose one of two), its roads pay five times as much and run themselves, and everything you uncover is worth more.

## Story, told on the radio (written, not voiced): Radio Mither, 97.3, with Pauline
Why has it not stopped? The county's weather follows the county's forecast. Ninety days ago a child asked the weather station for a snow day. The form (Form 9: "Snow, until further notice") was granted. The further notice could not be delivered because the road was closed. Because of the snow. You carry the Notice up Mount Dither.
**Ending:** at the station you put the Notice in the forecasting machine. It stops snowing. Stars, aurora. Then the long drive home down every road you opened, everyone's lights on, everyone out on the verge. Credits over the drive. Then endless mode ("One more day": it snows at night, for fun).

## The truck: Maureen
A rounded 1960s county council lorry, amber-orange with a cream roof and a round friendly face. 7.0 m long, 2.5 m wide, 3.0 m tall. Everything bought is seen on it.

## Look
Blue snow shadows against warm windows. Colour script: village = rose dawn; lake = pale gold noon with mist; pass = low hard afternoon light, long blue shadows; city = violet dusk and sodium lamps; mountain = night blizzard, then green aurora. Thawed regions turn to fresh green, blossom and wet stone.

# Model conventions (bloodshot)
- Sources in `models/<group>.blood`, namespace `bloodshot.tfd`, built on `models/kit.blood` (`Model`, `Part{node, mat, mesh, dye}`, helpers). Each group file exposes `pub fn make_<group>(name: str) -> Option<Model>` and `pub const <GROUP>: [str; N]` (names).
- **1 unit = 1 metre, +Y up, +Z is the front, origin on the ground in the middle** (houses: door faces +Z). Wheels and other spinning parts are their own model with the origin on the axle (axle along X).
- `node` splits a model into things that move or switch separately. `mat` is a name from the table in `models/MATERIALS.md`. `dye` paints per vertex on top.
- Special nodes everywhere: `snow` = a cap of snow lying on top (roofs, branches, car roofs), shown while the region is frozen, gone after the thaw. `leaf` = greenery shown only after the thaw. `lamp` = things that glow when lit.
- Triangles: hero truck up to 60k, buildings 4k to 15k, props 0.3k to 4k, people 2k to 4k, trees 1k to 3k. Each building/tree/large prop also gets `<name>_far` at under 10 % of that if it appears more than five times.
- Real thickness, bevels that catch light, wear painted with `dye`. No bare boxes. Silhouette first.
