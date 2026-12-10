"""Raster lettering for the six fictional hotels on the boulevard (macOS fonts)."""
from pathlib import Path
from math import sin, cos, pi
from PIL import Image, ImageDraw, ImageFont, ImageFilter

root=Path(__file__).resolve().parents[2]
fonts=Path('/System/Library/Fonts/Supplemental')
atlas=Image.new('RGBA',(1024,768))
hotels=[('Oasis','PALM CLUB','Brush Script.ttf','#ff70b1'),('LUNA','HOTEL','Futura.ttc','#67f3f1'),
        ('ROYAL','GRAND HOTEL','Bodoni 72.ttc','#ffd587'),('Mirage','NIGHT CLUB','Brush Script.ttf','#c0acff'),
        ('COMET','MOTOR HOTEL','Arial Narrow Bold Italic.ttf','#ff88cf'),('PARADISE','HOTEL & SPA','Copperplate.ttc','#79f3cd')]
for i,(hotel,subtitle,face,ink) in enumerate(hotels):
    sign=Image.new('RGBA',(512,256))
    d=ImageDraw.Draw(sign)
    shell='#241931'
    if i%3==0:
        d.rounded_rectangle((15,40,497,220),radius=77,fill=shell,outline=ink,width=6)
        d.rounded_rectangle((25,49,487,211),radius=67,outline=ink,width=2)
    elif i%3==1:
        for inset,color in [(0,ink),(6,shell),(13,ink),(16,shell)]:
            d.polygon([(16+inset,78+inset),(254,14+inset),(495-inset,78+inset),(475-inset,192-inset),(254,238-inset),(36+inset,192-inset)],fill=color)
    else:
        d.polygon([(18,70),(103,70),(103,55),(157,55),(157,36),(355,36),(355,55),(409,55),(409,70),(494,70),(494,208),(18,208)],fill=shell,outline=ink,width=6)
        for side in [-1,1]:
            for r in range(3):
                x=256+side*(91+r*54)
                d.line((x,54+r*13,x,81),fill=ink,width=3)
    font=ImageFont.truetype(str(fonts/face),125)
    while d.textlength(hotel,font=font)>427:
        font=ImageFont.truetype(str(fonts/face),font.size-1)
    d.text((256,119),hotel,font=font,fill='#fff3dd',anchor='mm',stroke_width=1,stroke_fill=ink)
    sub=ImageFont.truetype(str(fonts/'Arial Bold.ttf'),16)
    d.text((256,180),'  '.join(subtitle),font=sub,fill=ink,anchor='mm')
    for x in range(132,382,22):
        d.ellipse((x-2,195,x+2,199),fill='#fff7c9')
    glow=sign.filter(ImageFilter.GaussianBlur(6))
    glow.alpha_composite(sign)
    atlas.alpha_composite(glow,((i%2)*512,(i//2)*256))
atlas.save(root/'Game/Assets/Trilha/Resources/Neon/Marquees.png')
