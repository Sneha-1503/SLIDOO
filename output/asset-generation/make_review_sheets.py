"""Build review-only contact sheets; source PNGs remain unchanged."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import math

ROOT = Path(__file__).resolve().parents[2]
files = sorted((ROOT / 'Assets/UI/Sprites/Generated').rglob('*.png'))
out = ROOT / 'output/asset-generation/review'
out.mkdir(exist_ok=True)
font = ImageFont.truetype('C:/Windows/Fonts/arial.ttf', 16)
for page in range(math.ceil(len(files)/16)):
    sheet = Image.new('RGB', (1200, 1320), '#e6e4d9')
    draw = ImageDraw.Draw(sheet)
    for i,p in enumerate(files[page*16:(page+1)*16]):
        x,y = (i%4)*300,(i//4)*330
        draw.rectangle((x+8,y+8,x+292,y+292), fill='#87999c')
        im = Image.open(p).convert('RGBA')
        im.thumbnail((274,274))
        sheet.paste(im,(x+150-im.width//2,y+150-im.height//2),im)
        draw.text((x+10,y+300),p.parent.name+'/'+p.stem,fill='#28231e',font=font)
    dest=out/f'sheet-{page+1:02}.jpg'
    sheet.save(dest,quality=90)
    print(dest)
