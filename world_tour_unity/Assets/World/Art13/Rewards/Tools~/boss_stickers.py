# GREMLOOK round 2: the eight boss stickers in the journal sticker look (black outline, white die-cut border, black drop shadow).
# Own drawings, no outside asset. Usage: python boss_stickers.py OUTDIR   -> boss_<venue>.png (356x340) and boss_<venue>_sm.png (168x160)
import sys, math, os
from PIL import Image, ImageDraw, ImageFilter, ImageChops
S = 4                      # supersample
W, H = 356, 340
BLK = (20, 16, 28, 255); WHT = (255, 255, 255, 255)
def c(h): h = h.lstrip('#'); return tuple(int(h[i:i+2], 16) for i in (0, 2, 4)) + (255,)

class Cv:
    def __init__(self):
        self.im = Image.new('RGBA', (W*S, H*S), (0, 0, 0, 0)); self.d = ImageDraw.Draw(self.im)
    def P(self, pts): return [(x*S, y*S) for x, y in pts]
    def ell(self, cx, cy, rx, ry, fill, ow=7):
        self.d.ellipse([(cx-rx)*S, (cy-ry)*S, (cx+rx)*S, (cy+ry)*S], fill=fill, outline=BLK if ow else None, width=int(ow*S))
    def rr(self, x0, y0, x1, y1, r, fill, ow=7):
        self.d.rounded_rectangle([x0*S, y0*S, x1*S, y1*S], radius=r*S, fill=fill, outline=BLK if ow else None, width=int(ow*S))
    def poly(self, pts, fill, ow=7):
        p = self.P(pts); self.d.polygon(p, fill=fill)
        if ow: self.d.line(p + [p[0]], fill=BLK, width=int(ow*S), joint='curve'); [self.d.ellipse([x-ow*S/2, y-ow*S/2, x+ow*S/2, y+ow*S/2], fill=BLK) for x, y in p]
    def line(self, pts, col=BLK, w=7):
        p = self.P(pts); self.d.line(p, fill=col, width=int(w*S), joint='curve')
        for x, y in (p[0], p[-1]): self.d.ellipse([x-w*S/2, y-w*S/2, x+w*S/2, y+w*S/2], fill=col)
    def arc(self, cx, cy, rx, ry, a0, a1, col=BLK, w=7):
        pts = [(cx+rx*math.cos(math.radians(a)), cy+ry*math.sin(math.radians(a))) for a in [a0+(a1-a0)*i/24 for i in range(25)]]
        self.line(pts, col, w)
    def eyes(self, cx, cy, sep, r, look=(0, 0.2)):
        for s in (-1, 1):
            self.ell(cx+s*sep, cy, r, r*1.12, WHT, 6)
            self.ell(cx+s*sep+look[0]*r, cy+look[1]*r, r*0.5, r*0.58, BLK, 0)
            self.ell(cx+s*sep+look[0]*r+r*0.17, cy+look[1]*r-r*0.2, r*0.16, r*0.16, WHT, 0)
    def smile(self, cx, cy, w, h, open_=True):
        if open_:
            pts = [(cx+w*math.cos(math.radians(a)), cy+h*math.sin(math.radians(a))) for a in range(0, 181, 10)]
            self.poly(pts, c('#7a1530'), 6)
            self.ell(cx+w*0.2, cy+h*0.62, w*0.38, h*0.3, c('#ff5c8a'), 0)
            self.d.polygon(self.P([(cx-w*0.98, cy+1), (cx+w*0.98, cy+1), (cx+w*0.98, cy-3), (cx-w*0.98, cy-3)]), fill=None)
        else:
            self.arc(cx, cy-h, w, h*1.6, 20, 160, BLK, 6)
    def blush(self, cx, cy, sep, r):
        for s in (-1, 1): self.ell(cx+s*sep, cy, r, r*0.7, c('#ff8fb0'), 0)

