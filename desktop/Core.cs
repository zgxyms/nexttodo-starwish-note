using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace StickyNotes {
    public sealed class Note {
        public int v { get; set; }
        public string id { get; set; }
        public string rev { get; set; }
        public string title { get; set; }
        public string body { get; set; }
        public string color { get; set; }
        public bool deleted { get; set; }
        public bool archived { get; set; } public bool pinned { get; set; } public long sort_order { get; set; }
        public long created_at{get;set;} public bool trashed{get;set;} public long trashed_at{get;set;} public string tag_id{get;set;}
        public long updated_at { get; set; }
        public ContentBlock[] blocks { get; set; }
        public NoteStyle style { get; set; }
        public long reminder { get; set; }
        public static Note New(string title,string body,string color) {
            return new Note {v=5,created_at=Now(),tag_id="",id=Guid.NewGuid().ToString(),rev=Guid.NewGuid().ToString(),title=title,body=Preview(body),color=color,updated_at=Now(),deleted=false,blocks=ContentBlock.FromLegacy(body),style=NoteStyle.Default(color),reminder=0};
        }
        public static long Now(){return (long)(DateTime.UtcNow-new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc)).TotalMilliseconds;}
        public static string Preview(string text){text=text??"";return text.Length>600?text.Substring(0,600):text;}
        public Note Copy(){var n=(Note)MemberwiseClone();n.style=style==null?null:style.Copy();n.blocks=blocks==null?null:blocks.Select(b=>b.Copy()).ToArray();return n;}
        public Note AsV5(){var n=Copy();if(n.v<2||n.blocks==null){n.blocks=ContentBlock.FromLegacy(body);n.style=NoteStyle.Default(color);n.reminder=0;}n.blocks=n.blocks.Select(b=>b.Upgrade()).ToArray();n.v=5;if(n.created_at<=0)n.created_at=n.updated_at;if(n.tag_id==null)n.tag_id="";if(n.style==null)n.style=NoteStyle.Default(n.color);n.style.hide_title=false;n.sort_order=0;n.body=Preview(ContentBlock.Plain(n.blocks));if(n.deleted)n.Scrub();return n;}
        public Note Duplicate(string name){var n=AsV5();n.id=Guid.NewGuid().ToString();n.rev=Guid.NewGuid().ToString();n.title=name;n.deleted=false;n.created_at=n.updated_at=Now();n.sort_order=0;n.blocks=n.blocks.Select(b=>b.Duplicate()).ToArray();return n;}
        public string DisplayTitle(){if(!String.IsNullOrWhiteSpace(title))return title;var line=(body??"").Split('\n').FirstOrDefault(x=>!String.IsNullOrWhiteSpace(x));if(line==null)return "未命名便签";line=line.Trim().TrimStart('#','-','*','>',' ');return line.Length>100?line.Substring(0,100):line;}
        public long Created(){return created_at>0?created_at:updated_at;}
        public void Scrub(){title="";body="";blocks=new ContentBlock[0];style=NoteStyle.Default();reminder=0;archived=false;pinned=false;trashed=false;trashed_at=0;tag_id="";}
        public void Edit(string name,string text,string tint,bool remove){var n=AsV5();EditRich(name,ContentBlock.FromLegacy(text),n.style,0,tint,remove);}
        public void EditRich(string name,ContentBlock[] content,NoteStyle look,long at,string tint,bool remove){title=(name??"").Trim();blocks=content.Select(b=>b.Upgrade()).ToArray();style=look.Copy();style.hide_title=false;body=Preview(ContentBlock.Plain(blocks));reminder=at;color=tint;deleted=remove;if(created_at<=0)created_at=updated_at;sort_order=0;v=5;rev=Guid.NewGuid().ToString();updated_at=Now();}

    }
    public sealed class Row {
        public Note Note;
        public string BaseRev="";
        public bool Pending;
        public int X=80,Y=80,W=300,H=250;
        public bool Positioned,Visible=true,Pinned;
        public bool Locked,Folded,AutoHide,HideTitle;public int ExpandedH=250;
        public Row Clone(){return new Row{Note=Note.Copy(),BaseRev=BaseRev,Pending=Pending,X=X,Y=Y,W=W,H=H,Positioned=Positioned,Visible=Visible,Pinned=Pinned,Locked=Locked,Folded=Folded,AutoHide=AutoHide,HideTitle=HideTitle,ExpandedH=ExpandedH};}
    }
    public static class Json {
        public static JavaScriptSerializer Serializer(){return new JavaScriptSerializer{MaxJsonLength=1024*1024,RecursionLimit=50};}
        public static string Write(object o){return Serializer().Serialize(o);}
        public static T Read<T>(string s){return Serializer().Deserialize<T>(s);}
    }
    // Windows 10/11 ship WinSQLite3. This avoids downloading a native NuGet dependency.
    public sealed class Store : IDisposable {
        IntPtr db;
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int Callback(IntPtr p,int n,IntPtr vals,IntPtr names);
        [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Unicode)] static extern int sqlite3_open16(string filename,out IntPtr db);
        [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_exec(IntPtr db,byte[] sql,Callback cb,IntPtr arg,out IntPtr err);
        [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)] static extern IntPtr sqlite3_errmsg(IntPtr db);
        [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)] static extern void sqlite3_free(IntPtr ptr);
        [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_close(IntPtr db);
        static string Utf8(IntPtr ptr){if(ptr==IntPtr.Zero)return null;int len=0;while(Marshal.ReadByte(ptr,len)!=0)len++;byte[] bytes=new byte[len];Marshal.Copy(ptr,bytes,0,len);return Encoding.UTF8.GetString(bytes);}
        static string Q(string s){return "'"+(s??"").Replace("'","''").Replace("\0","")+"'";}
        static int B(bool b){return b?1:0;}
        public Store(string path){Directory.CreateDirectory(Path.GetDirectoryName(path));int rc=sqlite3_open16(path,out db);if(rc!=0)throw new IOException("SQLite open: "+Utf8(sqlite3_errmsg(db)));Exec("PRAGMA journal_mode=WAL; PRAGMA synchronous=FULL; PRAGMA busy_timeout=3000; CREATE TABLE IF NOT EXISTS notes (id TEXT PRIMARY KEY,json TEXT NOT NULL,base_rev TEXT NOT NULL,pending INTEGER NOT NULL,x INTEGER NOT NULL,y INTEGER NOT NULL,w INTEGER NOT NULL,h INTEGER NOT NULL,positioned INTEGER NOT NULL,visible INTEGER NOT NULL,pinned INTEGER NOT NULL); CREATE TABLE IF NOT EXISTS settings (key TEXT PRIMARY KEY,value TEXT NOT NULL);");}
        void Execute(string sql,Callback call){IntPtr e;int rc=sqlite3_exec(db,Encoding.UTF8.GetBytes(sql+"\0"),call,IntPtr.Zero,out e);if(rc!=0){string message=e==IntPtr.Zero?Utf8(sqlite3_errmsg(db)):Utf8(e);if(e!=IntPtr.Zero)sqlite3_free(e);throw new IOException("SQLite: "+message);}}
        void Exec(string sql){Execute(sql,null);}
        List<string[]> Query(string sql){var result=new List<string[]>();Callback cb=delegate(IntPtr p,int n,IntPtr vals,IntPtr names){var a=new string[n];for(int i=0;i<n;i++)a[i]=Utf8(Marshal.ReadIntPtr(vals,i*IntPtr.Size));result.Add(a);return 0;};Execute(sql,cb);GC.KeepAlive(cb);return result;}
        public string Get(string key,string fallback=""){var r=Query("SELECT value FROM settings WHERE key="+Q(key));return r.Count==0?fallback:r[0][0];}
        public void Set(string key,string value){Exec("INSERT OR REPLACE INTO settings(key,value) VALUES("+Q(key)+","+Q(value)+")");}
        public List<Row> All(){var rows=Query("SELECT json,base_rev,pending,x,y,w,h,positioned,visible,pinned FROM notes").Select(a=>new Row{Note=Json.Read<Note>(a[0]),BaseRev=a[1],Pending=a[2]=="1",X=int.Parse(a[3]),Y=int.Parse(a[4]),W=int.Parse(a[5]),H=int.Parse(a[6]),Positioned=a[7]=="1",Visible=a[8]=="1",Pinned=a[9]=="1",ExpandedH=int.Parse(a[6])}).ToList();foreach(var r in rows){r.HideTitle=r.Note.v<4&&r.Note.style!=null&&r.Note.style.hide_title;try{var l=Json.Read<LocalLayout>(Get("layout:"+r.Note.id,"{}"));r.Locked=l.locked;r.Folded=l.folded;r.AutoHide=l.auto_hide;if(l.hide_title.HasValue)r.HideTitle=l.hide_title.Value;if(l.expanded_h>0)r.ExpandedH=l.expanded_h;}catch{}}return rows;}
        public void Save(Row r){Exec(String.Format(CultureInfo.InvariantCulture,"INSERT OR REPLACE INTO notes VALUES({0},{1},{2},{3},{4},{5},{6},{7},{8},{9},{10})",Q(r.Note.id),Q(Json.Write(r.Note)),Q(r.BaseRev),B(r.Pending),r.X,r.Y,r.W,r.H,B(r.Positioned),B(r.Visible),B(r.Pinned)));Set("layout:"+r.Note.id,Json.Write(new LocalLayout{locked=r.Locked,folded=r.Folded,auto_hide=r.AutoHide,hide_title=r.HideTitle,expanded_h=r.ExpandedH}));}
        public string Image(string id){return Get("image:"+id);}
        public void SetImage(string id,string data){Set("image:"+id,data);}
        public void Dispose(){if(db!=IntPtr.Zero){sqlite3_close(db);db=IntPtr.Zero;}}
    }
    public sealed class PullResult { public string user{get;set;} public string plugin{get;set;} public Note[] notes{get;set;} public string next{get;set;} }
    public sealed class PutResult { public string status{get;set;} public Note note{get;set;} }
    sealed class Envelope<T> { public T result{get;set;} public bool queued{get;set;} }
    public sealed class CliClient {
        readonly string exe,plugin;
        public CliClient(string path,string pluginId){exe=String.IsNullOrWhiteSpace(path)?"nexttodo.exe":path;plugin=pluginId;}
        // Standard Windows argv quoting; no shell or PowerShell invocation.
        internal static string Quote(string s){var b=new StringBuilder("\"");int slashes=0;foreach(char c in s){if(c=='\\'){slashes++;continue;}if(c=='\"'){b.Append('\\',slashes*2+1).Append(c);slashes=0;}else{b.Append('\\',slashes).Append(c);slashes=0;}}return b.Append('\\',slashes*2).Append('"').ToString();}
        T Invoke<T>(string action,object args){string line=String.Join(" ",new[]{"--json","plugin-run",Quote(plugin),Quote(action),Quote(Json.Write(args))});if(line.Length>30000)throw new IOException("便签超过 CLI 单次传输长度；已保存在本机。");var start=new ProcessStartInfo{FileName=exe,Arguments=line,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};using(var p=Process.Start(start)){var output=p.StandardOutput.ReadToEndAsync();var error=p.StandardError.ReadToEndAsync();if(!p.WaitForExit(38000)){try{p.Kill();}catch{}throw new TimeoutException("NextTodo 未在 38 秒内响应");}Task.WaitAll(output,error);if(p.ExitCode!=0){string detail=System.Text.RegularExpressions.Regex.Replace(error.Result??"",@"(?i)(Bearer\s+|token\s*[=:]\s*)[^\s,]+","$1[redacted]").Replace('\r',' ').Replace('\n',' ').Trim();if(detail.Length>300)detail=detail.Substring(0,300)+"...";throw new IOException("CLI request failed (exit code "+p.ExitCode+"). "+(detail.Length>0?detail:"Check authorization, enabled plugin, and NextTodo running."));}var data=Json.Read<Envelope<T>>(output.Result);if(data==null||data.queued||data.result==null)throw new IOException("NextTodo 未返回插件动作结果");return data.result;}}
        public Task<PullResult> Pull(string after){return Task.Run(()=>Invoke<PullResult>("notes_pull",new {after=after??""}));}
        internal static Dictionary<string,object> PutArgs(Note note,string basis,string user,string pluginId){var args=new Dictionary<string,object>{{"note",note.AsV5()},{"expected_user",user},{"expected_plugin",pluginId}};if(!String.IsNullOrEmpty(basis))args["base_rev"]=basis;return args;}
        public Task<PutResult> Put(Note note,string basis,string user,string pluginId){var args=PutArgs(note,basis,user,pluginId);return Task.Run(()=>Invoke<PutResult>("note_put",args));}
        public Task<ImageResult> GetImage(string asset,int start){return Task.Run(()=>Invoke<ImageResult>("image_get",new{asset=asset,start=start}));}
        public Task<StatusResult> PutImage(ImageChunk chunk,string user,string pluginId){return Task.Run(()=>Invoke<StatusResult>("image_put",new{chunk=chunk,expected_user=user,expected_plugin=pluginId}));}
        public Task<TagResult> PullTags(){return Task.Run(()=>Invoke<TagResult>("tags_pull",new{}));}
        public Task<TagEntry> PutTag(TagEntry entry,string user,string pluginId){return Task.Run(()=>Invoke<TagEntry>("tag_put",new{entry=entry,expected_user=user,expected_plugin=pluginId}));}
        public Task<TemplateResult> PullTemplates(){return Task.Run(()=>Invoke<TemplateResult>("templates_pull",new{}));}
        public Task<StyleEntry> PutTemplate(StyleEntry entry,string user,string pluginId){var clean=new StyleEntry{id=entry.id,name=entry.name,style=entry.style.Copy(),rev=entry.rev,updated_at=entry.updated_at};clean.style.hide_title=false;return Task.Run(()=>Invoke<StyleEntry>("template_put",new{entry=clean,expected_user=user,expected_plugin=pluginId}));}
    }
    public sealed class NoteCollection {
        public readonly Dictionary<string,Row> Rows;
        readonly Store store;
        public NoteCollection(Store s){store=s;Rows=s.All().ToDictionary(r=>r.Note.id);}
        public void Persist(Row r){store.Save(r);Rows[r.Note.id]=r;}
        public Row Create(string title="新便签",string body="",string color="blue") {var r=new Row{Note=Note.New(title,body,color),Pending=true};Persist(r);return r;}
        public void Edit(Row r,string title,string body,string color,bool deleted){r.Note.Edit(title,body,color,deleted);r.Pending=true;Persist(r);}
        public void EditRich(Row r,string title,ContentBlock[] blocks,NoteStyle style,long reminder,string color,bool deleted){var n=r.Note.Copy();n.EditRich(title,blocks,style,reminder,color,deleted);r.Note=n;r.Pending=true;Persist(r);}
        public void Flags(Row r,bool? archive,bool? pin){var n=r.Note.AsV5();if(archive.HasValue)n.archived=archive.Value;if(pin.HasValue)n.pinned=pin.Value;n.rev=Guid.NewGuid().ToString();n.updated_at=Note.Now();r.Note=n;r.Pending=true;if(n.archived||n.trashed)r.Visible=false;Persist(r);}
        public void SetTag(Row r,string tag){var n=r.Note.AsV5();n.tag_id=tag??"";n.rev=Guid.NewGuid().ToString();n.updated_at=Note.Now();r.Note=n;r.Pending=true;Persist(r);}
        public void Trash(Row r,bool trash){var n=r.Note.AsV5();n.trashed=trash;n.trashed_at=trash?Note.Now():0;n.rev=Guid.NewGuid().ToString();n.updated_at=Note.Now();r.Note=n;r.Pending=true;if(trash)r.Visible=false;Persist(r);}
        public void Purge(Row r){if(!r.Note.trashed)throw new InvalidOperationException("请先移到回收站");var n=r.Note.AsV5();n.deleted=true;n.Scrub();n.rev=Guid.NewGuid().ToString();n.updated_at=Note.Now();r.Note=n;r.Pending=true;r.Visible=false;Persist(r);}
        public int Merge(Note remote){Row local;if(!Rows.TryGetValue(remote.id,out local)){Persist(new Row{Note=remote,BaseRev=remote.rev,Pending=false,Visible=false,HideTitle=remote.v<4&&remote.style!=null&&remote.style.hide_title});return 0;}if(local.Note.rev==remote.rev){local.BaseRev=remote.rev;local.Pending=false;Persist(local);return 0;}if(local.Pending&&local.BaseRev==remote.rev)return 0;
            int conflict=0;if(local.Pending){if(!local.Note.deleted){var title=local.Note.DisplayTitle();if(title.Length>91)title=title.Substring(0,91);var copy=local.Clone();copy.Note=local.Note.Duplicate(title+"（冲突副本）");copy.Note.reminder=0;copy.BaseRev="";copy.Pending=true;copy.X+=22;copy.Y+=22;Persist(copy);}conflict=1;}
            local.Note=remote;local.BaseRev=remote.rev;local.Pending=false;if(remote.deleted||remote.archived||remote.trashed)local.Visible=false;Persist(local);return conflict;}
        public void Ack(string id,string sentRev,Note accepted){Row local;if(!Rows.TryGetValue(id,out local))return;if(local.Note.rev==sentRev){local.Note=accepted;local.Pending=false;if(accepted.archived||accepted.deleted||accepted.trashed)local.Visible=false;} // More typing during sync stays dirty; its new base is the accepted revision.
            local.BaseRev=accepted.rev;Persist(local);}
        public int RemoteMissing(Row row){if(!row.Note.deleted){var copy=row.Clone();var title=row.Note.DisplayTitle();if(title.Length>91)title=title.Substring(0,91);copy.Note=row.Note.Duplicate(title+"（恢复副本）");copy.Note.reminder=0;copy.BaseRev="";copy.Pending=true;copy.X+=22;copy.Y+=22;Persist(copy);}row.Note.deleted=true;row.Visible=false;row.Pending=false;Persist(row);return 1;}
    }
}
