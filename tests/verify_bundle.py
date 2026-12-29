import base64, json, re, zipfile
from pathlib import Path

dist = Path(__file__).resolve().parents[1] / 'dist'
with zipfile.ZipFile(dist / 'plugin.zip') as z:
    assert z.testzip() is None
    manifest = json.loads(z.read('plugin.json'))
    source_manifest = json.loads((dist.parent / 'plugin' / 'plugin.json').read_text(encoding='utf-8'))
    assert manifest['version'] == source_manifest['version']
    assert manifest['name']['en'] == 'Starwish Note' and manifest['name']['zh'] == '\u661f\u613f\u4fbf\u7b7e'
    assert re.sub(r' +','-',manifest['name']['en'].strip().lower()) == 'starwish-note'
    assert 'fill-rule="evenodd"' in z.read('icon.svg').decode('utf8')
    zh = z.read('README.md').decode('utf8')
    en = z.read('README.en.md').decode('utf8')
    assert '额外安装 EXE 桌面助手' in zh.splitlines()[2]
    assert 'additional EXE desktop companion' in en.splitlines()[2]
    assert f"V{manifest['version']}" in zh and f"V{manifest['version']}" in en
    assert manifest['description'] == source_manifest['description']
    assert manifest['permissions'] == ['notify'], 'Download link does not require internet or extra permissions'
    assert len(manifest['description']['zh']) <= 40 and len(manifest['description']['en']) <= 120
    assert 1 <= len(manifest['screenshots']) <= 5
    for shot in manifest['screenshots']:
        data = z.read(shot)
        assert data[:4] == b'RIFF' and data[8:12] == b'WEBP' and len(data) <= 1024 * 1024
    allowed_zh = {'怎么用','设置','权限','常见问题'}
    allowed_en = {'How to use','Settings','Permissions','FAQ'}
    for doc, allowed, required in [(zh,allowed_zh,{'怎么用','权限'}),(en,allowed_en,{'How to use','Permissions'})]:
        headings = {h.strip() for h in re.findall(r'^## (.+)$',doc,re.M)}
        assert required <= headings <= allowed
    html = z.read('main.html').decode('utf8')
    assert '#202D59' in html and '#3F2D65' in html and 'StarwishNoteSetup.exe' in html
    assert 'starwish-grid' in html and 'starwish-block:' in html and '归档便签' in html
    assert 'trash-view' in html and 'batch-purge' in html and 'sort-mode' in html and 'tag-filter' in html
    assert 'data-compact="true"' in html and 'minmax(0,1fr)' in html
    nav = re.search(r'<nav id="home-nav".*?</nav>',html,re.S).group(0)
    assert re.findall(r'<button id="([^"]+)"',nav)==['active-view','archive-view','trash-view','manage-toggle']
    assert '<h1>星愿便签</h1>' not in html
    assert re.search(r'#home-nav\{[^}]*flex-wrap:nowrap',html)
    assert re.search(r'#home-nav>button\{[^}]*white-space:nowrap',html)
    assert '<section id="windows-setup-panel" class="installer-panel" hidden>' in html
    assert 'navRow.append(toggle)' in html and 'margin-left:auto' in html
    assert re.search(r'<div class="search-row"><input id="search".*?<button id="new"',html,re.S)
    assert 'id="note-tag-create"' in html and "['__new__','＋ 新建标签']" in html
    assert 'current.tag_id=t.id;changed();closeNoteTagForm()' in html
    assert 'https://github.com/zgxyms/nexttodo-starwish-note/releases/latest' in html
    assert 'button.onclick=()=>nt.ui.openUrl(RELEASE_URL)' in html
    assert '下载 Windows 助手' in html
    assert 'https://github.com/zgxyms/nexttodo-starwish-note/releases/latest' in zh and 'https://github.com/zgxyms/nexttodo-starwish-note/releases/latest' in en
    assert '整个待办' in zh and 'entire to-do data' in en
    expected = {'plugin.json','icon.svg','README.md','README.en.md','main.html','background.html',*manifest['screenshots']}
    assert set(z.namelist()) == expected, 'Unexpected plugin package entry'
    for name in z.namelist():
        data = z.read(name)
        assert not data.startswith(b'MZ'), f'Executable in {name}'
        assert b'SETUP_BASE64' not in data and b'INSTALLER_PAYLOAD' not in data
        # PE payloads encoded in a script must also be rejected (not just .exe entries).
        if name.endswith(('.html','.json','.svg','.md','.js')):
            for candidate in re.finditer(rb'(?<![A-Za-z0-9+/])[A-Za-z0-9+/]{128,}={0,2}', data):
                assert not base64.b64decode(candidate.group()[:4]).startswith(b'MZ'), f'Embedded PE in {name}'
    assert sum(f.file_size for f in z.infolist()) < 20_000_000
    assert 'SETUP_BASE64' not in z.read('background.html').decode('utf8')
print('PASS: ZIP integrity, no executable or embedded PE payload, Release link, unchanged permissions, manifest, size limit')
