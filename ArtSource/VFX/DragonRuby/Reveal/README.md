# Dragon Ruby - shop reveal ("Hỏa Long Nhập Vợt")

> Replaced in the game by the film in `../EpicReveal` (22/12/2026). Kept as the source of the first version; its mesh, shader and sound
> are no longer in the project.

Approved Blender demo (v2, 08/12/2026) and the data the game uses. Storyboard: `KICH_BAN.md`.

```
python sculpt_long.py <work>/dragon_long.npz                                                   # the long dragon (trunk x1.7)
blender --background --factory-startup --python reveal_demo.py -- <work> frames 0 599 100     # demo frames (post.py video ...)
blender --background --factory-startup --python reveal_demo.py -- <work> bake .               # dragonruby_reveal.json (this folder)
blender --background --factory-startup --python reveal_demo.py -- <work> mesh <dir> 15000 240 14   # DragonRubyRevealSpirit.fbx
```

Copy the FBX to `My project/Assets/VFX/PaddleSkins/DragonRuby/Reveal/Models/`, then run PickleVerse > VFX > Build skin reveals
in Unity. Every eased channel of the timeline (`ENV` in reveal_demo.py) becomes an AnimationCurve with flat tangents (the same
smoothstep), the head and camera keep their monotone cubic slopes, so the game plays the demo's timing exactly.
Coordinates for the game: Blender metres with y and z swapped, origin on the floor under the paddle.
