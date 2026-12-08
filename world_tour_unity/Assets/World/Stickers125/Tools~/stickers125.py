# STICKERS (12.5): the hidden stickers' art, drawn in code (Pillow). Our own drawings: no brands, no known characters, no logos.
# Run: python stickers125.py <outdir> [--sheet <png>] [--variant]
# Each design is drawn at 512 px, shrunk, then given the journal sticker look: dark edge, white die-cut border, soft drop shadow, saved at 104 px.
# --variant also writes a second colourway (_b, hue turned) for the streets' stickers.
import sys, math, os, colorsys
from PIL import Image, ImageDraw, ImageFilter

S = 512
OL = (43, 34, 51, 255)
W = (255, 255, 255, 255)
CLEAR = (0, 0, 0, 0)
def C(h):
    h = h.lstrip('#'); return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), 255)

RED, ORG, YEL, GRN, TEAL, BLU, PUR, PNK = C('ef476f'), C('f78c3a'), C('ffd166'), C('5cc27a'), C('2ec4b6'), C('4a90e2'), C('9b6bd6'), C('ff8fc1')
BRN, TAN, CRM, GRY, LGY, WHT, DK = C('8d5a3b'), C('d9a066'), C('fff1d6'), C('9aa3b2'), C('d9dee6'), C('ffffff'), C('3b3347')
SKY, NAV, NEON = C('8fd3ff'), C('2d3a6e'), (30, 20, 60, 255)

def ell(d, b, f, w=10): d.ellipse(b, fill=f, outline=OL, width=w)
def rr(d, b, f, r=20, w=10): d.rounded_rectangle(b, radius=r, fill=f, outline=OL, width=w)
def rc(d, b, f, w=10): d.rectangle(b, fill=f, outline=OL, width=w)
def poly(d, p, f, w=10):
    d.polygon(p, fill=f)
    if w: d.line(list(p) + [p[0]], fill=OL, width=w, joint='curve')
def ln(d, p, c=OL, w=10): d.line(p, fill=c, width=w, joint='curve')
def dot(d, x, y, r, f=OL): d.ellipse((x - r, y - r, x + r, y + r), fill=f)
def star_pts(cx, cy, R, r, n=5, rot=-90):
    p = []
    for i in range(n * 2):
        a = math.radians(rot + i * 180 / n); k = R if i % 2 == 0 else r
        p.append((cx + k * math.cos(a), cy + k * math.sin(a)))
    return p
def heart_pts(cx, cy, s):
    pts = []
    for i in range(0, 360, 6):
        t = math.radians(i)
        pts.append((cx + 16 * math.sin(t) ** 3 * s, cy - (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)) * s))
    return pts
def heart(d, cx, cy, s, f, w=10): poly(d, heart_pts(cx, cy, s), f, w)
def shine(d, x, y, rw, rh): d.ellipse((x - rw, y - rh, x + rw, y + rh), fill=(255, 255, 255, 150))
def face(d, cx, cy, s=1.0):
    dot(d, cx - 28 * s, cy, 8 * s); dot(d, cx + 28 * s, cy, 8 * s)
    d.arc((cx - 24 * s, cy + 2 * s, cx + 24 * s, cy + 40 * s), 20, 160, fill=OL, width=int(8 * s))

# ------------------------------------------------------------------ town
def house(d):
    rc(d, (120, 230, 392, 400), C('ffd9b3')); rc(d, (330, 120, 372, 200), RED); poly(d, [(90, 240), (256, 100), (422, 240)], RED)
    rc(d, (225, 290, 290, 400), BRN); dot(d, 276, 348, 6, YEL); rc(d, (150, 270, 205, 325), SKY); rc(d, (310, 270, 365, 325), SKY)
def tree(d):
    rc(d, (225, 300, 287, 420), BRN)
    for x, y, r in [(256, 180, 100), (190, 250, 70), (322, 250, 70)]: ell(d, (x - r, y - r, x + r, y + r), GRN)
    for x, y in [(230, 170), (300, 220), (200, 250)]: dot(d, x, y, 14, RED)
def lamp(d):
    rc(d, (240, 190, 272, 410), DK); rr(d, (190, 395, 322, 435), DK, 14)
    poly(d, [(196, 200), (316, 200), (290, 110), (222, 110)], YEL); rr(d, (206, 90, 306, 120), DK, 10); shine(d, 245, 160, 14, 24)
def bench(d):
    rc(d, (120, 340, 150, 420), DK); rc(d, (362, 340, 392, 420), DK); rc(d, (110, 200, 140, 340), DK); rc(d, (372, 200, 402, 340), DK)
    rr(d, (90, 200, 422, 260), BRN, 10); rr(d, (90, 280, 422, 340), TAN, 10)
def bike(d):
    for cx in (140, 372): ell(d, (cx - 80, 270, cx + 80, 430), CLEAR, 14); dot(d, cx, 350, 10)
    ln(d, [(140, 350), (230, 350), (200, 240), (140, 350)], BLU, 14); ln(d, [(230, 350), (330, 240), (372, 350)], BLU, 14); ln(d, [(200, 240), (330, 240)], BLU, 14)
    ln(d, [(330, 240), (320, 190), (360, 185)], OL, 14); ln(d, [(185, 230), (220, 225)], OL, 16)
def mailbox(d):
    rc(d, (236, 270, 276, 420), BRN); rr(d, (150, 130, 362, 280), BLU, 70); rr(d, (150, 200, 362, 280), BLU, 14)
    rc(d, (300, 90, 320, 180), RED); poly(d, [(320, 95), (370, 110), (320, 130)], RED); rr(d, (200, 215, 312, 240), DK, 8)
