const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const root = path.join(__dirname, '..');
const exe = fs.readFileSync(path.join(root, 'dist', 'StarwishNoteSetup.exe'));
const moduleBox = {exports:{}};
const source = fs.readFileSync(path.join(root, 'plugin', 'src', 'installer.js'), 'utf8')
  .replace('/*INSTALLER_PAYLOAD*/ null', JSON.stringify(exe.toString('base64')));
vm.runInNewContext(source,{module:moduleBox,Blob,atob,Uint8Array});
const api = moduleBox.exports;
assert.equal(api.onWindows({userAgent:'Mozilla Windows NT 10.0; Win64; x64'}),true);
assert.equal(api.onWindows({platform:'Win32',userAgent:'Mozilla Android'}),false);
assert.equal(api.onWindows({userAgent:'Mozilla iPhone'}),false);
assert.equal(api.onWindows({platform:'MacIntel',userAgent:'Macintosh'}),false);

function element(name){return {name,children:[],textContent:'',append(...items){this.children.push(...items);},setAttribute(k,v){(this.attrs??={})[k]=v;},insertBefore(item,before){this.children.splice(this.children.indexOf(before),0,item);}};}
async function main(){
  const nav=element('nav'), panel=element('section');panel.hidden=true;
  const four=['active-view','archive-view','trash-view','manage-toggle'].map(id=>({id}));nav.append(...four);
  const doc={createElement:element,getElementById:id=>id==='home-nav'?nav:id==='windows-setup-panel'?panel:null};
  let saved=null;
  const nt={files:{save:(blob,name)=>{saved={blob,name};return Promise.resolve();}}};
  for(const device of [{userAgent:'Android'},{userAgent:'iPhone'},{platform:'MacIntel'}]){
    api.mount(doc,device,nt);assert.equal(nav.children.length,4);assert.equal(panel.hidden,true);
  }
  api.mount(doc,{platform:'Win32'},nt);assert.equal(nav.children.length,5);
  assert.deepEqual(nav.children.slice(0,4),four);
  const toggle=nav.children[4],button=panel.children.find(c=>c.name==='button');
  assert.equal(toggle.id,'windows-setup-toggle');assert.equal(panel.hidden,true);
  assert.equal(toggle.attrs['aria-expanded'],'false');
  toggle.onclick();assert.equal(panel.hidden,false);assert.equal(toggle.attrs['aria-expanded'],'true');
  toggle.onclick();assert.equal(panel.hidden,true);toggle.onclick();
  assert.ok(button);assert.equal(saved,null,'Opening or closing setup panel must not save any file');
  const pending=button.onclick();assert.ok(saved,'Save starts directly in the click handler');await pending;
  assert.equal(saved.name,'StarwishNoteSetup.exe');assert.deepEqual(Buffer.from(await saved.blob.arrayBuffer()),exe);
  assert.equal(button.disabled,false);
  console.log('PASS: Windows-only same-row setup entry, toggle, user-initiated save, exact installer export');
}
main().catch(e=>{console.error(e);process.exitCode=1;});