def finish(cv, name, outdir):
    a = cv.im; bb = a.getbbox()
    crop = a.crop(bb); k = min((W-46)*S/crop.width, (H-50)*S/crop.height, 1.0)
    crop = crop.resize((int(crop.width*k), int(crop.height*k)), Image.LANCZOS)
    a = Image.new('RGBA', (W*S, H*S), (0, 0, 0, 0)); a.paste(crop, (int(W*S/2-crop.width/2-5*S), int(H*S/2-crop.height/2-5*S)))
    sil = a.split()[3].point(lambda v: 255 if v > 8 else 0)
    def grow(img, px):
        return img.filter(ImageFilter.MaxFilter(1)) if px <= 0 else img.filter(ImageFilter.GaussianBlur(px*S/2.2)).point(lambda v: 255 if v > 60 else 0)
    border = sil.filter(ImageFilter.GaussianBlur(7*S)).point(lambda v: 255 if v > 40 else 0)   # white die-cut border, about 14 px
    shadow = ImageChops.offset(border, 10*S, 10*S)
    out = Image.new('RGBA', a.size, (0, 0, 0, 0))
    out.paste(Image.new('RGBA', a.size, BLK), (0, 0), shadow)
    out.paste(Image.new('RGBA', a.size, WHT), (0, 0), border)
    out.alpha_composite(a)
    big = out.resize((W, H), Image.LANCZOS)
    big.save(os.path.join(outdir, name + '.png'))
    big.resize((168, 160), Image.LANCZOS).save(os.path.join(outdir, name + '_sm.png'))

def coffee():
    v = Cv(); g = c('#2f6b3a'); core = c('#3a2a20')
    v.ell(178, 150, 112, 105, core, 8)
    for i, (rx, ry, rot) in enumerate([(112, 38, 20), (108, 40, -35), (100, 44, 75), (110, 36, 110), (104, 40, -80)]):
        pts = []
        for k in range(41):
            a = k/40*math.tau; x, y = rx*math.cos(a), ry*math.sin(a); r = math.radians(rot)
            pts.append((178+x*math.cos(r)-y*math.sin(r), 150+x*math.sin(r)+y*math.cos(r)))
        v.line(pts, BLK, 12); v.line(pts, g, 6)
    for i, (x, y, col) in enumerate([(88, 92, '#ffe9a8'), (270, 84, '#ff8fb0'), (62, 168, '#ffb066'), (292, 170, '#ffe9a8'), (110, 236, '#ff8fb0'), (250, 240, '#ffb066'), (178, 40, '#ff8fb0')]):
        v.rr(x-9, y-18, x+9, y-6, 3, c('#e8b230'), 5); v.ell(x, y, 17, 20, c(col), 6); v.ell(x-5, y-6, 4, 5, WHT, 0)
    v.rr(112, 252, 156, 304, 8, c('#f1e6d2'), 7); v.rr(200, 252, 244, 304, 8, c('#f1e6d2'), 7)   # cup feet
    v.rr(112, 252, 156, 268, 5, c('#4b2a17'), 0); v.rr(200, 252, 244, 268, 5, c('#4b2a17'), 0)
    v.eyes(178, 120, 36, 24); v.blush(178, 170, 62, 14)
    v.smile(178, 176, 52, 40)
    finish(v, 'boss_coffee', OUT)
def records():
    v = Cv()
    v.ell(170, 150, 128, 128, c('#15151b'), 8)
    for r in (116, 100, 84): v.arc(170, 150, r, r, 0, 360, c('#383846'), 4)
    v.arc(170, 150, 108, 108, 200, 250, c('#8c8ca6'), 6); v.arc(170, 150, 108, 108, 20, 70, c('#8c8ca6'), 6)
    v.line([(104, 52), (130, 88), (108, 108), (140, 136), (116, 154), (148, 188)], BLK, 17); v.line([(104, 52), (130, 88), (108, 108), (140, 136), (116, 154), (148, 188)], c('#f6f1de'), 10)   # the scratch
    v.ell(170, 150, 62, 62, c('#ff8a2a'), 7)
    v.eyes(170, 140, 22, 15); v.smile(170, 160, 24, 18); v.blush(170, 160, 38, 8)
    # tone arm
    v.line([(300, 70), (310, 140), (290, 210)], BLK, 20); v.line([(300, 70), (310, 140), (290, 210)], c('#c9ccd6'), 9)
    v.ell(300, 62, 22, 22, c('#c9ccd6'), 7); v.rr(268, 196, 300, 224, 6, BLK, 0)
    for x in (110, 232):
        v.rr(x-12, 268, x+12, 288, 4, c('#4a4a58'), 6)
        v.ell(x+4, 300, 36, 18, c('#e04a4a'), 7); v.rr(x-30, 306, x+38, 316, 5, WHT, 4)
    finish(v, 'boss_records', OUT)