def bus(d):
    rr(d, (70, 160, 442, 370), YEL, 40)
    for i in range(4): rc(d, (100 + i * 80, 195, 160 + i * 80, 255), SKY)
    rc(d, (70, 290, 442, 306), ORG, 4)
    for cx in (150, 360): ell(d, (cx - 42, 330, cx + 42, 414), DK); dot(d, cx, 372, 14, LGY)
    dot(d, 95, 330, 12, WHT)
def kite(d):
    poly(d, [(256, 60), (370, 190), (256, 330), (142, 190)], PNK); ln(d, [(256, 60), (256, 330)], OL, 8); ln(d, [(142, 190), (370, 190)], OL, 8)
    ln(d, [(256, 330), (230, 380), (290, 420), (250, 470)], OL, 8)
    for i, (x, y) in enumerate([(236, 395), (270, 435)]): poly(d, [(x - 22, y - 12), (x + 22, y - 12), (x, y + 18)], [YEL, TEAL][i], 8)
def fountain(d):
    rc(d, (236, 190, 276, 320), GRY); rr(d, (90, 350, 422, 420), LGY, 20); rr(d, (130, 310, 382, 360), GRY, 14)
    ell(d, (190, 150, 322, 210), SKY)
    for dx in (-60, 0, 60): ln(d, [(256, 160), (256 + dx, 110), (256 + dx * 1.6, 200)], TEAL, 10)
def bone(d):
    ln(d, [(150, 340), (362, 172)], OL, 76)
    for x, y in [(130, 330), (172, 372), (342, 142), (384, 184)]: ell(d, (x - 36, y - 36, x + 36, y + 36), CRM)
    ln(d, [(150, 340), (362, 172)], CRM, 50)
# ------------------------------------------------------------------ coffee
def cup(d):
    poly(d, [(120, 190), (392, 190), (350, 400), (162, 400)], WHT); poly(d, [(112, 190), (400, 190), (392, 245), (122, 245)], BRN)
    ell(d, (350, 230, 440, 320), CLEAR, 14); ln(d, [(220, 150), (230, 110), (210, 70)], LGY, 14); ln(d, [(290, 150), (300, 110), (280, 80)], LGY, 14)
    heart(d, 256, 320, 4.5, RED, 6)
def heartmug(d):
    ell(d, (320, 220, 440, 340), CLEAR, 18); rr(d, (120, 170, 360, 400), PNK, 60)
    ell(d, (140, 175, 340, 225), BRN, 8); heart(d, 240, 320, 5.5, WHT, 6); shine(d, 160, 290, 10, 40)
def croissant(d):
    pts = [(80, 360), (130, 250), (200, 190), (256, 175), (312, 190), (382, 250), (432, 360), (390, 390), (340, 300), (256, 270), (172, 300), (122, 390)]
    poly(d, pts, TAN)
    for x1, y1, x2, y2 in [(200, 190, 215, 285), (256, 175, 256, 268), (312, 190, 297, 285), (130, 250, 170, 305), (382, 250, 342, 305)]: ln(d, [(x1, y1), (x2, y2)], OL, 8)
def bean(d):
    ell(d, (130, 110, 382, 410), BRN); ln(d, [(300, 140), (230, 220), (280, 290), (210, 380)], OL, 14); shine(d, 190, 190, 14, 36)
def teapot(d):
    poly(d, [(350, 270), (440, 190), (460, 215), (370, 320)], TEAL); ell(d, (60, 230, 140, 330), CLEAR, 14)
    ell(d, (120, 190, 360, 400), TEAL); rr(d, (170, 150, 310, 210), TEAL, 14); dot(d, 240, 140, 22, YEL); heart(d, 240, 300, 4, PNK, 6); shine(d, 170, 260, 12, 34)
def cupcake(d):
    poly(d, [(140, 270), (372, 270), (340, 420), (172, 420)], PNK)
    for x in (190, 240, 290, 330): ln(d, [(x, 275), (x - 12 + (x - 256) * 0.2, 415)], OL, 6)
    ell(d, (110, 160, 402, 300), C('ffe0ef')); ell(d, (160, 100, 352, 230), C('ffe0ef')); ell(d, (200, 50, 312, 150), C('ffe0ef')); dot(d, 256, 50, 24, RED)
    for x, y in [(190, 220), (300, 210), (250, 260)]: ln(d, [(x, y), (x + 20, y - 10)], BLU, 10)
def cookie(d):
    ell(d, (90, 110, 422, 440), TAN)
    for x, y, r in [(190, 210, 28), (300, 190, 24), (270, 290, 30), (180, 330, 24), (340, 350, 26)]: ell(d, (x - r, y - r, x + r, y + r), BRN, 6)
    ln(d, [(150, 160), (180, 135)], WHT, 8)
def donut(d):
    ell(d, (90, 110, 422, 420), TAN); ell(d, (110, 125, 402, 385), PNK); ell(d, (200, 220, 312, 300), CLEAR, 12)
    for x, y, c in [(160, 220, YEL), (330, 180, TEAL), (350, 300, WHT), (200, 340, YEL), (280, 150, BLU), (160, 290, TEAL)]: ln(d, [(x, y), (x + 22, y + 10)], c, 12)
