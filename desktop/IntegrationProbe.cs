using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace StickyNotes {
    // Only the explicitly isolated test-plugin ID is accepted. The real user's plugin is never touched.
    static class IntegrationProbe {
        public static int VerifyPull(string path,string cli,string plugin){try{
            if(plugin!="file/starwish-note-v2-test")throw new Exception("Refusing a non-test plugin ID.");
            var client=new CliClient(cli,plugin);var remote=client.Pull("").GetAwaiter().GetResult();if(remote.plugin!=plugin)throw new Exception("Unexpected test identity");
            using(var store=new Store(path)){var collection=new NoteCollection(store);var row=collection.Rows.Values.First(r=>!r.Note.deleted);var before=row.Note.rev;var changed=remote.notes.First(n=>n.id==row.Note.id);if(changed.rev==before||changed.style.opacity!=37||changed.blocks[1].@checked)throw new Exception("Remote update was not received");if(collection.Merge(changed)!=0||row.Pending||row.Note.rev!=changed.rev||row.Note.style.opacity!=37||row.Note.blocks[1].@checked)throw new Exception("Remote-to-desktop merge failed");if(String.IsNullOrEmpty(store.Image(row.Note.blocks[2].images[0].asset)))throw new Exception("Image cache lost during merge");}
            File.WriteAllText(path+".pull-result","PASS: remote-to-Windows rich note merge, checklist and appearance update, image cache preserved.",System.Text.Encoding.UTF8);return 0;
        }catch(Exception e){File.WriteAllText(path+".pull-result",e.ToString(),System.Text.Encoding.UTF8);return 1;}}
        public static int Run(string path,string cli,string plugin){try{
            if(plugin!="file/starwish-note-v2-test")throw new Exception("Refusing a non-test plugin ID.");
            var client=new CliClient(cli,plugin);var identity=client.Pull("").GetAwaiter().GetResult();if(identity.plugin!=plugin||String.IsNullOrEmpty(identity.user))throw new Exception("Unexpected test plugin identity");
            using(var store=new Store(path)){
                var collection=new NoteCollection(store);var r=collection.Create("Integration probe","legacy text","green");var n=r.Note.AsV5();
                var pixels=new byte[256*256*3];new Random(1234).NextBytes(pixels);var bitmap=BitmapSource.Create(256,256,96,96,PixelFormats.Rgb24,null,pixels,256*3);var encoder=new JpegBitmapEncoder{QualityLevel=75};encoder.Frames.Add(BitmapFrame.Create(bitmap));string image;using(var mem=new MemoryStream()){encoder.Save(mem);image=Convert.ToBase64String(mem.ToArray());}
                var asset=Guid.NewGuid().ToString();store.SetImage(asset,image);int total=(image.Length+PictureTools.ChunkSize-1)/PictureTools.ChunkSize;if(total<2||total>PictureTools.MaxChunks)throw new Exception("Probe image chunk count: "+total);
                for(int i=0;i<total;i++){int offset=i*PictureTools.ChunkSize;var chunk=new ImageChunk{asset=asset,index=i,total=total,data=image.Substring(offset,Math.Min(PictureTools.ChunkSize,image.Length-offset))};if(client.PutImage(chunk,identity.user,plugin).GetAwaiter().GetResult().status!="ok")throw new Exception("Image upload failed");}
                var text=ContentBlock.New("text","Rich text 中文");text.bold=true;text.italic=true;text.underline=true;text.font="Arial";text.color="#123456";text.size=23;text.align="center";var check=ContentBlock.New("check","Checklist item");check.@checked=true;var picture=ContentBlock.New("text","FirstLast");var img=picture.InsertPicture(0,5,asset);img.width=55;img.caption="Test image";picture.archived=true;n.style.background="#123ABC";n.style.opacity=55;n.style.blur=65;n.style.radius=16;n.style.shadow=30;n.style.hide_title=true;long reminder=Note.Now()+3600000;
                collection.EditRich(r,n.title,new[]{text,check,picture},n.style,reminder,n.color,false);Note sent=r.Note.Copy();var put=client.Put(sent,null,identity.user,plugin).GetAwaiter().GetResult();if(put.status!="ok")throw new Exception("Note write failed");collection.Ack(sent.id,sent.rev,put.note);
                var page=client.Pull("").GetAwaiter().GetResult();var found=page.notes.First(x=>x.id==sent.id);if(found.v!=5||found.style.opacity!=55||found.style.blur!=65||found.blocks.Length!=3||!found.blocks[0].bold||!found.blocks[1].@checked||found.blocks[2].images[0].asset!=asset||found.blocks[2].images[0].width!=55||found.blocks[2].images[0].at!=5||!found.blocks[2].archived||found.reminder!=reminder)throw new Exception("Roundtrip lost V2 data");
                var remote=client.GetImage(asset,0).GetAwaiter().GetResult();var chunks=new List<string>(remote.chunks);while(remote.next.HasValue){remote=client.GetImage(asset,remote.next.Value).GetAwaiter().GetResult();chunks.AddRange(remote.chunks);}if(String.Join("",chunks)!=image)throw new Exception("Image download differs");
                var template=new StyleEntry{id="default",rev=Guid.NewGuid().ToString(),name="Probe default",style=n.style,updated_at=Note.Now()};var ack=client.PutTemplate(template,identity.user,plugin).GetAwaiter().GetResult();if(ack.rev!=template.rev||!client.PullTemplates().GetAwaiter().GetResult().templates.Any(t=>t.id==template.id&&t.style.background=="#123ABC"))throw new Exception("Template sync failed");
                if(r.Pending||store.All().First(x=>x.Note.id==sent.id).Note.blocks.Length!=3)throw new Exception("SQLite V3 roundtrip failed");
            }
            File.WriteAllText(path+".result","PASS: real NextTodo CLI, mixed content, text formatting, checklist, image chunks, style/opacity/blur parameter, reminder timestamp, template, local acknowledgment",System.Text.Encoding.UTF8);return 0;
        }catch(Exception e){File.WriteAllText(path+".result",e.ToString(),System.Text.Encoding.UTF8);return 1;}}
    }
}
