/* Shared plugin model. No network or host internals. */
(function (root) {
  'use strict';
  const folderName = 'StickyNotes 数据';
  const colors = ['yellow', 'green', 'blue', 'pink', 'purple', 'gray'];
  const guid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;
  const newId = () => { const b = new Uint8Array(16); crypto.getRandomValues(b); b[6] = (b[6] & 15) | 64; b[8] = (b[8] & 63) | 128; const h = Array.from(b, x => x.toString(16).padStart(2, '0')).join(''); return `${h.slice(0,8)}-${h.slice(8,12)}-${h.slice(12,16)}-${h.slice(16,20)}-${h.slice(20)}`; };
  const err = (message) => { throw new Error(message); };
  function normalize(raw) {
    if (!raw || !guid.test(raw.id) || !guid.test(raw.rev)) err('Invalid note ID or revision');
    if (typeof raw.title !== 'string' || typeof raw.body !== 'string') err('Invalid note content');
    const title = raw.title.replace(/[\x00-\x1f\x7f]/g, ' ').trim().slice(0, 100) || '未命名便签';
    const body = raw.body.replace(/\r\n?/g, '\n').replace(/[\x00-\x08\x0b\x0c\x0e-\x1f\x7f]/g, '');
    if (body.length > 10000) err('便签正文最多 10000 字符');
    const n = { v: 1, id: raw.id.toLowerCase(), rev: raw.rev.toLowerCase(), title, body, color: colors.includes(raw.color) ? raw.color : 'yellow', deleted: raw.deleted === true, updated_at: Number.isFinite(raw.updated_at) ? raw.updated_at : Date.now() };
    if (JSON.stringify(n).length > 19000) err('便签内容过长');
    return n;
  }
  function newNote(title = '新便签', body = '', color = 'yellow') { return normalize({ id: newId(), rev: newId(), title, body, color, deleted: false, updated_at: Date.now() }); }
  function model(nt) {
    // NextTodo exposes folder ownership as { id, access }, not as a string or top-level access.
    const folders = d => d.folders.filter(f => f.plugin?.id === nt.context.plugin && f.plugin.access === 'hidden' && f.name === folderName).sort((a,b) => a.id.localeCompare(b.id));
    function scan(d) {
      const ids = new Set(folders(d).map(f => f.id));
      const map = new Map();
      for (const t of d.tasks) {
        if (!ids.has(t.folder_id)) continue;
        try {
          const v = JSON.parse(t.description); if (v.v !== 1) continue;
          const note = normalize(v); const old = map.get(note.id);
          if (!old || (t.updated_at || 0) > (old.task.updated_at || 0) || ((t.updated_at || 0) === (old.task.updated_at || 0) && t.id > old.task.id)) map.set(note.id, { note, task: t });
        } catch (_) { /* Ignore unrelated or damaged records; never overwrite them. */ }
      }
      return map;
    }
    const identity = () => ({ user: nt.context.user, plugin: nt.context.plugin });
    async function pull(after = '') {
      const d = await nt.data(); const entries = [...scan(d).values()].map(x => x.note).sort((a,b) => a.id.localeCompare(b.id)).filter(x => x.id > after);
      const notes = []; let bytes = 0;
      for (const n of entries) { const size = new TextEncoder().encode(JSON.stringify(n)).length; if (notes.length && (notes.length >= 20 || bytes + size > 60000)) break; notes.push(n); bytes += size; }
      return { ...identity(), notes, next: notes.length < entries.length ? notes[notes.length - 1].id : null };
    }
    async function list() { return [...scan(await nt.data()).values()].map(x => x.note).filter(n => !n.deleted).sort((a,b) => b.updated_at - a.updated_at); }
    async function put(input, baseRev) {
      const note = normalize(input); const data = await nt.data(); const existing = scan(data).get(note.id);
      if (existing && existing.note.rev === note.rev) return { status: 'ok', note: existing.note };
      if ((existing ? existing.note.rev : null) !== (baseRev || null)) return { status: 'conflict', note: existing ? existing.note : null };
      const ops = []; const fs = folders(data); let fid = fs[0] && fs[0].id;
      if (!fid) { if (note.deleted) return { status: 'conflict', note: null }; fid = nt.id(); ops.push({ op:'folder.create', id:fid, name:folderName, access:'hidden' }); }
      const fields = { title: note.title, description: JSON.stringify(note) };
      if (existing) ops.push({ op:'task.update', id:existing.task.id, ...fields });
      else ops.push({ op:'task.create', id:nt.id(), folder_id:fid, ...fields });
      await nt.apply(ops);
      return { status:'ok', note };
    }
    return { pull, list, put };
  }
  const api = { model, newId, newNote, normalize, colors };
  if (typeof module !== 'undefined' && module.exports) module.exports = api;
  else root.Sticky = api;
})(globalThis);
