# queue60.sh <list file>: renders the pictures of each line into plates/f60 at 60 a second, three rounds
export PKV_SUB=2
for try in 1 2 3; do
  while read -r l; do
    [ -z "$l" ] && continue
    D:/Blender/blender.exe --background --factory-startup --python src/scene.py -- plates/f60 0 0 1 1920 1080 12 list=$l 2>&1 </dev/null | grep -E "Error|Trace|memory" | head -2
    echo "$1 try $try have $(ls plates/f60 | grep -c z_) $(date +%T)"
  done < <(tr -d '\r' < $1)
done
echo QUEUE DONE $1
