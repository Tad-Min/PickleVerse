"""post.py sheet <dir> <out.jpg> [cols]   contact sheet of the PNGs in <dir>
   post.py video <frames_dir> <out.mp4>    H.264 60 fps from f_####.png"""
import glob, os, subprocess, sys
from PIL import Image, ImageDraw

mode = sys.argv[1]
if mode == 'sheet':
    files = sorted(glob.glob(os.path.join(sys.argv[2], '*.png')))
    cols = int(sys.argv[4]) if len(sys.argv) > 4 else 3
    ims = [Image.open(f).convert('RGB') for f in files]
    w, h = ims[0].size
    s = 640 / w
    tw, th = int(w * s), int(h * s)
    rows = (len(ims) + cols - 1) // cols
    sheet = Image.new('RGB', (cols * tw, rows * th), (20, 20, 20))
    d = ImageDraw.Draw(sheet)
    for i, (f, im) in enumerate(zip(files, ims)):
        x, y = (i % cols) * tw, (i // cols) * th
        sheet.paste(im.resize((tw, th)), (x, y))
        n = int(os.path.basename(f)[2:6])
        d.text((x + 8, y + 6), '%s  t=%.2fs' % (os.path.basename(f), n / 60), fill=(255, 255, 0))
    sheet.save(sys.argv[3], quality=88)
    print('sheet', len(ims), sheet.size)
elif mode == 'video':
    import imageio_ffmpeg
    ff = imageio_ffmpeg.get_ffmpeg_exe()
    cmd = [ff, '-y', '-framerate', '60', '-i', os.path.join(sys.argv[2], 'f_%04d.png'), '-c:v', 'libx264', '-preset', 'slow', '-crf', '17',
           '-pix_fmt', 'yuv420p', '-movflags', '+faststart', sys.argv[3]]
    p = subprocess.run(cmd, capture_output=True, text=True)
    print(p.stderr[-800:])
    print('video', sys.argv[3], os.path.getsize(sys.argv[3]) if os.path.exists(sys.argv[3]) else 'MISSING')
