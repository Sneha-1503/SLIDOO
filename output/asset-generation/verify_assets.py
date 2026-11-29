from pathlib import Path
from PIL import Image
import json

ROOT = Path(__file__).resolve().parents[2]
spec = json.loads((ROOT / 'output/asset-generation/prompts.json').read_text(encoding='utf-8'))
spec['jobs'] += json.loads((ROOT / 'output/asset-generation/extra-prompts.json').read_text(encoding='utf-8'))
report = []
for job in spec['jobs']:
    p = ROOT / 'Assets/UI/Sprites/Generated' / job['category'] / (job['name'] + '.png')
    row = {'asset': str(p.relative_to(ROOT)), 'exists': p.exists()}
    if p.exists():
        with Image.open(p) as im:
            im.load()
            row.update(size=list(im.size), mode=im.mode)
            if 'A' in im.getbands():
                a = im.getchannel('A')
                hist = a.histogram()
                row['transparent_fraction'] = round(hist[0] / (im.width * im.height), 4)
                row['corner_alpha'] = [a.getpixel(pt) for pt in [(0,0),(im.width-1,0),(0,im.height-1),(im.width-1,im.height-1)]]
                row['center_alpha'] = a.getpixel((im.width//2,im.height//2))
                row['edge_alpha_max'] = max(a.crop(box).getextrema()[1] for box in [(0,0,im.width,1),(0,im.height-1,im.width,im.height),(0,0,1,im.height),(im.width-1,0,im.width,im.height)])
                # Keep raw measurements; ignore near-invisible alpha quantization of 1-4/255.
                row['review_background'] = job['transparent'] and (max(row['corner_alpha']) > 4 or row['transparent_fraction'] < 0.05)
            else:
                row['review_background'] = job['transparent']
    report.append(row)
out = ROOT / 'output/asset-generation/validation.json'
out.write_text(json.dumps(report, indent=2), encoding='utf-8')
print(json.dumps({'expected': len(report), 'saved': sum(r['exists'] for r in report), 'review': [r for r in report if r.get('review_background')], 'missing': [r['asset'] for r in report if not r['exists']]}, indent=2))
