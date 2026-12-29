# Materials: what the names mean in the game shader
Each name maps to: pattern layer (texture array), base colour (sRGB), smoothness, metal, glow, pattern strength. `dye` can recolour any of them per vertex.
Pattern layers: 0 snow, 1 asphalt, 2 ice, 3 grass, 4 rock, 5 brick, 6 wood, 7 paint (scuffed enamel), 8 plaster, 9 slate, 10 cobble, 11 iron, 12 fabric, 13 bark, 14 gravel, 15 ashlar (dressed stone). Not patterns: 16 plain, 17 leaf (sways, light passes through), 18 glass (dark, glossy), 19 window (glass that is lit from inside when the place is alive), 20 lamp (glows when the place is alive), 21 skin, 22 always glowing, 23 wax/ice (light passes through), 24 rubber.

| name | layer | colour | smooth | metal | glow |
|---|---|---|---|---|---|
| amber (Maureen's paint) | 7 | E8871E | .72 | 0 | 0 |
| cream | 7 | EFE3C2 | .65 | 0 | 0 |
| paint_red | 7 | B8281C | .7 | 0 | 0 |
| paint_blue | 7 | 2F5C86 | .65 | 0 | 0 |
| paint_green | 7 | 2E5B46 | .6 | 0 | 0 |
| paint_white | 7 | E9E6DC | .55 | 0 | 0 |
| paint_black | 7 | 1C1D20 | .6 | 0 | 0 |
| paint_yellow | 7 | E9B824 | .65 | 0 | 0 |
| paint (recoloured per instance) | 7 | C8C8C8 | .7 | 0 | 0 |
| blade (scraped working steel) | 11 | A9B0B4 | .62 | .9 | 0 |
| steel | 11 | 8D949A | .55 | .85 | 0 |
| iron | 11 | 2F3438 | .42 | .5 | 0 |
| rust | 11 | 7A4326 | .2 | .2 | 0 |
| chrome | 16 | E4E8EA | .92 | 1 | 0 |
| brass | 16 | D0A64C | .8 | 1 | 0 |
| copper | 11 | B06A3C | .6 | .9 | 0 |
| rubber | 24 | 1B1C1E | .2 | 0 | 0 |
| glass | 18 | 2A3640 | .96 | 0 | 0 |
| window | 19 | FFC273 | .9 | 0 | 0 |
| lamp | 20 | FFD08A | .5 | 0 | 0 |
| beacon | 22 | FF9A1A | .6 | 0 | .7 |
| neon_red / neon_blue / neon_green | 20 | FF4A3A / 4AA8FF / 5BE38A | .5 | 0 | 0 |
| headlight | 22 | FFF1D0 | .9 | 0 | .5 |
| taillight | 22 | E01810 | .8 | 0 | .3 |
| ember | 22 | FF6A1C | .2 | 0 | .8 |
| snow | 0 | EEF3FA | .35 | 0 | 0 |
| ice | 23 | BFE2F2 | .92 | 0 | 0 |
| rock | 4 | 7C7A78 | .15 | 0 | 0 |
| ashlar | 15 | B7AA92 | .18 | 0 | 0 |
| ashlar_dark | 15 | 8A8178 | .18 | 0 | 0 |
| brick | 5 | 9A5238 | .15 | 0 | 0 |
| brick_dark | 5 | 6B4436 | .15 | 0 | 0 |
| plaster | 8 | E3D8C2 | .15 | 0 | 0 |
| plaster_pink / plaster_blue / plaster_yellow | 8 | D9A79A / 9FB6C4 / E2C584 | .15 | 0 | 0 |
| slate | 9 | 4E565F | .35 | 0 | 0 |
| tile_red | 9 | 9C4E36 | .25 | 0 | 0 |
| wood | 6 | 7A5636 | .25 | 0 | 0 |
| wood_dark | 6 | 4A3424 | .3 | 0 | 0 |
| wood_pale | 6 | B58E5E | .25 | 0 | 0 |
| trim | 6 | EDE8DA | .4 | 0 | 0 |
| bark | 13 | 5A4636 | .1 | 0 | 0 |
| needles | 17 | 2C4F3A | .2 | 0 | 0 |
| leaves | 17 | 7DA83A | .25 | 0 | 0 |
| blossom | 17 | F4C6D2 | .25 | 0 | 0 |
| grass | 17 | 6F9438 | .2 | 0 | 0 |
| wool_red / wool_blue / wool_green / wool_mustard / wool_grey / wool_plum | 12 | B23A30 / 34597E / 4B6B46 / CF9A32 / 77787A / 6A3F5C | .08 | 0 | 0 |
| canvas | 12 | 9A8E70 | .1 | 0 | 0 |
| denim | 12 | 3C4F6B | .1 | 0 | 0 |
| hivis | 12 | F08A1C | .2 | 0 | .12 |
| skin / skin2 / skin3 | 21 | E0AC8C / B87C58 / 80543A | .35 | 0 | 0 |
| hair / hair_grey | 12 | 4A3324 / B9B6AE | .3 | 0 | 0 |
| leather | 16 | 5B3A22 | .45 | 0 | 0 |
| paper | 16 | F2EBD8 | .2 | 0 | 0 |
| plain_black / plain_white | 16 | 17181A / F0EFEA | .45 | 0 | 0 |
| wicker | 6 | B48A50 | .2 | 0 | 0 |
| wax | 23 | F3E3B8 | .4 | 0 | 0 |