def milk(d):
    poly(d, [(170, 190), (342, 190), (342, 410), (170, 410), (170, 190)], WHT); poly(d, [(170, 190), (256, 100), (342, 190)], WHT)
    rc(d, (200, 80, 312, 108), BLU); rc(d, (170, 270, 342, 340), SKY); heart(d, 256, 305, 3.2, WHT, 5)
def kettle(d):
    poly(d, [(370, 280), (440, 220), (456, 250), (390, 310)], RED); ln(d, [(150, 200), (256, 90), (362, 200)], DK, 18)
    ell(d, (120, 190, 380, 410), RED); rr(d, (210, 150, 290, 200), RED, 14); dot(d, 250, 140, 20, DK); shine(d, 180, 280, 12, 40)
# ------------------------------------------------------------------ records
def vinyl(d):
    ell(d, (70, 70, 442, 442), DK)
    for r in (150, 118, 90): d.ellipse((256 - r, 256 - r, 256 + r, 256 + r), outline=(90, 80, 110, 255), width=4)
    ell(d, (196, 196, 316, 316), RED); dot(d, 256, 256, 14, WHT); ln(d, [(150, 130), (200, 100)], (255, 255, 255, 120), 10)
def sleeve(d):
    rc(d, (110, 110, 402, 402), BLU); ell(d, (150, 150, 362, 362), DK, 8); ell(d, (210, 210, 302, 302), YEL); dot(d, 256, 256, 10, WHT)
    poly(d, star_pts(150, 150, 28, 12), YEL, 6)
def turntable(d):
    rr(d, (70, 140, 442, 400), BRN, 24); ell(d, (110, 170, 330, 390), DK); ell(d, (190, 250, 250, 310), RED)
    ln(d, [(400, 170), (400, 240), (290, 320)], LGY, 14); dot(d, 400, 170, 16, GRY); rc(d, (350, 330, 420, 370), YEL, 6)
def cassette(d):
    rr(d, (70, 140, 442, 380), PNK, 24); rr(d, (110, 175, 402, 270), CRM, 14)
    for cx in (190, 322): ell(d, (cx - 34, 195, cx + 34, 250), WHT, 8); dot(d, cx, 222, 10)
    poly(d, [(150, 380), (190, 310), (322, 310), (362, 380)], DK); rc(d, (230, 318, 282, 340), LGY, 4)
def headphones(d):
    d.arc((120, 90, 392, 360), 180, 360, fill=OL, width=44); d.arc((120, 90, 392, 360), 180, 360, fill=PUR, width=24)
    rr(d, (90, 240, 190, 390), TEAL, 40); rr(d, (322, 240, 422, 390), TEAL, 40); rr(d, (110, 270, 180, 370), WHT, 30); rr(d, (332, 270, 402, 370), WHT, 30)
def notes(d):
    poly(d, [(190, 130), (392, 90), (392, 150), (190, 190)], PUR); rc(d, (190, 130, 212, 360), OL, 0); rc(d, (370, 90, 392, 320), OL, 0)
    for x, y in ((150, 370), (330, 330)): ell(d, (x - 52, y - 36, x + 52, y + 36), PUR)
def radio(d):
    ln(d, [(380, 160), (440, 70)], OL, 10); rr(d, (80, 160, 432, 410), ORG, 36); ell(d, (130, 220, 270, 360), CRM)
    for i in range(3): ln(d, [(160, 255 + i * 30), (240, 255 + i * 30)], OL, 6)
    ell(d, (310, 220, 390, 300), YEL); dot(d, 350, 260, 6); rc(d, (310, 320, 395, 345), LGY, 4)
def mic(d):
    poly(d, [(220, 235), (292, 235), (280, 420), (232, 420)], DK); rc(d, (232, 280, 280, 300), RED, 4)
    ell(d, (180, 70, 332, 230), GRY)
    for i in range(4): ln(d, [(196, 100 + i * 30), (316, 100 + i * 30)], (90, 100, 120, 255), 4)
def horn(d):
    rr(d, (120, 340, 280, 420), BRN, 14); poly(d, [(160, 300), (400, 80), (440, 230), (200, 360)], YEL); ell(d, (350, 70, 450, 250), ORG)
def goldrecord(d):
    ell(d, (70, 70, 442, 442), YEL)
    for r in (150, 118): d.ellipse((256 - r, 256 - r, 256 + r, 256 + r), outline=C('d9a520'), width=5)
    ell(d, (196, 196, 316, 316), WHT); poly(d, star_pts(256, 256, 44, 18), YEL, 6)
# ------------------------------------------------------------------ rec (sports)
def soccer(d):
    ell(d, (80, 80, 432, 432), WHT)
    for a in range(5):
        t = math.radians(-90 + a * 72); ln(d, [(256 + 62 * math.cos(t), 256 + 62 * math.sin(t)), (256 + 160 * math.cos(t), 256 + 160 * math.sin(t))], OL, 8)
    poly(d, star_pts(256, 256, 62, 62, 5, -90)[::2], DK, 6)
def basketball(d):
    ell(d, (80, 80, 432, 432), ORG); ln(d, [(256, 80), (256, 432)], OL, 8); ln(d, [(80, 256), (432, 256)], OL, 8)
    d.arc((-80, 80, 180, 432), -60, 60, fill=OL, width=8); d.arc((332, 80, 592, 432), 120, 240, fill=OL, width=8)
def baseball(d):
    ell(d, (100, 100, 412, 412), WHT); d.arc((20, 120, 240, 392), -50, 50, fill=RED, width=8); d.arc((272, 120, 492, 392), 130, 230, fill=RED, width=8)
    for i in range(4): ln(d, [(160 + i * 4, 170 + i * 45), (190 + i * 4, 180 + i * 45)], RED, 6); ln(d, [(352 - i * 4, 170 + i * 45), (322 - i * 4, 180 + i * 45)], RED, 6)
