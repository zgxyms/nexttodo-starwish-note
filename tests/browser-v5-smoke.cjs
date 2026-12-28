/* Genuine Chromium mouse and layout smoke test, isolated from all NextTodo accounts. */
const fs=require('node:fs'),path=require('node:path'),os=require('node:os'),cp=require('node:child_process'),assert=require('node:assert/strict');
const root=path.resolve(__dirname,'..'),dir=fs.mkdtempSync(path.join(os.tmpdir(),'starwish-browser-')),profile=path.join(dir,'profile');
const chrome=process.env.CHROME_PATH||['C:/Program Files/Google/Chrome/Application/chrome.exe','C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'].find(p=>fs.existsSync(p));
if(!chrome)throw Error('Chromium browser not found');
const src=n=>fs.readFileSync(path.join(root,'plugin','src',n),'utf8');
const mock=`
var deviceValues=new Map(),data={folders:[],tasks:[]};
var nt={context:{user:'browser-test',plugin:'file/starwish-note',can:{}},id:Sticky.newId,device:{storage:{get:async k=>deviceValues.get(k),set:async(k,v)=>deviceValues.set(k,structuredClone(v))}},storage:{keys:async()=>[],get:async()=>null},data:async()=>structuredClone(data),apply:async ops=>{for(const o of ops){if(o.op==='task.update')Object.assign(data.tasks.find(t=>t.id===o.id),o);if(o.op==='task.create')data.tasks.push({...o});if(o.op==='folder.create')data.folders.push({id:o.id,name:o.name,plugin:{id:nt.context.plugin,access:'hidden'}});}},ui:{toast:async v=>{window.testToast=v},confirm:async()=>true},on:()=>{}};
const fid=Sticky.newId();data.folders.push({id:fid,name:'StarwishNote 数据',plugin:{id:nt.context.plugin,access:'hidden'}});
for(let i=0;i<3;i++){const n=Sticky.newNote(['学习计划','科研记录','随手记录'][i],'第一段正文');n.blocks.push(Sticky.makeBlock('check','第二段清单'),Sticky.makeBlock('text','第三段正文'));n.sort_order=(i+1)*1000;data.tasks.push({id:Sticky.newId(),folder_id:fid,title:n.title,description:JSON.stringify(n)});}
`;
const html=src('page-v5.html').replace('/*STYLE*/',src('styles.css')+'\n'+src('styles-v5.css')).replace('/*MODEL*/',src('model-v5.js')).replace('/*UI*/',mock+'\n'+src('ui-v5.js'));
const file=path.join(dir,'test.html');fs.writeFileSync(file,html);
const child=cp.spawn(chrome,['--headless=new','--disable-gpu','--no-first-run','--no-default-browser-check','--disable-background-networking','--disable-sync','--disable-extensions','--remote-debugging-pipe','--user-data-dir='+profile,'about:blank'],{stdio:['ignore','ignore','ignore','pipe','pipe'],windowsHide:true});
let id=0,buf='',session,pending=new Map();const pause=ms=>new Promise(r=>setTimeout(r,ms));child.stdio[4].on('data',chunk=>{buf+=chunk.toString();let k;while((k=buf.indexOf('\0'))>=0){const raw=buf.slice(0,k);buf=buf.slice(k+1);if(!raw)continue;const m=JSON.parse(raw);if(pending.has(m.id)){const {resolve,reject}=pending.get(m.id);pending.delete(m.id);m.error?reject(Error(JSON.stringify(m.error))):resolve(m.result);}}});
function call(method,params={},attached=true){return new Promise((resolve,reject)=>{const n=++id;pending.set(n,{resolve,reject});child.stdio[3].write(JSON.stringify({id:n,method,params,...(attached&&session?{sessionId:session}:{})})+'\0');setTimeout(()=>{if(pending.delete(n))reject(Error('Timeout '+method));},8000).unref();});}
async function ev(expression){const r=await call('Runtime.evaluate',{expression,awaitPromise:true,returnByValue:true});if(r.exceptionDetails)throw Error(r.exceptionDetails.exception?.description||r.exceptionDetails.text);return r.result.value;}
async function until(expression){for(let i=0;i<40;i++){if(await ev(expression))return;await pause(100);}throw Error('Not ready: '+expression);}
async function mouse(type,x,y,extra={}){await call('Input.dispatchMouseEvent',{type,x,y,...extra});}
async function longDrag(from,to){await mouse('mouseMoved',...from);await mouse('mousePressed',...from,{button:'left',buttons:1,clickCount:1});await pause(500);await mouse('mouseMoved',...to,{button:'left',buttons:1});await pause(100);await mouse('mouseReleased',...to,{button:'left',buttons:0,clickCount:1});await pause(500);}
const coord=(query,fx=.5,fy=.5)=>ev(`(()=>{const r=document.querySelector(${JSON.stringify(query)}).getBoundingClientRect();return [r.left+r.width*${fx},r.top+r.height*${fy}]})()`);
(async()=>{try{
 const t=await call('Target.createTarget',{url:'about:blank'},false);session=(await call('Target.attachToTarget',{targetId:t.targetId,flatten:true},false)).sessionId;
 await call('Page.enable');await call('Emulation.setDeviceMetricsOverride',{width:720,height:900,deviceScaleFactor:1,mobile:false,screenWidth:1920,screenHeight:1080});
 await call('Page.navigate',{url:require('node:url').pathToFileURL(file).href});await until("document.querySelectorAll('#list .note').length===3&&typeof gridLayout!=='undefined'&&deviceValues.has('starwish-grid')");
 assert.equal(await ev('gridLayout.max'),10);
 await ev("document.querySelector('#grid-columns').value='1';document.querySelector('#grid-columns').dispatchEvent(new Event('change'));");
 const start=await coord('#list .note:nth-child(2) p'),before=await ev("[...document.querySelectorAll('#list .note')].map(e=>e.dataset.noteId)");
 await mouse('mouseMoved',...start);await mouse('mousePressed',...start,{button:'left',buttons:1,clickCount:1});await pause(500);await mouse('mouseReleased',...start,{button:'left',buttons:0,clickCount:1});await until("selecting&&selected.size===1");
 assert.deepEqual(await ev("[...document.querySelectorAll('#list .note')].map(e=>e.dataset.noteId)"),before);await ev("document.querySelector('#select-close').click()");await pause(550);
 await ev("document.querySelector('#list .note').click()");await until("current&&document.querySelectorAll('.content-block').length===3");
 await pause(200);
 const heights=()=>ev("[...document.querySelectorAll('.content-block')].map(e=>Math.round(e.getBoundingClientRect().height))");
 const initial=await heights();assert(initial.every(n=>Math.abs(n-initial[0])<=1),JSON.stringify(initial));
 const h=await coord('.content-block:nth-child(2) .block-resize');
 await mouse('mouseMoved',...h);await mouse('mousePressed',...h,{button:'left',buttons:1,clickCount:1});await mouse('mouseMoved',h[0],h[1]+45,{button:'left',buttons:1});await mouse('mouseReleased',h[0],h[1]+45,{button:'left',buttons:0,clickCount:1});await pause(150);
 const sizes=await heights();assert(sizes.every(n=>Math.abs(n-sizes[0])<=1)&&sizes[0]>=initial[0]+40,JSON.stringify({initial,sizes}));
 await ev("document.querySelector('#uniform-height').click()");const h2=await coord('.content-block:nth-child(2) .block-resize');
 await mouse('mouseMoved',...h2);await mouse('mousePressed',...h2,{button:'left',buttons:1,clickCount:1});await mouse('mouseMoved',h2[0],h2[1]+40,{button:'left',buttons:1});await mouse('mouseReleased',h2[0],h2[1]+40,{button:'left',buttons:0,clickCount:1});await pause(150);
 const independent=await heights();assert(independent[1]>=sizes[1]+36&&independent[0]===sizes[0],JSON.stringify(independent));
 await ev("document.querySelector('#uniform-height').click()");await pause(100);
 const startBlock=await coord('.content-block:nth-child(3) .block-grip'),destBlock=await coord('.content-block:nth-child(1)',.5,.12);await longDrag(startBlock,destBlock);
 await until("Sticky.orderBlocks(current.blocks)[0].text==='第三段正文'");
 const screen=await call('Page.captureScreenshot',{format:'png'});fs.writeFileSync(path.join(root,'tests','preview-v0.3.0-editor.png'),Buffer.from(screen.data,'base64'));
 await call('Emulation.setDeviceMetricsOverride',{width:390,height:780,deviceScaleFactor:1,mobile:false,screenWidth:390,screenHeight:844});await ev('loadGrid()');assert.equal(await ev('gridLayout.max'),10);
 assert(await ev("deviceValues.has('starwish-block:'+current.id)"));assert(await ev("!('height' in Sticky.normalize(current))&&!('height' in Sticky.normalize(current).blocks[0])"));
 await ev('goBack()');await until('!current');await ev("deviceValues.set('starwish-grid',{version:2,max:3,compact:true,columns:3,height:160,gap:8});loadGrid()");assert.equal(await ev('gridLayout.columns'),3);assert(await ev("document.querySelector('#list').scrollWidth<=document.querySelector('#list').clientWidth+2"));const phone=await call('Page.captureScreenshot',{format:'png'});fs.writeFileSync(path.join(root,'tests','preview-v0.3.0-phone.png'),Buffer.from(phone.data,'base64'));console.log('PASS: real Chromium long-press selection, block drag, resizing, fixed columns and three-column compact layout');
 }finally{try{await call('Browser.close',{},false)}catch{}await pause(300);if(child.exitCode===null)child.kill();try{const resolved=fs.realpathSync(dir),parent=fs.realpathSync(os.tmpdir());if(path.dirname(resolved).toLowerCase()===parent.toLowerCase()&&path.basename(resolved).startsWith('starwish-browser-'))fs.rmSync(resolved,{recursive:true,force:true});}catch(e){console.warn('Temporary browser test cleanup:',e.message);}}})().catch(e=>{console.error(e);process.exitCode=1;});
