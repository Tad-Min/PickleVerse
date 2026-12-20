#!/bin/bash
# nướng cả ngày và đêm; mỗi việc một tiến trình để không tràn bộ nhớ card. nuong.sh "việc việc"
cd "$(dirname "$0")"; B=D:/Blender/blender.exe
r(){ $B --background ../work/$1.blend --python nuong.py -- $2 $3 $4 2>&1 | grep -E --line-buffered "Error|line [0-9]|NƯỚNG|LÁ |memory"; }
for v in ${1:-mau gach sang kinh dat dinh san la vung}; do [ $v != vung ] && r nhe ngay $v; [ $v != mau ] && [ $v != gach ] && [ $v != maudat ] && r nhe_dem dem $v; done; echo HET
