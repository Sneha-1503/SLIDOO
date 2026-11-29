from pathlib import Path
import re
import uuid

ROOT = Path(__file__).resolve().parents[2]
folder = ROOT / 'Assets/UI/Sprites/Generated'
template = (ROOT / 'Assets/UI/Sprites/LevelSelect/icon_star.png.meta').read_text()
template = re.sub(r'  internalIDToNameTable:.*?  externalObjects:', '  internalIDToNameTable: []\n  externalObjects:', template, flags=re.S)
template = re.sub(r'  spriteSheet:.*?  mipmapLimitGroupName:', '''  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    physicsShape: []
    bones: []
    spriteID: SPRITE_ID
    internalID: 0
    vertices: []
    indices:
    edges: []
    weights: []
    secondaryTextures: []
    nameFileIdTable: {}
  mipmapLimitGroupName:''', template, flags=re.S)
template = template.replace('  spriteMode: 2', '  spriteMode: 1').replace('  spriteMeshType: 1', '  spriteMeshType: 0')
template = template.replace('  spriteGenerateFallbackPhysicsShape: 1', '  spriteGenerateFallbackPhysicsShape: 0')
template = template.replace('    textureFormat: 50', '    textureFormat: -1').replace('    overridden: 1', '    overridden: 0')
count = 0
for p in folder.rglob('*.png'):
    meta = p.with_suffix('.png.meta')
    old = meta.read_text() if meta.exists() else ''
    found = re.search(r'^guid: (\w+)', old, re.M)
    guid = found.group(1) if found else uuid.uuid4().hex
    content = re.sub(r'^guid: \w+', 'guid: ' + guid, template, flags=re.M)
    content = content.replace('SPRITE_ID', uuid.uuid5(uuid.NAMESPACE_URL, str(p)).hex)
    meta.write_text(content, encoding='utf-8')
    count += 1
for p in [folder, *[p for p in folder.rglob('*') if p.is_dir()]]:
    meta = Path(str(p) + '.meta')
    if not meta.exists():
        meta.write_text('fileFormatVersion: 2\nguid: ' + uuid.uuid4().hex + '\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n', encoding='utf-8')
print(f'Configured {count} single-sprite imports; bilinear, clamp, no mipmaps, full-rect mesh, alpha preserved.')
