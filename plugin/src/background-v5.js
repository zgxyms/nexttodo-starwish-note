'use strict';
const db=Sticky.model(nt);
const authorize=args=>{if(args.expected_user!==nt.context.user||args.expected_plugin!==nt.context.plugin)throw Error('账号或插件身份不匹配，拒绝写入');};
nt.actions.handle('notes_pull',async args=>db.pull(args.after||''));
nt.actions.handle('note_put',async args=>{authorize(args);const r=await db.put(args.note,args.base_rev||null);if(r.status==='ok')await reminders();return r;});
nt.actions.handle('image_put',async args=>{authorize(args);return db.putChunks([args.chunk]);});
nt.actions.handle('image_get',async args=>db.getAsset(args.asset,args.start||0));
nt.actions.handle('templates_pull',async()=>({templates:await db.templates()}));
nt.actions.handle('template_put',async args=>{authorize(args);return db.saveTemplate(args.entry);});
nt.actions.handle('tags_pull',async()=>({tags:await db.tags()}));
nt.actions.handle('tag_put',async args=>{authorize(args);return db.saveTag(args.entry);});
// NextTodo's notification queue is per-device; reconcile only future reminders and do not
// repeatedly reissue an already-delivered reminder. The host delivers queued notifications.
let reconciling=false;
async function reminders(){if(reconciling||!nt.context.can?.notify)return;reconciling=true;try{const now=Date.now(),notes=(await db.list()).filter(n=>!n.archived&&!n.trashed&&n.v>=2&&n.reminder>now&&n.reminder<=now+30*86400000).sort((a,b)=>a.reminder-b.reminder).slice(0,20);const wanted=new Map(notes.map(n=>['sn-'+n.id,n]));const scheduled=await nt.notify.list();for(const item of scheduled){if(item.id.startsWith('sn-')&&!wanted.has(item.id))await nt.notify.cancel(item.id);}for(const [id,n] of wanted){const old=scheduled.find(x=>x.id===id);if(old&&old.at===n.reminder)continue;await nt.notify.schedule({id,at:n.reminder,title:Sticky.displayTitle(n),body:Sticky.plain(n.blocks).slice(0,500),card:true});}}catch(e){console.warn('StickyNotes reminder reconciliation:',e.message||String(e));}finally{reconciling=false;}}
reminders();setInterval(reminders,60000);
