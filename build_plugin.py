"""Bundle local scripts into self-contained NextTodo pages, with no network dependencies."""
from pathlib import Path
import json, zipfile

root = Path(__file__).resolve().parent
plugin = root / 'plugin'
dist = root / 'dist'
dist.mkdir(exist_ok=True)
read = lambda name: (plugin / 'src' / name).read_text(encoding='utf-8')
model = read('model-v5.js')
installer = read('installer.js')
html = read('page-v5.html').replace('/*STYLE*/', read('styles.css') + '\n' + read('styles-v5.css') + '\n.installer-panel{border:1px solid var(--nt-outline-variant);border-radius:var(--nt-radius,12px);padding:12px;margin:0 0 16px}.installer-panel p{font-size:.9rem;color:var(--nt-text-variant);line-height:1.5}').replace('/*MODEL*/', model).replace('/*UI*/', read('ui-v5.js')+'\n'+installer)
background = '<!doctype html><html><meta charset="utf-8"><script>' + model + '</script><script>' + read('background-v5.js') + '</script></html>'
manifest = json.loads((plugin / 'plugin.json').read_text(encoding='utf-8'))
assert manifest['api'] == '1.8' and manifest['background'] == 'background.html'
with zipfile.ZipFile(dist / 'plugin.zip', 'w', compression=zipfile.ZIP_DEFLATED) as z:
    for name in ('plugin.json','icon.svg','README.md','README.en.md'):
        z.write(plugin / name, name)
    for name in manifest.get('screenshots', []):
        z.write(plugin / name, name)
    z.writestr('main.html', html)
    z.writestr('background.html', background)
with zipfile.ZipFile(dist / 'plugin.zip') as z:
    assert z.testzip() is None
    assert len(z.namelist()) == 6 + len(manifest.get('screenshots', []))
    assert len(z.read('main.html')) < 20 * 1024 * 1024
print(f'Built {dist / "plugin.zip"} ({(dist / "plugin.zip").stat().st_size:,} bytes)')
