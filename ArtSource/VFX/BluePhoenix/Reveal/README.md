# Blue Phoenix - shop reveal ("Lam Phượng Phá Noãn")

Approved Blender demo (v2, 08/12/2026) and the data the game uses. Storyboard: `KICH_BAN.md`.

```
blender --background --factory-startup --python phoenix_demo.py -- <work> frames 0 599 100   # demo frames (post.py video ...)
blender --background --factory-startup --python phoenix_demo.py -- <work> bake .             # bluephoenix_reveal.json (this folder)
```

Then run PickleVerse > VFX > Build skin reveals in Unity. The game reuses the in-game phoenix (`BluePhoenixSpirit.fbx`, feather
atlas) and makes the egg in code (`BluePhoenixReveal.EggMesh`, the same lathe profile and shard Voronoi as `build_egg`), so the
reveal needs no mesh export. Every eased channel of the timeline (`ENV`) becomes an AnimationCurve with flat tangents (the same
smoothstep); the head keeps its monotone cubic slopes; the camera is sampled at 30 Hz with the follow already applied and thinned
to the keys needed within 0.5 mm. Heartbeat, rocking, vein glow and the egg light are computed in code from `beats`, as in `cues()`.
Coordinates for the game: Blender metres with y and z swapped, origin on the floor under the paddle.
Long renders: the RTX 3050 throttles at ~88 °C; `PHX_COOL` adds cool-down pauses and `frames` resumes from any frame.
