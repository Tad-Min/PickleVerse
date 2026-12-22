# PickleVerse VFX

Home of the game's visual effects. Each effect family has its own folder; shared shaders live in `Shaders/`.

```
VFX/
  Shaders/                 additive URP shaders shared by every effect
    SkinTrail.shader       ball trail ribbon (TrailRenderer): gradient, sliding facets, twinkles
    AdditiveFlipbook.shader  particle sprites / flipbooks (glints, dust, flashes)
    BallGlitter.shader     faceted glitter shell that sparkles around the ball
    DragonSpirit.shader    bends the straight dragon mesh along the sine flight (DragonSpine.hlsl holds the shared maths)
    DragonRibbon.shader    burning ribbon laid on the same sine curve
    DragonFire.shader      premultiplied fire sprites (particles, trail): red fire stays red over the blue court; _HotColor sets the core
    PhoenixSpirit.shader   the blue phoenix: rigid body and flapping wings on the flight, tail bent along the path, tips burning to ash
    BlackAsh.shader        premultiplied black ash and black flames whose embers glow in the particle colour
    RevealFilm.shader      Dragon Ruby reveal: the film over the finished frame, and its dissolve into the real room (RevealFilmPass)
    RevealFlame.shader     shop reveal: wall of flame on a unit cylinder (fire ring, fire column) from a runtime noise
    RevealGlow.shader      shop reveal: procedural shock rings, impact flash and streak
    RevealParticle.shader  shop reveal: texture-free embers / sparks (additive) and fire puffs (alpha)
    RevealPhoenix.shader   shop reveal: the in-game phoenix mesh on a baked path, blue fire with black feather edges
    RevealEgg.shader       shop reveal: the blue-black egg made in code - heartbeat veins, cracks along its shards, flying shards
    SakuraPetalParticle.shader  Sakura ball: cherry petals tumbling as mesh particles (2x2 sheet), lit, glowing as they leave the ball
    SakuraLand.shader      Sakura reveal: the landscape (rock, bark, blossom cards, modelled blossoms, meadow, mountains), one variant each;
                           SakuraLand.hlsl holds its light (low sun, sky fill, ambient), the pink mist and the sky ramp
    SakuraGrass.shader     Sakura reveal: grass blades bent on the GPU by the wind and gusts
    SakuraPetal.shader     Sakura reveal: the simulated falling and swirling petals (one dynamic mesh)
    SakuraSky.shader       Sakura reveal: sky dome with the low sun, its glow and the mist
    SakuraRibbon.shader    Sakura reveal: faint wind ribbons round the whirlwind
    K18Ribbon.shader       K18 ball: the three FPT ribbons and their hairlines, premultiplied, white-hot edge and filaments
    K18Tomb.shader         K18 reveal: the tomb's stone, moss and iron (triplanar, lit by the hall's light arrays); the statue variant
                           flies its 64 shards on the GPU, glows in the eyes and along the cracks. K18Reveal.hlsl holds the lights,
                           the haze and the triplanar helpers shared by the K18 reveal shaders
    K18Toad.shader         K18 reveal: the living toad (skinned), its eyes, headband and shirt decals, aura and dissolve into light
    K18Light.shader        K18 reveal: additive light rebuilt every frame (glows, stars, rings, torch flames, energy ribbons) and the circuits
    K18Cover.shader        K18 reveal: the three energy blades that cover the lens before the room comes back
  PaddleSkins/<Skin>/      signature ball effect of one paddle skin
    Textures/              made in Blender (source: ArtSource/VFX/<Skin>/)
    Materials/  Prefabs/   built by the editor tool below
    <Skin>.asset           PaddleSkinVfxProfile (skin id, trail look, ball and contact effects)
Resources/VFX/PaddleSkinVfxLibrary.asset   every profile the game loads at runtime
```

## How a paddle-skin effect works

- Every ball (bot match, online, custom room, training, tutorial) is registered through
  `BallPresentationRegistry.Register`, and every successful paddle contact is reported from `MatchActor.ConsumeContact`.
- `BallSkinVfx` looks up the hitter's rendered paddle skin (`PaddleAppearance.CurrentId`, already replicated online) in the
  library. A skin with a profile gets its trail, ball sparkle and contact burst; any other paddle restores the standard
  trail on its next hit. Presentation only: no network data, rules, physics or replays change.

## Paddle skins

