/* The setup program is shipped in the plugin itself. Only the user's click can save it. */
(function(root){
  'use strict';
  const SETUP_BASE64 = /*INSTALLER_PAYLOAD*/ null;
  const SETUP_NAME = 'StarwishNoteSetup.exe';
  function onWindows(nav){
    const ua=String(nav.userAgent||'');
    if(/Android|iPhone|iPad|iPod|HarmonyOS/i.test(ua))return false;
    return /Windows|Win32|Win64/i.test(String(nav.userAgentData?.platform||nav.platform||'')+' '+ua);
  }
  function setupFile(){
    if(!SETUP_BASE64)throw new Error('Installer payload is missing.');
    const bytes=Uint8Array.from(atob(SETUP_BASE64),c=>c.charCodeAt(0));
    return new Blob([bytes],{type:'application/octet-stream'});
  }
  async function exportInstaller(nt){
    // Do not await anything before invoking the official, user-activated file picker.
    return nt.files.save(setupFile(),SETUP_NAME);
  }
  function mount(doc,nav,nt){
    if(!onWindows(nav)||!nt.files||typeof nt.files.save!=='function')return;
    const navRow=doc.getElementById('home-nav'), box=doc.getElementById('windows-setup-panel');
    if(!navRow||!box)return;
    const toggle=doc.createElement('button');toggle.id='windows-setup-toggle';toggle.type='button';toggle.className='windows-setup-toggle';toggle.textContent='启用 Windows';toggle.setAttribute('aria-label','启用 Windows 星愿便签');toggle.setAttribute('aria-controls','windows-setup-panel');toggle.setAttribute('aria-expanded','false');
    box.hidden=true;navRow.append(toggle);
    toggle.onclick=()=>{box.hidden=!box.hidden;toggle.setAttribute('aria-expanded',String(!box.hidden));};
    const p=doc.createElement('p');p.textContent='安装向导已随插件提供，无需另外下载。首次保存并打开安装向导，可自定义安装目录和开机启动选项。手机不需要安装。';box.append(p);
    const button=doc.createElement('button');button.type='button';button.textContent='保存 Windows 安装向导';button.className='primary';box.append(button);
    const note=doc.createElement('p');note.className='installer-status';note.setAttribute('role','status');box.append(note);
    button.onclick=async()=>{button.disabled=true;note.textContent='请选择保存位置…';try{await exportInstaller(nt);note.textContent='若已保存，请打开 StarwishNoteSetup.exe 并完成安装。安装向导可以选择实际程序目录。';}catch(e){note.textContent='无法保存安装向导：'+(e.message||String(e));}finally{button.disabled=false;}};
  }
  const api={onWindows,setupFile,exportInstaller,mount};
  if(typeof module!=='undefined'&&module.exports)module.exports=api;
  else if(typeof document!=='undefined')mount(document,navigator,nt);
})(globalThis);