def rec():
    v = Cv(); box = c('#4b4b5e'); cone = c('#f4ecd8')
    v.rr(66, 20, 290, 100, 14, box, 8); v.rr(54, 104, 302, 214, 14, box, 8); v.rr(66, 218, 290, 300, 14, box, 8)
    v.eyes(178, 56, 38, 22)
    v.ell(178, 160, 78, 50, c('#2a1018'), 7)
    v.smile(178, 148, 62, 34); v.blush(178, 148, 100, 9)
    v.ell(100, 258, 34, 30, cone, 6); v.ell(100, 258, 14, 12, c('#ff8fb0'), 5); v.ell(256, 258, 34, 30, cone, 6); v.ell(256, 258, 14, 12, c('#ff8fb0'), 5)
    for x, y in ((80, 40), (276, 40), (74, 134), (282, 134), (80, 280), (276, 280)): v.ell(x, y, 5, 5, c('#c9ccd6'), 0)
    v.line([(300, 150), (326, 130)], c('#17171c'), 9); v.line([(56, 150), (30, 170)], c('#17171c'), 9)
    v.ell(334, 126, 13, 13, WHT, 6); v.ell(22, 174, 13, 13, WHT, 6)
    finish(v, 'boss_rec', OUT)
def rooftop():
    v = Cv()
    v.line([(178, 214), (178, 270)], BLK, 22); v.line([(178, 214), (178, 270)], c('#6b6b80'), 10)
    v.line([(120, 306), (178, 262), (236, 306)], BLK, 20); v.line([(120, 306), (178, 262), (236, 306)], c('#6b6b80'), 9)
    v.poly([(236, 110), (330, 40), (330, 250), (236, 190)], c('#fff3b0'), 0)      # the beam
    v.poly([(236, 110), (330, 40), (330, 250), (236, 190)], None, 0) if False else None
    v.rr(66, 50, 262, 246, 40, c('#3a3a4c'), 8)
    v.ell(164, 148, 78, 78, c('#ffe34d'), 8); v.ell(164, 148, 62, 62, WHT, 6)
    v.ell(170, 152, 28, 32, BLK, 0); v.ell(178, 142, 9, 10, WHT, 0)
    v.rr(84, 62, 244, 92, 8, c('#ff4fa8'), 6); v.rr(84, 204, 244, 234, 8, c('#ff4fa8'), 6)     # barn-door eyelids
    v.smile(164, 226, 26, 12, False)
    v.line([(250, 110), (290, 96)], BLK, 8); v.line([(250, 190), (290, 204)], BLK, 8)
    finish(v, 'boss_rooftop', OUT)
def club():
    v = Cv()
    v.rr(52, 70, 304, 300, 30, c('#2a2a35'), 8); v.rr(138, 40, 218, 76, 12, c('#2a2a35'), 7)
    v.rr(72, 176, 284, 282, 14, c('#d9a441'), 6)
    for x in range(88, 284, 22): v.line([(x, 184), (x, 274)], c('#6b4a1c'), 3)
    v.rr(66, 90, 292, 120, 8, c('#3a3a4c'), 5)
    for x in (100, 140, 180, 220, 260): v.ell(x, 105, 8, 8, c('#e8b230'), 4)
    v.eyes(178, 150, 40, 22); 
    v.ell(112, 232, 32, 32, c('#f4ecd8'), 6); v.ell(112, 232, 13, 13, c('#ff8fb0'), 4); v.ell(244, 232, 32, 32, c('#f4ecd8'), 6); v.ell(244, 232, 13, 13, c('#ff8fb0'), 4)
    v.arc(178, 214, 34, 22, 15, 165, BLK, 8)
    for pts, col in (([(36, 100), (14, 84), (34, 70), (16, 52)], '#4be3ff'), ([(30, 160), (8, 148), (28, 132)], '#ff4fa8'), ([(320, 100), (344, 84), (322, 70), (342, 52)], '#ffe34d'), ([(326, 160), (348, 146), (330, 130)], '#4be3ff')):
        v.line(pts, BLK, 13); v.line(pts, c(col), 7)
    v.rr(100, 300, 150, 318, 6, BLK, 0); v.rr(206, 300, 256, 318, 6, BLK, 0)
    finish(v, 'boss_club', OUT)
