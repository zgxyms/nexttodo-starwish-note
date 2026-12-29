const assert = require('node:assert/strict');
const api = require('../plugin/src/installer.js');
assert.equal(api.onWindows({userAgent:'Mozilla Windows NT 10.0; Win64; x64'}),true);
assert.equal(api.onWindows({platform:'Win32',userAgent:'Mozilla Android'}),false);
assert.equal(api.onWindows({userAgent:'Mozilla iPhone'}),false);
assert.equal(api.onWindows({platform:'MacIntel',userAgent:'Macintosh'}),false);

function element(name){return {name,children:[],textContent:'',append(...items){this.children.push(...items);},setAttribute(k,v){(this.attrs??={})[k]=v;},insertBefore(item,before){this.children.splice(this.children.indexOf(before),0,item);}};}
async function main(){
  const nav=element('nav'), panel=element('section');panel.hidden=true;
  const four=['active-view','archive-view','trash-view','manage-toggle'].map(id=>({id}));nav.append(...four);
  const doc={createElement:element,getElementById:id=>id==='home-nav'?nav:id==='windows-setup-panel'?panel:null};
  const opened=[];
  const nt={ui:{openUrl:(url)=>{opened.push(url);return Promise.resolve();}}};
  for(const device of [{userAgent:'Android'},{userAgent:'iPhone'},{platform:'MacIntel'}]){
    api.mount(doc,device,nt);assert.equal(nav.children.length,4);assert.equal(panel.hidden,true);
  }
  api.mount(doc,{platform:'Win32'},{ui:{}});assert.equal(nav.children.length,4,'Requires the official openUrl API');
  api.mount(doc,{platform:'Win32'},nt);assert.equal(nav.children.length,5);
  assert.deepEqual(nav.children.slice(0,4),four);
  const toggle=nav.children[4],button=panel.children.find(c=>c.name==='button');
  assert.equal(toggle.id,'windows-setup-toggle');assert.equal(panel.hidden,true);
  assert.equal(toggle.attrs['aria-expanded'],'false');
  toggle.onclick();assert.equal(panel.hidden,false);assert.equal(toggle.attrs['aria-expanded'],'true');
  toggle.onclick();assert.equal(panel.hidden,true);toggle.onclick();
  assert.ok(button);assert.equal(button.textContent,'下载 Windows 助手');
  assert.deepEqual(opened,[],'Opening or closing setup panel must not open any URL');
  const pending=button.onclick();assert.deepEqual(opened,['https://github.com/zgxyms/nexttodo-starwish-note/releases/latest'],'URL opens directly in the click handler');await pending;
  console.log('PASS: Windows-only same-row setup entry, toggle, user-initiated official Release link, no file dependency');
}
main().catch(e=>{console.error(e);process.exitCode=1;});