def racket(d):
    ln(d, [(280, 300), (400, 440)], OL, 40); ln(d, [(280, 300), (400, 440)], BRN, 22)
    ell(d, (110, 70, 330, 330), TEAL, 24)
    for i in range(1, 5): ln(d, [(110 + i * 44, 120), (110 + i * 44, 290)], WHT, 4); ln(d, [(140, 90 + i * 48), (310, 90 + i * 48)], WHT, 4)
    ell(d, (110, 70, 330, 330), CLEAR, 24); dot(d, 400, 150, 36, YEL)
def trophy(d):
    ell(d, (70, 120, 170, 220), CLEAR, 16); ell(d, (342, 120, 442, 220), CLEAR, 16)
    poly(d, [(150, 100), (362, 100), (340, 240), (290, 290), (222, 290), (172, 240)], YEL)
    rc(d, (236, 290, 276, 350), YEL); rr(d, (170, 350, 342, 420), BRN, 12); poly(d, star_pts(256, 180, 40, 18), WHT, 6)
def whistle(d):
    ell(d, (205, 100, 255, 150), CLEAR, 12); rr(d, (290, 180, 450, 250), SKY, 18); ell(d, (130, 180, 330, 380), SKY); ell(d, (190, 240, 270, 320), DK)
def sneaker(d):
    poly(d, [(90, 360), (90, 200), (180, 150), (250, 250), (340, 270), (430, 330), (430, 380), (90, 380)], RED); rr(d, (80, 355, 440, 410), WHT, 14)
    for i in range(3): ln(d, [(200 + i * 30, 215 + i * 25), (235 + i * 30, 190 + i * 25)], WHT, 8)
def medal(d):
    poly(d, [(170, 60), (230, 60), (290, 220), (230, 220)], BLU); poly(d, [(342, 60), (282, 60), (222, 220), (282, 220)], RED)
    ell(d, (150, 200, 362, 412), YEL); poly(d, star_pts(256, 306, 50, 22), WHT, 6)
def football(d):
    poly(d, [(70, 256), (160, 150), (256, 120), (352, 150), (442, 256), (352, 362), (256, 392), (160, 362)], BRN)
    ln(d, [(190, 256), (322, 256)], WHT, 12)
    for x in (220, 256, 292): ln(d, [(x, 236), (x, 276)], WHT, 8)
    ln(d, [(130, 190), (130, 322)], WHT, 10); ln(d, [(382, 190), (382, 322)], WHT, 10)
def skate(d):
    for cx in (150, 362): ell(d, (cx - 38, 250, cx + 38, 326), YEL); dot(d, cx, 288, 9)
    rr(d, (70, 190, 442, 245), PUR, 26); rr(d, (130, 245, 190, 262), DK, 4); rr(d, (322, 245, 382, 262), DK, 4); poly(d, star_pts(256, 218, 18, 8), YEL, 4)
# ------------------------------------------------------------------ rooftop (sky)
def sun(d):
    for i in range(12):
        t = math.radians(i * 30); ln(d, [(256 + 120 * math.cos(t), 256 + 120 * math.sin(t)), (256 + 190 * math.cos(t), 256 + 190 * math.sin(t))], OL, 36)
    for i in range(12):
        t = math.radians(i * 30); ln(d, [(256 + 124 * math.cos(t), 256 + 124 * math.sin(t)), (256 + 184 * math.cos(t), 256 + 184 * math.sin(t))], ORG, 20)
    ell(d, (136, 136, 376, 376), YEL); face(d, 256, 250, 1.2)
def cloud(d):
    for x, y, r in [(170, 280, 70), (256, 220, 90), (350, 270, 75), (256, 310, 70)]: ell(d, (x - r, y - r, x + r, y + r), WHT)
    for x, y, r in [(170, 280, 62), (256, 225, 82), (350, 270, 67), (256, 305, 62)]: d.ellipse((x - r, y - r, x + r, y + r), fill=WHT)
    face(d, 256, 280, 1.0)
def rainbow(d):
    cols = [RED, ORG, YEL, GRN, BLU, PUR]
    d.arc((52, 100, 460, 510), 180, 360, fill=OL, width=24 * 6 + 30)
    for i, c in enumerate(cols): d.arc((70 + i * 22, 120 + i * 22, 442 - i * 22, 490 - i * 22), 180, 360, fill=c, width=24)
    for x, y in [(110, 330), (400, 330)]:
        for dx, dy, r in [(0, 0, 40), (40, 10, 34), (-35, 12, 32)]: ell(d, (x + dx - r, y + dy - r, x + dx + r, y + dy + r), WHT, 8)
def moon(d):
    m = Image.new('RGBA', (S, S), CLEAR); md = ImageDraw.Draw(m)
    md.ellipse((100, 80, 410, 430), fill=OL); md.ellipse((172, 40, 480, 400), fill=CLEAR)
    md.ellipse((118, 96, 394, 414), fill=YEL); md.ellipse((190, 54, 480, 386), fill=CLEAR)
    d._image.alpha_composite(m)
    dot(d, 170, 250, 8); d.arc((145, 260, 195, 310), 20, 160, fill=OL, width=6); poly(d, star_pts(380, 150, 28, 12), YEL, 5)
def starsky(d):
    poly(d, star_pts(256, 266, 190, 84), YEL, 12); face(d, 256, 270, 1.1)
