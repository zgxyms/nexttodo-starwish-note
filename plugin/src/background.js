'use strict';
const db = Sticky.model(nt);
nt.actions.handle('notes_pull', async args => db.pull(args.after || ''));
nt.actions.handle('note_put', async args => {
  if (args.expected_user !== nt.context.user || args.expected_plugin !== nt.context.plugin) throw new Error('账号或插件身份不匹配，拒绝写入');
  return db.put(args.note, args.base_rev || null);
});
