const assert=require('node:assert/strict');
const S=require('../plugin/src/model-v5.js'), V4=require('../plugin/src/model-v4.js');
function mock(){const state={folders:[],tasks:[]},storage=new Map();return {state,storage,nt:{context:{user:'test',plugin:'file/starwish-note'},id:S.newId,data:async()=>structuredClone(state),storage:{keys:async()=>[...storage.keys()],get:async k=>storage.get(k),set:async(k,v)=>storage.set(k,structuredClone(v))},apply:async ops=>{for(const o of ops){if(o.op==='folder.create')state.folders.push({id:o.id,name:o.name,plugin:{id:'file/starwish-note',access:'hidden'}});else if(o.op==='task.create')state.tasks.push({...o});else Object.assign(state.tasks.find(t=>t.id===o.id),o);}}}}}
(async()=>{
const m=mock(),db=S.model(m.nt);
const old=V4.newNote('legacy','text'); old.archived=true; old.pinned=true; await db.put(old,null);
const migrated=S.upgrade(old); assert.equal(migrated.v,5); assert.equal(migrated.rev,old.rev);assert.equal(migrated.created_at,old.updated_at);assert.equal(migrated.archived,true);assert.equal(migrated.pinned,true);
const tag={id:S.newId(),rev:S.newId(),name:'Work',color:'#8175D0',updated_at:Date.now(),deleted:false};await db.saveTag(tag);await assert.rejects(db.saveTag({...tag,id:S.newId(),name:' work '}),/标签名称已存在/);
const n=S.newNote('','First line\nSecond line');assert.equal(n.title,'');assert.equal(S.displayTitle(n),'First line');assert.equal(S.hasContent(S.newNote()),false);n.tag_id=tag.id;n.created_at=100;n.updated_at=200;
const asset=await db.saveImage('YWJjZA==');S.insertPicture(n.blocks[0],0,0,asset);const saved=(await db.put(n,null)).note;
assert.equal(saved.tag_id,tag.id);await assert.rejects(db.put({...old,id:n.id,rev:S.newId()},saved.rev),/新版格式/);
assert.deepEqual(await db.batch([saved],{trashed:true}),{saved:1,conflicts:0});const trashed=(await db.list()).find(x=>x.id===n.id);assert.equal(S.noteState(trashed),'trash');assert.equal(trashed.blocks[0].images[0].asset,asset);assert.deepEqual(await db.batch([saved],{trashed:false}),{saved:0,conflicts:1});
const backup=await db.exportBackup();assert.equal(backup.images[asset],'YWJjZA==');assert.equal(backup.notes.length,2);assert.equal(backup.tags[0].id,tag.id);
const other=S.model(mock().nt);assert.deepEqual(await other.importBackup(backup),{imported:2,skipped:0});assert.deepEqual(await other.importBackup(backup),{imported:0,skipped:2});assert.equal((await other.list()).find(x=>x.id===n.id).trashed,true);assert.equal(await other.readImage(asset),'YWJjZA==');
await db.batch([trashed],{trashed:false});const restored=(await db.list()).find(x=>x.id===n.id);assert.equal(S.noteState(restored),'active');assert.equal(restored.tag_id,tag.id);
const copy=S.duplicateNote(restored);assert.notEqual(copy.id,restored.id);assert.notEqual(copy.blocks[0].id,restored.blocks[0].id);assert.equal(copy.blocks[0].images[0].asset,asset);
assert.equal(S.orderNotes([restored,migrated],'color',[tag])[0].id,migrated.id);assert.equal(S.orderNotes([{...migrated,pinned:false,created_at:1},restored],'created',[tag])[0].id,restored.id);
await db.batch([restored],{trashed:true});const del=(await db.list()).find(x=>x.id===n.id);await db.batch([del],{deleted:true});assert.equal((await db.list()).length,1);const tomb=(await db.pull()).notes.find(x=>x.id===n.id);assert.equal(tomb.deleted,true);assert.deepEqual(tomb.blocks,[]);assert.equal(tomb.title,'');assert.equal(tomb.tag_id,'');assert.equal(await db.readImage(asset),'YWJjZA==');
assert.equal(S.gridSettings({max:2,columns:2},390).max,3);assert.equal(S.gridSettings(null,1920).max,10);assert.ok((await db.usage()).bytes>0);
console.log('PASS: V5 migration, optional title, tags, PIN/sort, trash/restore/purge, old-write guard, backup/images, idempotent import, local grid');
})().catch(e=>{console.error(e);process.exitCode=1});