def hotair(d):
    ln(d, [(190, 310), (215, 380)], OL, 8); ln(d, [(322, 310), (297, 380)], OL, 8); rr(d, (205, 375, 307, 440), BRN, 10)
    ell(d, (110, 50, 402, 330), RED); poly(d, [(256, 55), (200, 190), (256, 330), (312, 190)], YEL, 6)
def plane(d):
    poly(d, [(60, 250), (450, 90), (330, 420), (250, 300)], WHT); poly(d, [(250, 300), (450, 90), (230, 330), (240, 400)], LGY, 8)
def bird(d):
    poly(d, [(150, 250), (60, 200), (70, 290), (160, 330)], TEAL); ell(d, (150, 180, 380, 380), BLU); ell(d, (320, 140, 430, 240), BLU)
    poly(d, [(425, 180), (475, 195), (425, 210)], ORG, 8); dot(d, 390, 180, 9); poly(d, [(210, 260), (260, 150), (320, 270)], TEAL, 8); ell(d, (200, 250, 330, 360), CRM, 6)
def rocket(d):
    poly(d, [(190, 330), (322, 330), (256, 450)], ORG, 8)
    poly(d, [(172, 250), (100, 360), (172, 330)], RED); poly(d, [(340, 250), (412, 360), (340, 330)], RED)
    poly(d, [(256, 40), (340, 140), (340, 330), (172, 330), (172, 140)], WHT); poly(d, [(256, 40), (340, 140), (172, 140)], RED); ell(d, (216, 170, 296, 250), SKY)
def comet(d):
    poly(d, [(60, 440), (320, 190), (200, 330)], SKY, 8); poly(d, [(70, 300), (320, 190), (120, 390)], PNK, 8)
    ell(d, (290, 130, 440, 280), YEL); poly(d, star_pts(365, 205, 40, 18), WHT, 4)
# ------------------------------------------------------------------ club (neon)
def nstar(d):
    p = star_pts(256, 266, 190, 80); poly(d, p, NEON, 12); q = star_pts(256, 266, 150, 62); d.line(q + [q[0]], fill=PNK, width=18, joint='curve')
def nheart(d):
    heart(d, 256, 250, 11, NEON, 12); q = heart_pts(256, 255, 8.5); d.line(q + [q[0]], fill=RED, width=18, joint='curve')
def bolt(d): poly(d, [(290, 40), (130, 280), (240, 280), (200, 470), (390, 210), (275, 210)], YEL)
def nnote(d):
    ell(d, (110, 330, 250, 420), NEON); ln(d, [(240, 370), (240, 110), (380, 160), (380, 230)], TEAL, 26); d.ellipse((120, 340, 240, 410), outline=TEAL, width=18)
def disco(d):
    ln(d, [(256, 110), (256, 50)], OL, 12); dot(d, 256, 50, 14)
    ell(d, (110, 110, 402, 402), LGY)
    for i in range(1, 6): d.arc((110 + i * 24, 110, 402 - i * 24, 402), 90, 270, fill=OL, width=4); d.arc((110 + i * 24, 110, 402 - i * 24, 402), 270, 450, fill=OL, width=4)
    for j in range(1, 6): ln(d, [(125, 110 + j * 49), (387, 110 + j * 49)], OL, 4)
    for x, y, c in [(190, 190, PNK), (310, 230, SKY), (230, 320, YEL), (320, 150, WHT)]: rc(d, (x - 20, y - 20, x + 20, y + 20), c, 4)
def narrow(d): poly(d, [(60, 200), (260, 200), (260, 110), (452, 256), (260, 402), (260, 312), (60, 312)], TEAL)
def smiley(d): ell(d, (90, 90, 422, 422), YEL); face(d, 256, 230, 1.8)
def crown(d):
    poly(d, [(90, 380), (80, 160), (180, 260), (256, 120), (332, 260), (432, 160), (422, 380)], YEL); rr(d, (90, 350, 422, 410), ORG, 10)
    for x, c in [(150, RED), (256, BLU), (362, GRN)]: ell(d, (x - 20, 355, x + 20, 395), c, 6)
def palm(d):
    ln(d, [(256, 440), (270, 300), (256, 200)], BRN, 36)
    for a in (-160, -120, -60, -20, 20):
        t = math.radians(a); poly(d, [(256, 200), (256 + 110 * math.cos(t), 200 + 110 * math.sin(t) - 60), (256 + 200 * math.cos(t), 200 + 200 * math.sin(t) * 0.3 + 40)], GRN, 8)
    dot(d, 245, 215, 16, BRN); dot(d, 272, 220, 16, BRN)
def ring(d):
    d.ellipse((90, 90, 422, 422), outline=OL, width=62); d.ellipse((100, 100, 412, 412), outline=PNK, width=42); d.ellipse((120, 120, 392, 392), outline=(255, 255, 255, 200), width=6)
# ------------------------------------------------------------------ theater
def comedy(d):
    poly(d, [(100, 130), (412, 130), (400, 300), (330, 410), (256, 440), (182, 410), (112, 300)], YEL); d.arc((170, 290, 342, 390), 10, 170, fill=OL, width=12)
    ell(d, (150, 210, 215, 250), DK); ell(d, (297, 210, 362, 250), DK); d.arc((130, 170, 230, 230), 200, 340, fill=OL, width=12); d.arc((282, 170, 382, 230), 200, 340, fill=OL, width=12)
