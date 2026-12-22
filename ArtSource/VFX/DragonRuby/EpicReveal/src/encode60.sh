# encode60.sh <frames dir> <mp4 for the game> <mp4 to show, with the sound> <sound>
set -e
F=$(python -c "import imageio_ffmpeg as i; print(i.get_ffmpeg_exe())")
V="-vf scale=in_range=full:out_range=tv:out_color_matrix=bt709:flags=accurate_rnd+full_chroma_int,format=yuv420p,setparams=colorspace=bt709:color_primaries=bt709:color_trc=bt709:range=tv -c:v libx264 -preset slow -profile:v high -level 4.2 -b:v 12500k -maxrate 26M -bufsize 26M -g 60 -bf 0 -aq-mode 3 -colorspace bt709 -color_primaries bt709 -color_trc bt709 -color_range tv"
"$F" -y -loglevel error -framerate 60 -i "$1/f_%04d.png" $V -pass 1 -passlogfile out/x264 -an -f null NUL
"$F" -y -loglevel error -framerate 60 -i "$1/f_%04d.png" $V -pass 2 -passlogfile out/x264 -an -movflags +faststart "$2"
"$F" -y -loglevel error -i "$2" -i "$4" -map 0:v -map 1:a -c:v copy -c:a aac -b:a 256k -movflags +faststart "$3"
"$F" -hide_banner -i "$2" 2>&1 | grep -E "Duration|Stream"
ls -la "$2" "$3"
