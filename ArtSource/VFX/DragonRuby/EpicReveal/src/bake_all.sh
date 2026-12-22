B=D:/Blender/blender.exe
for kr in "dust 76" "ball 84" "wall 104"; do set -- $kr
  rm -f cache/fx/$1/r*.exr
  $B --background --factory-startup --python src/fx_sim.py -- $1 bake $2 > cache/fx/$1.log 2>&1; grep -E "BAKED|Error|Traceback" cache/fx/$1.log
done
