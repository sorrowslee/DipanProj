import cairocffi as cairo, numpy as np, importlib, sys
import crow as C; import crow3 as D
C.STROKES=D.STROKES; C.SHARP=D.SHARP
S=600; R=230
surf=cairo.ImageSurface(cairo.FORMAT_ARGB32,S,S); c=cairo.Context(surf)
c.set_source_rgb(0.18,0.16,0.15); c.paint()
c.arc(S/2,S/2,R,0,2*np.pi); c.set_source_rgb(0.03,0.02,0.03); c.fill()
c.arc(S/2,S/2,R,0,2*np.pi); c.set_line_width(6); c.set_source_rgb(1,0.78,0.3); c.stroke()
c.set_line_cap(cairo.LINE_CAP_ROUND); c.set_line_join(cairo.LINE_JOIN_ROUND)
for pl in C.polylines():
    c.move_to(S/2+pl[0,0]*R*0.92,S/2-pl[0,1]*R*0.92)
    for x,y in pl[1:]: c.line_to(S/2+x*R*0.92,S/2-y*R*0.92)
    c.set_line_width(int(sys.argv[1]) if len(sys.argv)>1 else 6); c.set_source_rgb(1,0.8,0.35); c.stroke()
surf.write_to_png('crow2_view.png')