def tragedy(d):
    poly(d, [(100, 130), (412, 130), (400, 300), (330, 410), (256, 440), (182, 410), (112, 300)], BLU); d.arc((170, 350, 342, 450), 190, 350, fill=OL, width=12)
    ell(d, (150, 210, 215, 250), DK); ell(d, (297, 210, 362, 250), DK); ln(d, [(140, 185), (215, 200)], OL, 10); ln(d, [(372, 185), (297, 200)], OL, 10)
def curtain(d):
    rc(d, (70, 70, 442, 130), DK); poly(d, [(70, 120), (250, 120), (230, 420), (100, 420)], RED); poly(d, [(442, 120), (262, 120), (282, 420), (412, 420)], RED)
    for x in (120, 160, 200): ln(d, [(x, 130), (x - 12, 410)], (180, 40, 70, 255), 8)
    for x in (392, 352, 312): ln(d, [(x, 130), (x + 12, 410)], (180, 40, 70, 255), 8)
    poly(d, star_pts(256, 330, 40, 18), YEL, 6)
def spot(d):
    poly(d, [(220, 150), (292, 150), (440, 450), (70, 450)], (255, 245, 160, 255), 0); rr(d, (170, 60, 342, 160), DK, 14); ell(d, (200, 130, 312, 175), YEL); rc(d, (236, 20, 276, 60), DK, 6)
def ticket(d):
    poly(d, [(60, 160), (452, 160), (452, 230), (430, 256), (452, 282), (452, 350), (60, 350), (60, 282), (82, 256), (60, 230)], ORG); ln(d, [(340, 165), (340, 345)], OL, 6)
    poly(d, star_pts(190, 255, 56, 24), YEL, 6); rr(d, (360, 200, 430, 310), YEL, 6)
def tophat(d):
    rr(d, (170, 80, 342, 340), DK, 16); rr(d, (80, 320, 432, 390), DK, 24); rc(d, (170, 270, 342, 320), RED, 8); shine(d, 200, 200, 10, 50)
def stagestar(d):
    ln(d, [(150, 450), (360, 450)], OL, 14); poly(d, star_pts(256, 260, 200, 90), YEL, 12); shine(d, 210, 220, 16, 16)
def clapper(d):
    rc(d, (80, 200, 432, 420), DK); poly(d, [(70, 120), (420, 70), (440, 150), (90, 200)], WHT)
    for i in range(5): poly(d, [(100 + i * 70, 190), (150 + i * 70, 180), (180 + i * 70, 105), (130 + i * 70, 112)], DK, 4)
    rc(d, (80, 200, 432, 245), WHT)
    for i in range(5): poly(d, [(80 + i * 72, 245), (120 + i * 72, 245), (150 + i * 72, 200), (110 + i * 72, 200)], DK, 4)
    ln(d, [(120, 300), (390, 300)], LGY, 8); ln(d, [(120, 350), (330, 350)], LGY, 8)
def wand(d):
    ln(d, [(110, 420), (350, 180)], OL, 52); ln(d, [(110, 420), (350, 180)], DK, 34); ln(d, [(300, 230), (350, 180)], WHT, 34)
    poly(d, star_pts(390, 140, 80, 34), YEL, 8); poly(d, star_pts(150, 140, 30, 12), PNK, 6); poly(d, star_pts(420, 330, 24, 10), TEAL, 5)
def rose(d):
    ln(d, [(256, 250), (250, 440)], GRN, 22); poly(d, [(250, 360), (330, 330), (300, 390)], GRN, 8)
    ell(d, (160, 90, 352, 280), RED); d.arc((195, 125, 320, 250), 20, 330, fill=OL, width=10); d.arc((220, 150, 295, 225), 200, 500, fill=OL, width=8); shine(d, 200, 140, 10, 24)
# ------------------------------------------------------------------ arena (lights)
def beam(d):
    poly(d, [(256, 80), (130, 450), (382, 450)], (255, 245, 150, 255), 0); ell(d, (200, 40, 312, 130), YEL); rc(d, (226, 120, 286, 160), DK)
def flood(d):
    rc(d, (240, 190, 272, 440), GRY); rr(d, (110, 70, 402, 200), DK, 14)
    for i in range(3):
        for j in range(2): ell(d, (135 + i * 90, 85 + j * 55, 195 + i * 90, 135 + j * 55), YEL, 6)
    rr(d, (170, 430, 342, 460), DK, 8)
def flare(d): poly(d, star_pts(256, 256, 200, 50, 8, -90), YEL, 10); ell(d, (186, 186, 326, 326), WHT, 8)
def screen(d):
    rc(d, (230, 360, 282, 420), GRY); rr(d, (170, 410, 342, 450), DK, 10); rr(d, (60, 100, 452, 360), DK, 18); rr(d, (85, 125, 427, 335), SKY, 8); poly(d, [(210, 170, 210, 290)[0:2], (210, 290), (320, 230)], WHT, 6)
def foam(d):
    ln(d, [(230, 340), (260, 160)], OL, 62); ln(d, [(280, 330), (370, 220)], OL, 54); rr(d, (130, 330, 330, 430), RED, 20)
    ln(d, [(230, 340), (260, 160)], RED, 44); ln(d, [(280, 330), (370, 220)], RED, 36); ell(d, (225, 90, 295, 180), RED)
def megaphone(d):
    poly(d, [(100, 200), (110, 330), (330, 440), (400, 80)], RED); ell(d, (320, 60, 430, 460), ORG); rr(d, (80, 200, 200, 320), DK, 14); rr(d, (120, 320, 180, 410), DK, 10)
