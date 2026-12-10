"""Bake Portuguese trail signs and reusable speed digits into the Unity scenery atlas."""
from pathlib import Path
from math import hypot
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
TILE = 256
INK, IVORY, AMBER = '#1D302D', '#FFF1CC', '#FFBE47'
FONT = '/System/Library/Fonts/Supplemental/DIN Alternate Bold.ttf'
atlas = Image.new('RGB', (8 * TILE, 4 * TILE), IVORY)


def label(draw, x, y, text, size, color=INK):
    font = ImageFont.truetype(FONT, size)
    left, top, right, bottom = draw.textbbox((0, 0), text, font=font)
    draw.text((x - (left + right) / 2, y - (top + bottom) / 2), text, font=font, fill=color)


def arrow(draw, points, width):
    draw.line(points, fill=INK, width=width, joint='curve')
    (x, y), (xx, yy) = points[-2:]
    length = hypot(xx-x, yy-y)
    dx, dy = (xx-x)/length, (yy-y)/length
    tip = xx + dx*width*.5, yy + dy*width*.5
    bx, by = xx-dx*width*1.12, yy-dy*width*1.12
    draw.polygon([tip, (bx-dy*width, by+dx*width), (bx+dy*width, by-dx*width)], fill=INK)


def tile(index):
    image = Image.new('RGB', (TILE, TILE), IVORY)
    d = ImageDraw.Draw(image)
    if 16 <= index < 26:
        label(d, 128, 128, str(index-16), 244)
        return image

    d.rounded_rectangle((2, 2, 253, 253), radius=16, fill=INK)
    d.rounded_rectangle((8, 8, 247, 247), radius=11, fill=IVORY)
    d.rounded_rectangle((8, 8, 247, 71), radius=11, fill=AMBER)
    d.rectangle((8, 53, 247, 71), fill=AMBER)
    d.rectangle((8, 70, 247, 74), fill=INK)
    if index < 3:
        label(d, 151, 39, 'RAMPA' if index == 0 else 'CURVA', 43)
        if index == 0:
            d.polygon([(17,57),(50,57),(50,37)],fill=INK)
            arrow(d,[(22,47),(39,37),(60,15)],7)
        else:
            turn = -1 if index == 1 else 1
            arrow(d, [(39-turn*11,59),(39-turn*11,43),(39-turn*5,31),(39+turn*19,31)],8)
        label(d,128,102,'MÍNIMA' if index == 0 else 'MÁXIMA',34)
        label(d,128,222,'km/h',37)
        return image

    title = ('DESVIO' if index < 6 else 'SUBIDA' if index < 9 else 'DESVIO EM S'
             if index < 13 else ['TRONCO','PASSARELA','ANIMAIS'][index-13])
    label(d,128,39,title,41 if len(title)<7 else 34)
    if index < 13:
        lanes = [63,128,193]
        for x in (95,161):
            for y in (97,132,167,202):
                d.line([(x,y),(x,y+14)],fill='#AFAB90',width=4)
        if index < 9:
            lane = lanes[(index-3)%3]
            route = [(128,207),(128,191),(lane,154),(lane,100)]
        else:
            a,b = [(0,1),(2,1),(1,0),(1,2)][index-9]
            route = [(lanes[a],215),(lanes[a],184),(lanes[b],140),(lanes[b],99)]
        arrow(d,route,16)
    elif index == 13:
        d.rounded_rectangle((77,179,177,209),radius=14,fill=INK)
        arrow(d,[(48,166),(73,138),(107,112),(129,106),(151,112),(179,132),(204,163)],13)
    elif index == 14:
        d.rectangle((46,106,210,121),fill=INK)
        d.rectangle((49,121,62,207),fill=INK)
        d.rectangle((194,121,207,207),fill=INK)
        arrow(d,[(128,133),(128,196)],15)
    else:
        d.ellipse((96,155,160,205),fill=INK)
        for x,y in [(77,136),(108,118),(143,117),(176,137)]:
            d.ellipse((x-11,y-16,x+11,y+16),fill=INK)
    return image


for index in range(26):
    atlas.paste(tile(index), ((index % 8)*TILE,(index // 8)*TILE))
atlas.save(ROOT/'Game/Assets/Trilha/Resources/TrailSigns.png', optimize=True)
