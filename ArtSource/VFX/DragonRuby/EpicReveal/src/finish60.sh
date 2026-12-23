# waits for the render queue and the running compositors, then composites what is left and checks the whole film
O="$1"; export PKV_SUB=2 OPENBLAS_NUM_THREADS=1
until grep -q "COMP3 DONE" logs/comp3.done 2>/dev/null; do sleep 10; [ "$(ls out/f60 | wc -l)" -ge 1170 ] && break; done
until grep -q "QUEUE DONE out/q_rest.txt" "$O"; do
  python src/comp.py plates/f60 out/f60 949 1770 1 3 >> logs/comp4.txt 2>&1; sleep 15
done
python src/comp.py plates/f60 out/f60 0 1770 1 6 >> logs/comp4.txt 2>&1
echo "PLATES $(ls plates/f60 | grep -c '^z_') COMPOSITED $(ls out/f60 | wc -l) $(date +%T)"
python src/qc.py out/f60 2>&1 | tail -25
python src/flash.py out/f60 .15 2>&1 | tail -15