def banner(d):
    rc(d, (230, 50, 250, 440), DK, 0); poly(d, [(250, 80), (440, 80), (410, 160), (440, 240), (250, 240)], TEAL); poly(d, star_pts(335, 160, 44, 20), YEL, 6)
def flash(d):
    rr(d, (90, 200, 422, 400), DK, 28); ell(d, (180, 230, 340, 390), GRY); ell(d, (205, 255, 315, 365), SKY); rc(d, (130, 160, 220, 205), RED, 6)
    poly(d, star_pts(380, 150, 70, 22, 8), YEL, 8)
def confetti(d):
    poly(d, [(110, 440), (210, 250), (280, 330)], ORG)
    cols = [RED, YEL, BLU, GRN, PNK, TEAL]
    for i in range(14):
        a = math.radians(-70 + i * 14); r = 130 + (i * 37) % 110
        x, y = 240 + r * math.cos(a) * 0.9, 300 + r * math.sin(a); rr(d, (x - 14, y - 8, x + 14, y + 8), cols[i % 6], 3, 5)
def score(d):
    rc(d, (120, 380, 150, 440), GRY); rc(d, (362, 380, 392, 440), GRY); rr(d, (60, 110, 452, 350), DK, 16); rr(d, (80, 130, 432, 330), NAV, 8)
    for x in (150, 340): rr(d, (x - 40, 170, x + 40, 290), (0, 0, 0, 255), 6)
    ln(d, [(135, 230), (165, 230)], YEL, 14); ln(d, [(325, 200), (355, 200), (355, 260), (325, 260)], RED, 14)
# ------------------------------------------------------------------ festival
def bunting(d):
    d.arc((40, 40, 472, 400), 20, 160, fill=OL, width=10)
    cols = [RED, YEL, BLU, GRN, PNK, ORG]
    for i in range(6):
        t = math.radians(30 + i * 24); x = 256 + 216 * math.cos(t); y = 220 + 180 * math.sin(t)
        poly(d, [(x - 30, y - 4), (x + 30, y - 4), (x, y + 80)], cols[i], 8)
def flag(d):
    ln(d, [(150, 60), (150, 450)], OL, 28); ln(d, [(150, 60), (150, 450)], BRN, 14); dot(d, 150, 55, 18, YEL)
    poly(d, [(165, 80), (440, 140), (165, 280)], TEAL); poly(d, star_pts(250, 190, 34, 14), WHT, 5)
def ferris(d):
    poly(d, [(256, 226), (190, 440), (322, 440)], CLEAR, 10)
    ell(d, (90, 60, 422, 392), CLEAR, 12); ell(d, (180, 150, 332, 302), CLEAR, 10)
    for i in range(8):
        t = math.radians(i * 45); ln(d, [(256, 226), (256 + 166 * math.cos(t), 226 + 166 * math.sin(t))], OL, 6)
    for i in range(8):
        t = math.radians(i * 45); x, y = 256 + 166 * math.cos(t), 226 + 166 * math.sin(t); rr(d, (x - 22, y - 16, x + 22, y + 22), [RED, YEL, BLU, PNK][i % 4], 8, 6)
    dot(d, 256, 226, 14, YEL)
def balloons(d):
    for x, y, c in [(180, 170, RED), (260, 130, YEL), (340, 180, BLU)]: ln(d, [(x, y + 96), (256, 440)], OL, 5)
    for x, y, c in [(180, 170, RED), (260, 130, YEL), (340, 180, BLU)]:
        ell(d, (x - 62, y - 76, x + 62, y + 76), c); poly(d, [(x - 12, y + 74), (x + 12, y + 74), (x, y + 96)], c, 6); shine(d, x - 25, y - 30, 8, 22)
def popcorn(d):
    for x, y, r in [(180, 160, 52), (250, 120, 56), (330, 150, 52), (220, 200, 50), (300, 210, 50)]: ell(d, (x - r, y - r, x + r, y + r), CRM)
    poly(d, [(120, 230), (392, 230), (352, 440), (160, 440)], WHT)
    for x in (170, 250, 330): poly(d, [(x - 30, 232), (x + 30, 232), (x + 24, 438), (x - 24, 438)], RED, 4)
def lantern(d):
    ln(d, [(256, 40), (256, 100)], OL, 8); rr(d, (200, 90, 312, 120), DK, 8); ell(d, (130, 110, 382, 400), RED); ln(d, [(256, 118), (256, 392)], (180, 40, 70, 255), 8)
    d.arc((170, 110, 342, 400), 90, 270, fill=(180, 40, 70, 255), width=6); d.arc((170, 110, 342, 400), -90, 90, fill=(180, 40, 70, 255), width=6); rr(d, (210, 390, 302, 420), DK, 8)
    for x in (230, 256, 282): ln(d, [(x, 420), (x, 470)], YEL, 8)
def tent(d):
    rc(d, (250, 30, 262, 70), BRN, 0); poly(d, [(262, 30), (310, 45), (262, 60)], YEL, 5)
    rc(d, (90, 240, 422, 410), CRM); poly(d, [(256, 60), (440, 240), (70, 240)], RED); poly(d, [(256, 60), (330, 240), (182, 240)], WHT, 6); poly(d, [(256, 270), (310, 410), (200, 410)], DK)
