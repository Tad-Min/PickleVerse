# head -> dragon -> hair and pose
export OPENBLAS_NUM_THREADS=2
python src/sculpt_head.py cache/head_h3.npz .006 | tail -1
python src/build_dragon.py cache/head_h3.npz cache/dragon.npz | tail -1
python src/sim_hair.py cache/dragon.npz cache/rig | tail -2
echo REBUILT $(date +%T)
