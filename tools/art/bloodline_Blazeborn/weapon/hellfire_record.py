exec(open('/home/claude/nw/v2/fx.py').read())
fo=ImageFont.truetype('/usr/share/fonts/opentype/noto/NotoSerifCJK-Bold.ttc',24)
def lab(im,t): p=Image.fromarray(im[...,::-1]); d=ImageDraw.Draw(p); d.text((14,8),t,font=fo,fill=(255,235,200),stroke_width=2,stroke_fill=(0,0,0)); return np.array(p)[...,::-1]
J1,J5=simulate('Jet',True,5.2),simulate('Jet',False,4.6)
e=subprocess.Popen('ffmpeg -y -loglevel error -f rawvideo -pix_fmt bgr24 -s 960x910 -r 30 -i - -vf format=yuv420p -c:v libx264 -crf 20 -movflags +faststart /mnt/user-data/outputs/remake_Blazeborn_fx/Nidhogg_wrath_final.mp4'.split(),stdin=subprocess.PIPE)
for i in range(270): t=i/30; e.stdin.write(np.ascontiguousarray(np.vstack([lab(scene(t%4.5+.2,J1)[0][90:400],'玩家版 113'),lab(scene(t%4.5+.2,J5)[0],'夢境版 114')])).tobytes())
e.stdin.close(); e.wait()