def pinwheel(d):
    ln(d, [(256, 256), (256, 450)], OL, 26); ln(d, [(256, 256), (256, 450)], BRN, 12)
    cols = [RED, YEL, BLU, GRN]
    for i, c in enumerate(cols):
        t = math.radians(i * 90); p1 = (256 + 170 * math.cos(t), 256 + 170 * math.sin(t)); p2 = (256 + 136 * math.cos(t + math.radians(45)), 256 + 136 * math.sin(t + math.radians(45)))
        poly(d, [(256, 256), p1, p2], c, 8)
    dot(d, 256, 256, 18, WHT); ell(d, (238, 238, 274, 274), WHT, 6)
def stub(d):
    poly(d, [(80, 170), (432, 170), (432, 340), (80, 340)], YEL); ln(d, [(330, 175), (330, 335)], OL, 6)
    for y in (200, 255, 310): dot(d, 330, y, 6, WHT)
    poly(d, star_pts(190, 255, 56, 24), RED, 6); rr(d, (350, 200, 410, 310), ORG, 6)
def candy(d):
    ln(d, [(256, 330), (256, 450)], OL, 22); ln(d, [(256, 330), (256, 450)], WHT, 10)
    for x, y, r, c in [(200, 220, 70, PNK), (256, 150, 90, C('ffc2e0')), (320, 220, 70, SKY), (256, 250, 80, PNK)]: ell(d, (x - r, y - r, x + r, y + r), c)
    d.arc((190, 90, 322, 220), 180, 360, fill=WHT, width=10); d.arc((200, 160, 312, 270), 0, 180, fill=WHT, width=10)

DESIGNS = {
    'town': ['house', 'tree', 'lamp', 'bench', 'bike', 'mailbox', 'bus', 'kite', 'fountain', 'bone'],
    'coffee': ['cup', 'heartmug', 'croissant', 'bean', 'teapot', 'cupcake', 'cookie', 'donut', 'milk', 'kettle'],
    'records': ['vinyl', 'sleeve', 'turntable', 'cassette', 'headphones', 'notes', 'radio', 'mic', 'horn', 'goldrecord'],
    'rec': ['soccer', 'basketball', 'baseball', 'racket', 'trophy', 'whistle', 'sneaker', 'medal', 'football', 'skate'],
    'rooftop': ['sun', 'cloud', 'rainbow', 'moon', 'starsky', 'hotair', 'plane', 'bird', 'rocket', 'comet'],
    'club': ['nstar', 'nheart', 'bolt', 'nnote', 'disco', 'narrow', 'smiley', 'crown', 'palm', 'ring'],
    'theater': ['comedy', 'tragedy', 'curtain', 'spot', 'ticket', 'tophat', 'stagestar', 'clapper', 'wand', 'rose'],
    'arena': ['beam', 'flood', 'flare', 'screen', 'foam', 'megaphone', 'banner', 'flash', 'confetti', 'score'],
    'festival': ['bunting', 'flag', 'ferris', 'balloons', 'popcorn', 'lantern', 'tent', 'pinwheel', 'stub', 'candy'],
}

def draw_design(name):
    img = Image.new('RGBA', (S, S), CLEAR); d = ImageDraw.Draw(img); d._image = img
    globals()[name](d)
    return img

def sticker(art, out=104):
    pad = 44
    a = art.resize((S - 2 * pad, S - 2 * pad), Image.LANCZOS)
    full = Image.new('RGBA', (S, S), CLEAR); full.paste(a, (pad, pad), a)
    alpha = full.split()[3].point(lambda v: 255 if v > 20 else 0)
    def grow(mask, r):
        m = mask
        for _ in range(r // 2): m = m.filter(ImageFilter.MaxFilter(5))
        return m
    border = grow(alpha, 18)
    edge = grow(alpha, 24)
    shadow = edge.filter(ImageFilter.GaussianBlur(6)).point(lambda v: int(v * 0.35))
    res = Image.new('RGBA', (S, S), CLEAR)
    sh = Image.new('RGBA', (S, S), (20, 10, 30, 0)); sh.putalpha(shadow)
    res.alpha_composite(sh, (0, 8))
    ed = Image.new('RGBA', (S, S), OL); ed.putalpha(edge); res.alpha_composite(ed)
    bd = Image.new('RGBA', (S, S), W); bd.putalpha(border); res.alpha_composite(bd)
    res.alpha_composite(full)
    return res.resize((out, out), Image.LANCZOS)

def recolor(img, shift):
    out = img.copy(); px = img.load(); po = out.load(); w, h = img.size
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a == 0: continue
            hh, ss, vv = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if ss < 0.15 or vv < 0.3: continue
            r2, g2, b2 = colorsys.hsv_to_rgb((hh + shift) % 1.0, ss, vv)
            po[x, y] = (int(r2 * 255), int(g2 * 255), int(b2 * 255), a)
    return out

def main():
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    variant = '--variant' in sys.argv
    sheet = sys.argv[sys.argv.index('--sheet') + 1] if '--sheet' in sys.argv else None
    tiles = []
    for theme, names in DESIGNS.items():
        for n in names:
            st = sticker(draw_design(n))
            st.save(os.path.join(out, 'stk125_%s_%s.png' % (theme, n)), optimize=True)
            if variant: recolor(st, 0.5).save(os.path.join(out, 'stk125_%s_%s_b.png' % (theme, n)), optimize=True)
            tiles.append(st)
    if sheet:
        cols = 10; rows = (len(tiles) + cols - 1) // cols
        sh = Image.new('RGBA', (cols * 104, rows * 104), (214, 230, 214, 255))
        for i, t in enumerate(tiles): sh.alpha_composite(t, ((i % cols) * 104, (i // cols) * 104))
        sh.save(sheet)

if __name__ == '__main__': main()