def theater():
    v = Cv(); red = c('#c4202e'); dk = c('#8a1420')
    v.poly([(100, 100), (256, 100), (330, 296), (26, 296)], red, 8)
    for x0, x1 in ((120, 80), (178, 178), (236, 276)): v.line([(x0, 120), (x1, 290)], dk, 6)
    v.rr(80, 40, 276, 110, 16, c('#3a1018'), 8)                     # the hat rod / brim
    v.rr(96, 100, 260, 154, 12, dk, 7)                              # the veil flap
    v.eyes(178, 86, 34, 21, (0, 0.5))
    v.arc(178, 128, 30, 14, 20, 160, c('#ffd3dc'), 6)
    v.ell(300, 120, 22, 22, WHT, 7); v.line([(292, 176), (300, 138)], WHT, 24)  # waving glove
    v.line([(292, 176), (300, 138)], BLK, 3)
    v.rr(130, 296, 226, 314, 6, BLK, 0)
    finish(v, 'boss_theater', OUT)
def arena():
    v = Cv()
    v.rr(30, 40, 326, 248, 22, c('#2a2a35'), 8)
    cols = ['#ff4fa8', '#ffe34d', '#4be3ff', '#7cf08a', '#a78bfa', '#ff8a2a']
    for i, col in enumerate(cols): v.rr(44 + i*47, 52, 44 + i*47 + 43, 84, 0, c(col), 0)
    v.rr(44, 90, 312, 232, 6, c('#1b1b26'), 0)
    for s in (-1, 1):
        for dx, dy in ((0, 0), (1, 0), (0, 1), (1, 1), (2, 0), (2, 1)):
            v.rr(130+(s*62)-(8 if s < 0 else 0)+dx*14*(1 if s > 0 else -1) , 108 + dy*14, 130+(s*62)-(8 if s < 0 else 0)+dx*14*(1 if s > 0 else -1)+12, 120+dy*14, 0, c('#7cf08a'), 0) if False else None
    for ex in (112, 232):
        v.rr(ex-14, 106, ex+14, 134, 3, WHT, 4); v.rr(ex-5, 114, ex+7, 130, 0, BLK, 0)
    for i, (x, y) in enumerate([(88, 166), (102, 182), (116, 194), (140, 200), (164, 200), (188, 200), (212, 194), (226, 182), (240, 166)]):
        v.rr(x-9, y-9, x+9, y+9, 2, c('#ffe34d'), 3)
    v.rr(120, 248, 236, 276, 6, c('#3a3a4c'), 7)
    v.rr(66, 276, 100, 312, 6, BLK, 0); v.rr(256, 276, 290, 312, 6, BLK, 0)
    # foam finger
    v.rr(300, 154, 346, 256, 18, c('#ff8a2a'), 7); v.rr(318, 100, 342, 164, 11, c('#ff8a2a'), 7)
    v.line([(310, 214), (336, 214)], WHT, 5)
    finish(v, 'boss_arena', OUT)
def festival():
    v = Cv()
    v.line([(10, 100), (90, 130), (178, 100), (266, 130), (346, 100)], BLK, 5)
    for i, (x, col) in enumerate([(40, '#ff4fa8'), (100, '#ffe34d'), (160, '#4be3ff'), (222, '#7cf08a'), (290, '#ff8a2a')]):
        y = 100 + (30 if i % 2 == 0 else 0) * 0
        v.poly([(x-18, y+14), (x+18, y+14), (x, y+52)], c(col), 5)
    v.rr(108, 90, 248, 312, 18, WHT, 8)
    for y in range(110, 300, 44): v.rr(112, y, 244, y+22, 0, c('#ff4fa8'), 0)
    v.rr(108, 90, 248, 312, 18, None, 8)
    v.poly([(178, 8), (272, 78), (84, 78)], c('#ff4fa8'), 8); v.poly([(178, 8), (200, 78), (156, 78)], WHT, 0)
    v.line([(178, 8), (178, -8)], BLK, 5)
    v.eyes(178, 168, 28, 20); v.smile(178, 208, 26, 22); v.blush(178, 204, 48, 9)
    v.rr(90, 302, 266, 322, 8, c('#3a3a4c'), 7)
    finish(v, 'boss_festival', OUT)

OUT = sys.argv[1] if len(sys.argv) > 1 else '.'
if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    for f in (coffee, records, rec, rooftop, club, theater, arena, festival): f()
