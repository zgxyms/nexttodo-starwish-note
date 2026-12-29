/* The optional companion is published separately as a GitHub Release asset. */
(function(root){
  'use strict';
  const RELEASE_URL = 'https://github.com/zgxyms/nexttodo-starwish-note/releases/latest';
  function onWindows(nav){
    const ua=String(nav.userAgent||'');
    if(/Android|iPhone|iPad|iPod|HarmonyOS/i.test(ua))return false;
    return /Windows|Win32|Win64/i.test(String(nav.userAgentData?.platform||nav.platform||'')+' '+ua);
  }
  function mount(doc,nav,nt){
    if(!onWindows(nav)||!nt.ui||typeof nt.ui.openUrl!=='function')return;
    const navRow=doc.getElementById('home-nav'), box=doc.getElementById('windows-setup-panel');
    if(!navRow||!box)return;
    const toggle=doc.createElement('button');toggle.id='windows-setup-toggle';toggle.type='button';toggle.className='windows-setup-toggle';toggle.textContent='启用 Windows';toggle.setAttribute('aria-label','启用 Windows 星愿便签');toggle.setAttribute('aria-controls','windows-setup-panel');toggle.setAttribute('aria-expanded','false');
    box.hidden=true;navRow.append(toggle);
    toggle.onclick=()=>{box.hidden=!box.hidden;toggle.setAttribute('aria-expanded',String(!box.hidden));};
    const p=doc.createElement('p');p.textContent='Windows 桌面助手是单独安装的程序。请前往 GitHub Release 下载 StarwishNoteSetup.exe，运行后可自定义安装目录和开机启动选项。仅在 NextTodo 内使用便签或使用手机，无需安装。';box.append(p);
    const button=doc.createElement('button');button.type='button';button.textContent='下载 Windows 助手';button.className='primary';box.append(button);
    button.onclick=()=>nt.ui.openUrl(RELEASE_URL);
  }
  const api={onWindows,mount};
  if(typeof module!=='undefined'&&module.exports)module.exports=api;
  else if(typeof document!=='undefined')mount(document,navigator,nt);
})(globalThis);
