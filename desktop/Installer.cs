using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace StickyNotesSetup {
    static class InstallCore {
        public const string AppName = "StarwishNote.exe";
        public const string ProductKey = @"Software\StarwishNote";
        public const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public const string RunName = "StarwishNote";
        public static byte[] Payload() {
            using (var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("StarwishNotePayload.exe")) {
                if(s==null)throw new InvalidDataException("Installation payload missing.");
                using(var b=new MemoryStream()){s.CopyTo(b);return b.ToArray();}
            }
        }
        public static string Digest(byte[] bytes){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");}
        public static string DefaultDirectory(){return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","StarwishNote");}
        public static string RecordedDirectory(){using(var k=Registry.CurrentUser.OpenSubKey(ProductKey)){return k==null?"":Convert.ToString(k.GetValue("InstallDirectory",""));}}
        public static bool StartupEnabled(){using(var k=Registry.CurrentUser.OpenSubKey(RunKey)){return k!=null&&k.GetValue(RunName)!=null;}}
        public static string Normalize(string input){
            string p=(input??"").Trim().Trim('"');
            if(p.Length==0||!Path.IsPathRooted(p)||p.StartsWith(@"\\")||p.Length<3||p[1]!=':'||p[2]!='\\')throw new IOException("请选择本机磁盘上的完整安装目录。");
            return Path.GetFullPath(p);
        }
        public static bool SamePath(string a,string b){if(String.IsNullOrEmpty(a)||String.IsNullOrEmpty(b))return false;return String.Equals(Path.GetFullPath(a).TrimEnd('\\'),Path.GetFullPath(b).TrimEnd('\\'),StringComparison.OrdinalIgnoreCase);}
        public static string InstallFiles(string directory,string previousDirectory,byte[] payload){
            string dir=Normalize(directory), target=Path.Combine(dir,AppName);
            if(payload.Length<2||payload[0]!=0x4d||payload[1]!=0x5a)throw new InvalidDataException("Invalid executable payload.");
            if(File.Exists(target)){
                if(Digest(File.ReadAllBytes(target))==Digest(payload))return target;
                if(!SamePath(dir,previousDirectory))throw new IOException("目标目录已存在不同的 StarwishNote.exe；请选择其他目录，以免覆盖无关文件。");
            }
            Directory.CreateDirectory(dir);
            string temp=Path.Combine(dir,".StarwishNote-"+Guid.NewGuid().ToString("N")+".tmp");
            try{
                File.WriteAllBytes(temp,payload);
                if(Digest(File.ReadAllBytes(temp))!=Digest(payload))throw new IOException("文件校验失败。");
                if(File.Exists(target)){
                    if(!SamePath(dir,previousDirectory))throw new IOException("目标文件已存在，未覆盖。");
                    try{File.Replace(temp,target,null);}
                    catch(UnauthorizedAccessException){ReplaceWithBackup(temp,target);}
                    catch(IOException){ReplaceWithBackup(temp,target);}
                }else File.Move(temp,target);
                return target;
            }finally{if(File.Exists(temp))File.Delete(temp);}
        }
        // Some drives or sandboxed contexts have no ReplaceFile support. Try a same-directory
        // rename with rollback instead, without deleting the old program before the new one is ready.
        static void ReplaceWithBackup(string temp,string target){
            if(!File.Exists(temp)||!File.Exists(target))throw new IOException("升级文件状态发生变化，未尝试覆盖。");
            string backup=target+"."+Guid.NewGuid().ToString("N")+".bak";
            File.Move(target,backup);
            try{File.Move(temp,target);}
            catch(Exception ex){try{if(!File.Exists(target))File.Move(backup,target);}catch(Exception rollback){throw new IOException("升级未完成，旧程序保存在："+backup+"；"+rollback.Message,ex);}throw;}
            try{File.Delete(backup);}catch{ /* Preserve a recoverable old copy if cleaning it is forbidden. */ }
        }
        public static bool CompanionRunning(){try{using(var m=Mutex.OpenExisting(@"Local\StarwishNote")){return true;}}catch(WaitHandleCannotBeOpenedException){return false;}}
        public static void Register(string target,bool startup){
            using(var k=Registry.CurrentUser.CreateSubKey(ProductKey)){k.SetValue("InstallDirectory",Path.GetDirectoryName(target));}
            using(var k=Registry.CurrentUser.CreateSubKey(RunKey)){if(startup)k.SetValue(RunName,"\""+target+"\" --tray");else k.DeleteValue(RunName,false);}
        }
        [System.Runtime.InteropServices.DllImport("shell32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)] static extern void SHChangeNotify(uint eventId,uint flags,string item1,IntPtr item2);
        static void RefreshIcon(string path){try{SHChangeNotify(0x00002000,5,path,IntPtr.Zero);}catch{}}
        public static void CreateShortcut(string target){RefreshIcon(target);
            // A conventional per-user Start menu shortcut, avoiding a separate launcher.
            var type=Type.GetTypeFromProgID("WScript.Shell");if(type==null)return;
            object shell=Activator.CreateInstance(type);try{
                string programs=Environment.GetFolderPath(Environment.SpecialFolder.Programs);
                Directory.CreateDirectory(programs);string link=Path.Combine(programs,"Starwish Note.lnk");
                object shortcut=type.InvokeMember("CreateShortcut",BindingFlags.InvokeMethod,null,shell,new object[]{link});
                try{var t=shortcut.GetType();t.InvokeMember("TargetPath",BindingFlags.SetProperty,null,shortcut,new object[]{target});t.InvokeMember("WorkingDirectory",BindingFlags.SetProperty,null,shortcut,new object[]{Path.GetDirectoryName(target)});t.InvokeMember("Description",BindingFlags.SetProperty,null,shortcut,new object[]{"NextTodo 星愿便签"});t.InvokeMember("IconLocation",BindingFlags.SetProperty,null,shortcut,new object[]{target+",0"});t.InvokeMember("Save",BindingFlags.InvokeMethod,null,shortcut,null);RefreshIcon(link);}finally{System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shortcut);}
            }finally{System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell);}
        }
    }
    sealed class SetupWindow:Window {
        readonly TextBox directory;readonly CheckBox startup,launch;readonly TextBlock status;readonly Button install;
        string target;bool installed;
        public SetupWindow(){
            Title="NextTodo · 星愿便签安装";Width=560;SizeToContent=SizeToContent.Height;MinWidth=465;ResizeMode=ResizeMode.NoResize;WindowStartupLocation=WindowStartupLocation.CenterScreen;Background=Brushes.White;FontFamily=new FontFamily("Segoe UI, Microsoft YaHei UI");
            var panel=new StackPanel{Margin=new Thickness(28)};Content=panel;
            panel.Children.Add(new TextBlock{Text="安装星愿便签",FontSize=26,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,10)});
            panel.Children.Add(new TextBlock{Text="为 NextTodo 提供独立的 Windows 星愿便签窗口。无需管理员权限，可自定义程序安装位置。",TextWrapping=TextWrapping.Wrap,Foreground=Brushes.DimGray,FontSize=14,Margin=new Thickness(0,0,0,20)});
            panel.Children.Add(new TextBlock{Text="安装目录",FontWeight=FontWeights.SemiBold,FontSize=14});
            var r=new DockPanel{Margin=new Thickness(0,8,0,18)};panel.Children.Add(r);
            var browse=new Button{Content="浏览…",Padding=new Thickness(12,6,12,6),Margin=new Thickness(8,0,0,0)};DockPanel.SetDock(browse,Dock.Right);r.Children.Add(browse);
            string old=InstallCore.RecordedDirectory();directory=new TextBox{Text=String.IsNullOrEmpty(old)?InstallCore.DefaultDirectory():old,Padding=new Thickness(6),VerticalContentAlignment=VerticalAlignment.Center,FontSize=13};r.Children.Add(directory);
            browse.Click+=(s,e)=>{using(var dialog=new Forms.FolderBrowserDialog{Description="选择星愿便签安装目录",ShowNewFolderButton=true}){try{if(Directory.Exists(directory.Text))dialog.SelectedPath=directory.Text;}catch{}if(dialog.ShowDialog()==Forms.DialogResult.OK)directory.Text=dialog.SelectedPath;}};
            startup=new CheckBox{Content="登录 Windows 时自动启动",IsChecked=String.IsNullOrEmpty(old)||InstallCore.StartupEnabled(),Margin=new Thickness(0,0,0,12),FontSize=14};panel.Children.Add(startup);
            launch=new CheckBox{Content="安装完成后运行星愿便签",IsChecked=true,Margin=new Thickness(0,0,0,16),FontSize=14};panel.Children.Add(launch);
            panel.Children.Add(new TextBlock{Text="原有便签数据保持不变。安装后在开始菜单可找到星愿便签。",TextWrapping=TextWrapping.Wrap,Foreground=Brushes.DimGray,Margin=new Thickness(0,0,0,15)});
            status=new TextBlock{TextWrapping=TextWrapping.Wrap,FontSize=13,Foreground=Brushes.DarkSlateGray,Margin=new Thickness(0,0,0,15)};panel.Children.Add(status);
            var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};panel.Children.Add(actions);
            var cancel=new Button{Content="取消 / 关闭",Padding=new Thickness(15,8,15,8),Margin=new Thickness(0,0,10,0)};cancel.Click+=(s,e)=>Close();actions.Children.Add(cancel);
            install=new Button{Content="安装",Padding=new Thickness(20,8,20,8),Background=new SolidColorBrush(Color.FromRgb(49,94,120)),Foreground=Brushes.White,FontWeight=FontWeights.SemiBold};install.Click+=(s,e)=>{if(installed)Close();else Install();};actions.Children.Add(install);
        }
        void Install(){
            install.IsEnabled=false;status.Foreground=Brushes.DarkSlateGray;status.Text="正在安装…";
            try{
                if(InstallCore.CompanionRunning())throw new IOException("星愿便签正在运行。请从系统托盘退出便签程序，再点击安装。");
                target=InstallCore.InstallFiles(directory.Text,InstallCore.RecordedDirectory(),InstallCore.Payload());
                InstallCore.Register(target,startup.IsChecked==true);
                string warning="";try{InstallCore.CreateShortcut(target);}catch(Exception ex){warning="\n开始菜单快捷方式创建失败："+ex.Message;}
                status.Text="安装成功：\n"+target+warning;
                directory.IsReadOnly=true;startup.IsEnabled=false;launch.IsEnabled=false;installed=true;install.Content="完成";install.IsEnabled=true;
                if(launch.IsChecked==true){try{Process.Start(new ProcessStartInfo{FileName=target,WorkingDirectory=Path.GetDirectoryName(target),UseShellExecute=true});}catch(Exception ex){status.Text+="\n自动启动失败，请从安装目录打开程序："+ex.Message;}}
                return;
            }catch(Exception ex){status.Foreground=Brushes.Firebrick;status.Text="安装未完成："+ex.Message;install.IsEnabled=true;}
        }
    }
    public static class Program {
        [STAThread] public static int Main(string[] args){
            if(args.Length==2&&args[0]=="--self-test")return SelfTest(args[1]);
            try{var app=new Application();app.Run(new SetupWindow());return 0;}catch(Exception e){MessageBox.Show(e.Message,"安装失败");return 1;}
        }
        static int SelfTest(string path){try{
            // Test file copying only, never write registry or start a process.
            string dir=Path.Combine(path,"custom directory 便签");Directory.CreateDirectory(dir);string oldCompanion=Path.Combine(dir,"StickyNotes.exe");var sentinel=new byte[]{1,2,3,4};File.WriteAllBytes(oldCompanion,sentinel);var payload=InstallCore.Payload();
            string target=InstallCore.InstallFiles(dir,"",payload);if(!File.ReadAllBytes(target).SequenceEqual(payload))throw new Exception("Payload mismatch");
            if(InstallCore.InstallFiles(dir,"",payload)!=target)throw new Exception("Idempotent installation failed");
            var changed=(byte[])payload.Clone();changed[changed.Length-1]^=1;
            bool refused=false;try{InstallCore.InstallFiles(dir,"",changed);}catch(IOException){refused=true;}if(!refused||!File.ReadAllBytes(target).SequenceEqual(payload))throw new Exception("Unrelated file overwrite guard failed");
            InstallCore.InstallFiles(dir,dir,changed);if(!File.ReadAllBytes(target).SequenceEqual(changed))throw new Exception("Upgrade failed");
            InstallCore.InstallFiles(dir,dir,payload);
            if(!File.ReadAllBytes(oldCompanion).SequenceEqual(sentinel))throw new Exception("Old plugin was overwritten");File.Delete(oldCompanion);File.WriteAllText(Path.Combine(path,"installer.result"),"PASS: embedded EXE, custom Unicode directory, idempotence, overwrite guard, upgrade, old companion coexistence.");return 0;
        }catch(Exception ex){File.WriteAllText(Path.Combine(path,"installer.result"),ex.ToString());return 1;}}
    }
}