| Skin id | Effect | Look |
| --- | --- | --- |
| `paddle.dragonruby` | Xích Long Truy Châu | a red dragon leaves the paddle and chases the glowing ball on a sine wave, with a fire ribbon, a mirrored golden ribbon and a dragon-head roar on contact |
| `paddle.gemstone` | Royal Court Sparkle | gold-to-emerald ribbon with diamond star glints, golden gem dust, glints orbiting a glittering ball, star burst on contact |
| `paddle.sakura` | Anh Đào Theo Gió | the ball glows pink and lights the court pink, trails a pink ribbon and sheds cherry petals that tumble, flutter and drift down behind it; a puff of petals, a pink flash and sparkles on contact |
| `paddle.k18` | Ba nguồn năng lượng FPT | a white flash and three-colour sparks on contact; three ribbons in the FPT colours (#FF7518, #43D62C, #168BFF) and three white hairlines weave round the ball's path, open into wide waves behind it and break into sparks that fade at their ends; a warm thin trail |
| `paddle.bluephoenix` | Lam Phượng Tung Cánh | a glowing blue phoenix bursts out of the paddle, spreads and beats its wings after the ball; its tail trails a blue fire ribbon and a black smoke ribbon, feather tips burn to black ash with blue embers, ash and black flames fall behind; a blue fire ring and the phoenix emblem flash on contact |

An effect that moves by itself derives from `BallSkinMotion` on its ball prefab: `BallSkinVfx` calls `Restart` on every
contact by that skin and `SetShown` every frame. `SpineBallMotion` (base of `DragonBallMotion` and `PhoenixBallMotion`)
records the ball's rendered path and hands 32 points and the wave to the shaders (y = A sin(2π x / wavelength), x = distance
flown since the contact). `K18BallRibbons` keeps the last 0.72 s of the ball's path and rebuilds its ribbons in one mesh every
frame, fixed in the air where the ball passed (no allocation).

Dragon Ruby sources: `ArtSource/VFX/DragonRuby` (`sculpt_dragon.py`, `make_vfx_textures.py`, `build_dragon_vfx.py`); the paddle
itself is `ArtSource/Paddles/DragonRuby`, assembled by **PickleVerse > Shop > Rebuild Dragon Ruby paddle**.

Blue Phoenix sources: `ArtSource/VFX/BluePhoenix/build_phoenix_vfx.py` (sprites, the phoenix mesh, its emblem); the paddle is
`ArtSource/Paddles/BluePhoenix` (`make_phoenix_maps.py` turns the reference painting into colour, relief, normal and mask
maps, `build_blue_phoenix.py` models, renders and exports it). Both run inside Blender, numpy only. **PickleVerse > Shop >
Rebuild Blue Phoenix paddle and effect** assembles both in Unity; **PickleVerse > VFX > Film paddle skin effect** films an
effect in the BotMatch court for review.

Sakura sources: `ArtSource/Paddles/Sakura` (`make_sakura_maps.py`, `build_sakura.py`: maps, model, renders, thumbnail, export) and
`ArtSource/VFX/Sakura` (`ball_demo.py` the approved ball effect, `make_sakura_vfx_textures.py` the petal, blossom, glow, sparkle,
ribbon, bark and noise textures, `Reveal/sakura_reveal.py` the reveal demo and its `export` mode). **PickleVerse > Shop > Rebuild
Sakura paddle, effect and reveal** assembles all three in Unity.

K18 sources: `ArtSource/Paddles/K18` (`make_k18_maps.py` with system Python and OpenCV: colour, relief, mask and the reveal maps of
the parts; `build_k18.py` in Blender: model, renders, thumbnail, `export`) and `ArtSource/VFX/K18` (`KICH_BAN.md` storyboard and
budgets, `ball_demo.py` the approved ball effect, `Reveal/` the tomb reveal: `sculpt_toad.py`, `build_toad.py`,
`make_reveal_textures.py`, `k18_reveal.py` and its `export` mode). **PickleVerse > Shop > Rebuild K18 paddle, effect and reveal**
assembles all three in Unity.

## Adding a new effect

1. Make its textures in Blender with a script under `ArtSource/VFX/<Skin>/` (see `ArtSource/VFX/Gemstone/build_gemstone_vfx.py`;
   `preview` mode renders a design preview, `flipbook` mode writes the textures here).
2. Add a `Build<Skin>()` method to `Scripts/VFX/Editor/PaddleSkinVfxBuilder.cs` and run
   **PickleVerse > VFX > Rebuild paddle skin effects**. It creates the materials, prefabs and profile and registers the
   profile in the library.
3. Keep particle systems in world space, without shadows or light probes, and under ~150 particles per effect.
4. Add the skin to the table above and a case to `src/Testing/Unity/EditMode/VFX`.

## Skin reveal in the Shop and the Collection

Opening the detail view of a skin that has `Resources/VFX/Reveals/<skin id>.asset` (`SkinRevealData`) plays its reveal once:
`PaddlePreview.Presented` starts the reveal of its kind on the preview studio (`DragonRubyReveal`, `BluePhoenixReveal`,
`SakuraReveal` or `K18Reveal`, all on `SkinReveal`), which drives the white grid room (`PaddlePreviewRoom`), the camera, the paddle, fire, sparks, lights and sound cues
from the baked timeline, then hands the camera back. A click, touch, key, drag or preview button skips to the end. While a reveal
plays, the front-end music fades out and pauses (`MusicHold`) so its own intro is heard alone; it resumes where it was when the reveal
ends, is skipped or the detail is closed. Skins without a reveal leave the music playing.

