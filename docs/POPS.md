# How a new Pop should look

Read this before you add or change a background of the opened bubble. All 126 were picked one by one, and had to have "depth, just enough fidelity but still keeping the low bit vibe", and variety. A new one has to fit in with them.

![Twelve of the backgrounds](pops.png)

From the top left: Pink Moon, Midnight Roses, Neon City, Vaporwave, Cherry Pop, Snow Leopard, Watching You, Bubbles, Toads, Dark Academia, Fat Cat, Falling Stars.

## The look

- **A small scene with depth.** At least three layers: something far and dim, a middle, something near and bright. The background itself changes its colour across the bubble too.
- **Light from one side.** Round things go through four or five tones from shade to light. Where two tones meet is a grain of one or two pixels, never a smooth blur.
- **Real pixels.** 138 across the bubble, one tone each. Enough detail to know at once what it is, and it still looks like an old game.
- **Hardly any outlines.** Light, shade and colour keep things apart. A thin soft edge only where something would get lost. The strong outlines in Decora were the one thing that wasn't liked.
- **Few colours that belong together.** Mostly six to eight, ten at most, with one accent. Dark ones glow, light ones stay soft.
- **Glow and air.** Dotted halos around lights, stars that come and go, dust, sparks, bubbles.
- **Small, calm motions.** Things sway, breathe or drift, each at its own pace. Now and then something little happens, such as a shooting star. Nothing jumps, flashes or spins fast.

Don't make it simpler to be on the safe side. Versions with three colours or flat areas were turned down as too plain, and large flat pictures as cheap.

## The idea

- **It keeps what its name promises.** Matrix is the classic green rain, and in Strawberry everything is strawberries.
- **No two in a group share a layout.** The same even pattern with other motifs looked all alike.
- **Not always something large on the right.** At most about a third of a group. Other ways:

| Layout | Look at |
| --- | --- |
| A pattern over everything | Snow Leopard, Golden Tiger |
| Many things that hang, rise or drift | Cherry Pop, Bubbles, Golden Stars, Bardsong |
| A scene along the bottom | Neon City, Toads, Pink Flames |
| In from the edges | Red Plum, Starry Sea |

- **Creatures are the hardest.** Most of what was taken out were figures: walking ones, fairies, goblins, rats, a doll, a dragon, a namazu, a chocobo, a tonberry. The ones that stayed are large enough to be clear, sit still and have one simple shape: Fat Cat asleep, the head of Neko, Stitches. If you are not sure, leave the creature out and draw the place.
- **Fewer is better.** One float instead of two, one ladybird, fewer koi, fewer lips. Of a heap of gold only the coins stayed, without gems, a chest and a cup. Of the lucky cat only its head was wanted, and no faces on the pearls of Boba.
- **Motion goes the right way.** Steam rises, and a foot on the ground goes back while the one in the air comes forward. A still picture does not show it, so look at several steps in a row.
- **It must be clear what it is.** Skulls, ribbons and lips were sent back until they were.
- **Not scary, not nervous.** No sudden change of mood, and faces like Stitches and Oni don't blink.
- **Nothing sexual or violent against oneself,** and only our own drawings: no copied game art, characters or logos.
- **Names from FFXIV are fine, its designs are not:** no creatures, costumes or places drawn so that people recognise them as the game's. They could be taken down for it. A place may have the game's name and a general scene, such as a harbour at night for Kugane Nights or a town in the woods for Gridania.
- **Pride is flags and nothing else:** see [Motion](DESIGN.md#motion). A new one is a line with `Flag(…)`, in the flag's exact colours.

To see how something was done:

| For | Look at |
| --- | --- |
| Clouds, moon, halo | Pink Moon, Midnight Clouds |
| Water and reflections | Neon City, Fallen Hero |
| Flowers and leaves | Midnight Roses, Sunflowers, Red Plum |
| Fire and glow | Pink Flames, Soulfire |
| Fur | Snow Leopard, Golden Tiger |
| Glass and shine | Bubbles, Cherry Pop |
| Rooms | Dark Academia, Maid-sama |
| Cute and light | Cutiepie, Falling Stars, Flying Hearts, Ribbonette |
| Old games | Extra Lives, Loading |

## Where it has to work

- **Behind the writing.** The name is at about x 34 to 83, y 6 to 25, the status at x 8 to 88, y 33 to 45, and the player's picture left of the name. Behind the texts the pixels get softer by themselves. What matters goes to the right of x 92 or below y 47.
- **At every height.** From 34 pixels (only a name) over 73 (one line of status) to about 150. Players can cut off the top or the bottom of a background in a low bubble, and it is painted at least about 57 high for that. So what matters shouldn't be at the very edge. Flags are never cut, they always show all their stripes. Things stand on the lower edge, so measure from `h`, and make them smaller below 60. In the lowest bubbles a figure may be cut off, but it has to stay recognisable.
- **As a tile in the Pop tab.** 50 high and narrower than the bubble, without texts and standing still at step 40 (`Pops.StillStep`). That is also the picture for players with reduced motion.
- **In any one colour.** With "Custom colour" all tones become shades of one colour. Things have to differ in brightness, not only in hue.

## Adding one

1. Show the owner a picture first. The name is theirs to pick.
2. Draw it as a method in `Bolla/Core/Pops/Drawings/`, next to those it is most like. `PopDraw.cs` has what they share: `Ramp` (a value to a tone, with grain), `Form`, `Ball`, `Puffs` (clouds), `Halo`, `Twinkle` (stars), `HeartAt`, `Curve` and more. Flowers and the like are in `Drawings/PopParts.cs`.
3. Give it a line in its group in `PopBackground.cs`: id, name, colour of the bubble, two or three main colours, the method, up to ten further colours (`Tone.E0` to `Tone.E9`). The id is 1 to 16 small letters and never changes again, because it is in the players' profiles. The name can. Players with an older plugin see no background, so the server needs no change.
4. Raise the number of backgrounds in `PopsTests.cs`. The tests check that it can be drawn at any size, that it moves, and that the texts can be read on it.
5. Look at it at 34, 50, 73 and 126 high, at several steps, and in a light and a dark "Custom colour". `Bolla/Core/` compiles without Dalamud, so a small console program outside the repository can save the pictures.

Two rules for the code:

- **The same for everyone.** Everything follows from the step `n` and the size `w` and `h`. No random numbers, no clock, nothing remembered from the step before. `Bits` gives numbers that only look random.
- **Light on the PC.** It is painted eight times a second, on a background thread. The average is 0.4 ms, the slowest takes 1.5 ms: stay below that. Go over all pixels once at most, and keep what never moves with `Still` or `Plate`, under a key that stays the same. Don't make large lists for every picture: about 12 KB is normal, and with much more the game has to stop for the cleaning up.

## The four patterns

Waves, stars, meadow and scales (`PopPattern.cs`) are something else: a quiet band of 23 pixels along the bottom, in three strengths of the text's colour. Each is painted once as a strip and has to start again without a jump.
