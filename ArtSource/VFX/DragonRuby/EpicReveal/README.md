# Dragon Ruby - shop reveal film ("Hỏa Long Xuất Thế")

Source of `My project/Assets/VFX/PaddleSkins/DragonRuby/Reveal/Film/PKV_DragonRuby_Reveal.mp4` (approved 22/12/2026). Storyboard and references:
`KICH_BAN.md`. How the game plays it: `My project/Assets/VFX/README.md`.

Everything runs from `BlenderWork/dragon_epic` (not in Git: the caches and frames take about 8 GB). Copy `src` there first. Blender 5 with
EEVEE, and Python 3.12 with numpy, scipy, numba, scikit-image, OpenCV and imageio-ffmpeg.

| Step | Script |
| --- | --- |
| Head, body, hair | `rebuild.sh`: `sculpt_head.py` (distance field to mesh, scales, colours), `build_dragon.py` (trunk, scales, fins, legs, hair guides), `sim_hair.py` (wind and pose of every frame) |
| Smoke, fire, stones | `bake_all.sh` (`fx_sim.py`, `pack_fx.py`), `rigid.py` (the floor breaking) |
| Timing, cameras, paddle | `timeline.py`: every shot, key and moment of the film |
| Plates | `scene.py` in Blender: the dragon and the paddle, and the room, with their depths. `queue60.sh` renders the lists at 60 pictures a second (`PKV_SUB=2`) |
| Film | `comp.py`: smoke, fire, lightning and embers by depth, grading (`finish60.sh` runs it on whatever `queue60.sh` has left); `encode60.sh` |
| The shop's light | `room_match.py` with a picture of the real room taken at 28.6 s of the reveal: the last shot ends in the same light |
| Checks | `qc.py` (missing, flat or odd pictures), `flash.py` (flashes per second), `strip.py` and `plate.py` (contact sheets of the film and of the plates) |
| Game data | `export_unity.py dragonruby_epic.json`, then PickleVerse > VFX > Build Dragon Ruby reveal in Unity |

The last shot (27.0 to 29.5 s) uses the camera, the paddle angle and the light of the shop's detail view: change one and the other must follow.
Encode without B-frames and with BT.709 tags (`encode60.sh`), or Windows skews the timestamps.