| Skin | Reveal | Blender source | Sounds (Vorbis) |
| --- | --- | --- | --- |
| Dragon Ruby (29.5 s) | a film: lightning breaks the floor, the dragon climbs out of the ring of fire in a whirlwind, roars and flies into a jet-black paddle; its artwork burns in close up; a blast of fire burns away on the paddle in the grid room | `ArtSource/VFX/DragonRuby/EpicReveal` | the user's sound, 29.5 s stereo |
| Blue Phoenix | in the dark room an egg beats, cracks and bursts in blue-black fire; the phoenix screams and dives in; a ring of fire flares | `ArtSource/VFX/BluePhoenix/Reveal` | egg crack, cry, fire (shared) |
| K18 (25 s) | in the dark, nine pairs of torches light up down a mossy stone tomb towards the FPT toad, a statue on its throne; the camera flies to its eyes, they glow; circuits run over the stone, three energies form a core that sinks into it; the statue shatters, the toad gathers its power and forges a jet-black paddle; a slow close-up from the crown to the pommel lights the circuits, takes in the toad, writes K18, winds the grip and stamps F, P, T; the energies cover the lens and part on the grid room | `ArtSource/VFX/K18/Reveal` | the user's 24.5 s sound, stereo |
| Sakura (12 s) | a cherry tree on a rock outcrop sheds its petals; they gather into a whirlwind that fills the screen; the paddle appears in its eye; the petals drift down and a gust sweeps the land away into the grid room; nine shots, wide and close | `ArtSource/VFX/Sakura/Reveal` | the user's 12 s intro, stereo |

The Dragon Ruby reveal is a film (1920 x 1080, 60 pictures a second, H.264) rendered in Blender: 3 million triangles, 30,000 hairs and
simulated smoke and fire that no frame of the game could hold. `DragonRubyReveal` plays it with a `VideoPlayer` and `RevealFilmPass` draws
it on the finished frame, under the HUD and at the screen's own resolution, so the player's render scale does not soften it; the room, its
grading and the paddle are switched off meanwhile, so a frame costs one texture read. The clock waits for the film's first picture and
follows it, which keeps the sound and the picture together. The film's last shot stands where the shop's own camera stands, in the shop's
own light: from 28.2 to 28.6 s it dissolves into the real room and paddle and the player can turn the paddle. If the film cannot be decoded the paddle is shown straight away. **PickleVerse > VFX > Build
Dragon Ruby reveal** builds the data from `dragonruby_epic.json` (`export_unity.py`).

Rebuild the others with PickleVerse > VFX > Build skin reveals (reads `<skin>_reveal.json`, written by the demo script's bake mode). The
egg is made in code and the phoenix reuses the in-game spirit mesh and feather atlas, so the Blue Phoenix reveal adds only its two
sounds and small materials to the build.

The Sakura reveal plays in its own land instead of the room until the last shot. `sakura_reveal.py ... export <folder>` bakes the
outcrop's stone into colour and normal maps on a light mesh and writes the land meshes (`sakura_land.bytes`: rock, wood with bark
UVs, blossom cards, the hero cluster, blossom masses, four mountain ranges) and the timeline, shots and staging
(`sakura_reveal.json`); **PickleVerse > VFX > Build Sakura reveal** turns them into mesh assets (compressed, not readable),
materials and the data. The grass (blades bent on the GPU), the sky dome, the meadow, the wind ribbons and the petals are made in
code when the reveal first plays; the petals follow the demo's simulation on the CPU at 60 Hz in one dynamic mesh (no allocation).

The K18 reveal also plays in its own place until the room comes back at 23.8 s. `k18_reveal.py ... export <folder>` writes the
timeline, the camera and the staging (`k18_reveal.json`: 50 channels at 30 Hz, torches, lights, the 64 shards), the tomb and the
statue (`k18_tomb.bytes`) and the living toad (`k18_toad.bytes`: skinned mesh, 11 bones and its animation); **PickleVerse > VFX >
Build K18 reveal** turns them into mesh assets (not readable), the toad's skinned mesh and its animation clip, materials and the data.
The toad plays its clip through an Animator on a manually evaluated playable graph; a URP Volume adds bloom, a vignette and (on
desktops) a Gaussian depth of field behind the demo's focus while it plays (Bokeh is stripped from player builds); all the light
effects are rebuilt every frame in three dynamic meshes from the demo's formulas (no allocation). While it plays the reveal renders at
no more than the screen's resolution with 2x MSAA and lowers the scale down to 70 % when the slowest frames pass 16 ms
(`SettingsRuntime.SetPresentationScale`, released at the end). The tomb's triangles are stored nearest the entrance first so the depth
test skips hidden pixels; its shader reads only the triplanar planes that carry weight, moss only where it grows, relief maps only up
close, and skips lights too far to matter. Phones take a lighter path: no moss cards, torches lit in pairs, fewer specks, no depth of
field and the `K18_LITE` tomb shading (no relief maps, one triplanar plane).

