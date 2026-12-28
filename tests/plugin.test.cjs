const assert = require('node:assert/strict');
const {model,newNote,newId,normalize} = require('../plugin/src/model-v2.js');
const manifest = require('../plugin/plugin.json');
function host(){
  const data={folders:[],tasks:[]};let writes=0;const storage=new Map();
  const nt={storage:{keys:async()=>[...storage.keys()],get:async k=>storage.get(k),set:async(k,v)=>storage.set(k,structuredClone(v))},context:{user:'test-user',plugin:'file/starwish-note'},id:newId,data:async()=>structuredClone(data),apply:async ops=>{writes++;for(const o of ops){if(o.op==='folder.create'){assert(!data.folders.some(f=>f.name===o.name&&f.plugin?.id===nt.context.plugin&&f.plugin.access===o.access),'duplicate folder creation');data.folders.push({id:o.id,name:o.name,plugin:{id:nt.context.plugin,access:o.access}});}else if(o.op==='task.create'){assert(data.folders.some(f=>f.id===o.folder_id));data.tasks.push({...o,updated_at:Date.now()});}else if(o.op==='task.update'){const t=data.tasks.find(t=>t.id===o.id);assert(t);Object.assign(t,o,{updated_at:Date.now()});}else throw Error('unexpected op');}}};
  return {nt,data,writes:()=>writes};
}
(async()=>{
  const h=host(),db=model(h.nt);assert.deepEqual(await db.list(),[]);
  const n=newNote('研究记录','氢脆\n- [ ] 项目','blue');
  assert.equal((await db.put(n,null)).status,'ok');
  assert.equal(h.data.folders[0].plugin.access,'hidden');assert.equal(h.data.tasks.length,1);
  assert.equal((await db.put(n,null)).status,'ok');assert.equal(h.writes(),1,'retry is idempotent');
  const changed={...n,rev:newId(),title:'更新',updated_at:Date.now()};
  assert.equal((await db.put(changed,n.rev)).status,'ok');
  assert.equal((await db.put({...n,rev:newId()},n.rev)).status,'conflict');
  assert.equal((await db.list())[0].title,'更新');
  const tombstone={...changed,rev:newId(),deleted:true};assert.equal((await db.put(tombstone,changed.rev)).status,'ok');assert.equal((await db.list()).length,0);assert.equal((await db.pull()).notes[0].deleted,true);
  // Do not scan data that is not part of this plugin's private container.
  h.data.folders.push({id:'foreign',plugin:{id:'other/plugin',access:'hidden'},name:'StickyNotes 数据'});h.data.tasks.push({id:'foreign',folder_id:'foreign',description:JSON.stringify(newNote('Foreign'))});assert.equal((await db.pull()).notes.length,1);
  for(let i=0;i<32;i++)assert.equal((await db.put(newNote('页'+i,'长'.repeat(6500)),null)).status,'ok');
  let cursor='',count=0,pages=0;do{const p=await db.pull(cursor);assert.equal(p.user,'test-user');assert(Buffer.byteLength(JSON.stringify(p))<100000);count+=p.notes.length;cursor=p.next;pages++;assert(pages<60);}while(cursor);assert.equal(count,33);
  assert.throws(()=>normalize({...n,body:'a'.repeat(10001)}));assert.equal(manifest.api,'1.9');assert(manifest.agent.actions.every(a=>a.params.type==='object'));
  console.log('PASS: create, idempotent retry, update, conflict, delete marker, private scope, pagination, validation');
})().catch(e=>{console.error(e);process.exitCode=1;});
