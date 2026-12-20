#!/bin/bash
# chờ nướng xong rồi làm phản chiếu, mây, ảnh lá, ghép tán cây, xuất cho Unity
cd "$(dirname "$0")"; B=D:/Blender/blender.exe; until grep -q "^HET" ../work/nuong.log; do sleep 10; done
$B --background ../work/san_pho.blend --python pano.py -- ngay 2>&1 | grep -E "Error|line |XONG"; $B --background ../work/san_pho_dem.blend --python pano.py -- dem 2>&1 | grep -E "Error|line |XONG"
$B --background --factory-startup --python may.py 2>&1 | grep -E "Error|line |XONG"; $B --background ../work/nhe.blend --python anh_la.py 2>&1 | grep -E "Error|line |XONG"
python cay_tam.py && python xuat.py luoi anh; echo "PHỤ HẾT"
