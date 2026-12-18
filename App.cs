using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Threading;
using System.Reflection;
using System.Threading.Tasks;
using System.Diagnostics;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

class Kero : Form {
 static bool personal;
 static string account {get{return personal?"个人 Canvas":"AACC 学校";}}
 string CanvasOrigin="https://aacc.instructure.com";
 string config=Path.Combine(dir,"origin.txt");
 static string ParseOrigin(string input){
  input=input.Trim();
  if(!input.Contains("://"))input="https://"+input;
  Uri u;
  if(!Uri.TryCreate(input,UriKind.Absolute,out u)||u.Scheme!="https"||u.UserInfo!=""||!u.IsDefaultPort||
     u.HostNameType!=UriHostNameType.Dns||!u.Host.Contains(".")||u.IsLoopback||
     u.Host=="login.microsoftonline.com"||u.Host=="accounts.google.com")return "";
  return "https://"+u.IdnHost;
 }
 void SwitchAccount(){
  if(test)return;
  System.Diagnostics.Process.Start(Application.ExecutablePath,personal?"--school":"--personal");
 }
 string Dashboard(){
  return Read("home.html").Replace("__VERSION__",Updates.Label).Replace("__VIEWS__",Read("views.js")).Replace("__PERSONAL__",personal?"true":"false").Replace("__HOST__",CanvasOrigin==""?"":new Uri(CanvasOrigin).IdnHost);
 }
 void Configure(string input){
  if(!personal)return;
  string next=ParseOrigin(input);
  if(next==""){MessageBox.Show("请填入 Canvas 课程网站的 HTTPS 网址，不能使用微软或 Google 登录页。");return;}
  if(next!=CanvasOrigin){
   if(CanvasOrigin!="" && MessageBox.Show("切换到 "+next+"？旧网站的登录记录仍保留在个人窗口，可通过清除登录移除。","个人 Canvas",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
   syncing=false;ready=false;File.Delete(marker);
   web.CoreWebView2.Navigate("about:blank");
   CanvasOrigin=next;File.WriteAllText(config,next);
   home.NavigateToString(Dashboard());
  }
 }
 static bool test;
 static EventWaitHandle show;
 static string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"KeroCanvas");
 WebView2 home=new WebView2(), web=new WebView2();
 Panel online=new Panel();
 Label address=new Label();
 NotifyIcon tray=new NotifyIcon();
 bool closing, syncing, ready;
 string marker=Path.Combine(dir,"connected");
 static string Read(string file){using(var stream=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(file)))return stream.ReadToEnd();}
 [STAThread] static void Main(string[] args){
  test=args.Length>0 && args[0]=="--test";
  personal=Array.IndexOf(args,"--personal")>=0;
  if(test)dir=Path.Combine(dir,"test");
  if(personal)dir=Path.Combine(dir,"Personal");
  int pid;
  if(args.Length>=2 && args[0]=="--relaunch" && int.TryParse(args[1],out pid)){
   try{Process.GetProcessById(pid).WaitForExit(15000);}catch(ArgumentException){}
  }
  bool first;
  show=new EventWaitHandle(false,EventResetMode.AutoReset,"Local\\KeroCanvasAACC"+test+(personal?"Personal":""),out first);
  if(!first){show.Set();return;}
  Application.EnableVisualStyles();
  Application.SetCompatibleTextRenderingDefault(false);
  Application.Run(new Kero());
 }
 void Restore(){Show();if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;Activate();CheckUpdates(false);}
 EventWaitHandle restart;
 bool checking, restarting;
 string UpdateKey(bool role){
  return @"Local\KeroRestart"+Updates.Hash(System.Text.Encoding.UTF8.GetBytes(Application.ExecutablePath.ToUpperInvariant()))+role;
 }
 void Relaunch(){
  if(restarting||closing)return;
  restarting=true;
  try{
   Process.Start(Application.ExecutablePath,"--relaunch "+Process.GetCurrentProcess().Id+(personal?" --personal":" --school"));
   ExitApp();
  }catch(Exception ex){
   restarting=false;
   MessageBox.Show("新版已安装，请退出并重新打开软件。\n"+ex.Message);
  }
 }
 async void CheckUpdates(bool manual){
  if(test||closing||restarting)return;
  if(checking){if(manual)MessageBox.Show(this,"正在检查更新，请稍候。");return;}
  checking=true;
  bool owner;
  using(var gate=new EventWaitHandle(false,EventResetMode.ManualReset,@"Local\KeroCanvasUpdating",out owner)){
   try{
    if(!owner){
     if(manual)MessageBox.Show(this,"另一个账号正在检查更新。","Kero Canvas");
     return;
    }
    var latest=await Task.Run(()=>Updates.Latest());
    if(closing||(!manual&&!Visible))return;
    var version=Updates.Parse(latest.tag_name);
    if(version<=Updates.Current){
     if(manual)MessageBox.Show(this,"当前已是最新版本 "+Updates.Label,"Kero Canvas");
     return;
    }
    string prompt=Updates.Label+"  →  "+latest.tag_name+"\n\n更新会重新打开此安装目录下的学校和个人窗口，请先保存未提交的内容。\n\n现在下载并重启吗？";
    if(MessageBox.Show(this,prompt,"Kero Canvas 有新版本",MessageBoxButtons.YesNo,MessageBoxIcon.Information)!=DialogResult.Yes)return;
    manual=true;
    string root=Application.StartupPath;
    if(!String.Equals(Path.GetFileName(Application.ExecutablePath),Updates.AppFile,StringComparison.OrdinalIgnoreCase))
     throw new IOException("请将程序文件名恢复为 "+Updates.AppFile);
    Text="Kero Canvas · 正在下载并校验 "+latest.tag_name;
    Enabled=false;
    byte[] bytes=await Task.Run(()=>Updates.Download(latest));
    if(closing)return;
    Text="Kero Canvas · 正在安装 "+latest.tag_name;
    Updates.Install(root,bytes,version);
    EventWaitHandle peer;
    if(EventWaitHandle.TryOpenExisting(UpdateKey(!personal),out peer)){
     using(peer)peer.Set();
    }
    Relaunch();
   }catch(Exception ex){
    if(manual&&!closing)MessageBox.Show(this,"更新失败，请稍后重试。请确认安装目录可写。\n"+ex.Message,"Kero Canvas");
   }finally{
    checking=false;
    if(!closing){Enabled=true;Text="Kero Canvas  ·  "+account+"  ·  "+Updates.Label;}
   }
  }
 }
 void ExitApp(){closing=true;Close();}
 void ButtonFor(FlowLayoutPanel bar,string name,Action click){
  var b=new Button(){Text=name,AutoSize=true,Height=32,FlatStyle=FlatStyle.Flat,BackColor=Color.White,ForeColor=Color.DarkSlateGray};
  b.FlatAppearance.BorderSize=0;b.Click+=(s,e)=>click();bar.Controls.Add(b);
 }
 void Open(string path){if(CanvasOrigin==""){syncing=false;home.BringToFront();home.CoreWebView2.ExecuteScriptAsync("editSite()");return;}online.BringToFront();web.CoreWebView2.Navigate(CanvasOrigin+path);}
 void Sync(){syncing=true;Open("/");}
 async void Clear(){
  if(MessageBox.Show("仅清除「"+account+"」的登录状态和网站数据？另一个账号不受影响。未提交的内容可能丢失。","Kero Canvas",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
  syncing=false;ready=false;File.Delete(marker);web.CoreWebView2.Navigate("about:blank");
  await web.CoreWebView2.Profile.ClearBrowsingDataAsync();
  home.NavigateToString(Dashboard());home.BringToFront();
 }
 public Kero(){
  Text="Kero Canvas  ·  "+account+"  ·  "+Updates.Label;Size=new Size(1200,820);MinimumSize=new Size(850,620);StartPosition=FormStartPosition.CenterScreen;
  Font=new Font("Microsoft YaHei UI",9);
  home.Dock=web.Dock=online.Dock=DockStyle.Fill;
  var bar=new FlowLayoutPanel(){Dock=DockStyle.Top,Height=46,Padding=new Padding(4),BackColor=Color.White,WrapContents=false};
  ButtonFor(bar,"Kero 首页",()=>{syncing=false;home.BringToFront();});
  ButtonFor(bar,personal?"打开学校":"打开个人",SwitchAccount);
  ButtonFor(bar,"后退",()=>{if(web.CanGoBack)web.GoBack();});
  ButtonFor(bar,"刷新",()=>web.Reload());
  ButtonFor(bar,"同步课程",Sync);
  ButtonFor(bar,"清除登录",Clear);
  address.AutoSize=true;address.Margin=new Padding(12,10,0,0);bar.Controls.Add(address);
  online.Controls.Add(web);online.Controls.Add(bar);Controls.Add(home);Controls.Add(online);home.BringToFront();
  tray.Icon=Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);tray.Text=Text;tray.Visible=!test;
  tray.ContextMenuStrip=new ContextMenuStrip();
  tray.ContextMenuStrip.Items.Add("打开 "+account,null,(s,e)=>Restore());
  tray.ContextMenuStrip.Items.Add("退出 "+account,null,(s,e)=>ExitApp());
  tray.DoubleClick+=(s,e)=>Restore();
  FormClosing+=(s,e)=>{if(!closing && !test && e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();tray.ShowBalloonTip(2000,"Kero Canvas","已最小化到托盘，右键可完全退出。",ToolTipIcon.Info);}};
  FormClosed+=(s,e)=>tray.Dispose();
  ThreadPool.RegisterWaitForSingleObject(show,(s,t)=>BeginInvoke((Action)Restore),null,-1,false);
  if(!test){
   restart=new EventWaitHandle(false,EventResetMode.AutoReset,UpdateKey(personal));
   ThreadPool.RegisterWaitForSingleObject(restart,(s,t)=>BeginInvoke((Action)Relaunch),null,-1,true);
   tray.ContextMenuStrip.Items.Insert(1,new ToolStripMenuItem("检查更新 · "+Updates.Label,null,(s,e)=>{Show();Activate();CheckUpdates(true);}));
  }
  Shown+=Init;
 }
 async void Init(object sender,EventArgs args){
  try{
   Directory.CreateDirectory(dir);
   if(personal)CanvasOrigin=File.Exists(config)?ParseOrigin(File.ReadAllText(config)):"";
   var options=new CoreWebView2EnvironmentOptions {
    ScrollBarStyle=CoreWebView2ScrollbarStyle.FluentOverlay
   };
   var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(dir,"Profile"),options);
   await home.EnsureCoreWebView2Async(env);await web.EnsureCoreWebView2Async(env);
   var c=web.CoreWebView2;
   c.Settings.IsPasswordAutosaveEnabled=false;
   c.SourceChanged+=(s,e)=>{var u=new Uri(c.Source);address.Text=u.Scheme=="https"?u.GetLeftPart(UriPartial.Authority):"";};
   c.NavigationStarting+=(s,e)=>{if(!e.Uri.StartsWith("https://") && e.Uri!="about:blank")e.Cancel=true;};
   c.WebMessageReceived+=(s,e)=>{
    if(!e.Source.StartsWith(CanvasOrigin+"/") || !c.Source.StartsWith(CanvasOrigin+"/"))return;
    var json=e.WebMessageAsJson;
    if(ready && json.StartsWith("{\"detail\":")){home.CoreWebView2.PostWebMessageAsJson(json);return;}
    if(!syncing || !json.StartsWith("{\"kero\":true,"))return;
    syncing=false;ready=true;File.WriteAllText(marker,"1");
    home.CoreWebView2.PostWebMessageAsJson(json);home.BringToFront();
   };
   c.NavigationCompleted+=async(s,e)=>{
    if(!e.IsSuccess || !c.Source.StartsWith(CanvasOrigin+"/"))return;
    var path=new Uri(c.Source).AbsolutePath;
    if(path!="/" && path!="/dashboard")return;
    if(syncing)try{await c.ExecuteScriptAsync(Read("sync.js").Replace("https://aacc.instructure.com",CanvasOrigin));}catch(InvalidOperationException){}
   };
   var h=home.CoreWebView2;
   h.NavigationStarting+=(s,e)=>{if(e.Uri!="about:blank" && !e.Uri.StartsWith("data:text/html"))e.Cancel=true;};
   h.WebMessageReceived+=async(s,e)=>{
    string msg=e.TryGetWebMessageAsString();
    if(System.Text.RegularExpressions.Regex.IsMatch(msg,@"^read:(inbox|(work|news|modules|thread):[0-9]+|task:[0-9]+:[0-9]+)\z")){
     string key=msg.Substring(5);
     if(ready && c.Source.StartsWith(CanvasOrigin+"/")){
      try{await c.ExecuteScriptAsync(Read("details.js")+"('"+CanvasOrigin+"','"+key+"')");return;}
      catch(InvalidOperationException){}
     }
     h.PostWebMessageAsJson("{\"detail\":\""+key+"\",\"data\":null}");
    }
    else if(msg=="update")CheckUpdates(true);
    else if(msg=="switch")SwitchAccount();
    else if(msg.StartsWith("site:"))Configure(msg.Substring(5));
    else if(msg=="exit")ExitApp();
    else if(msg=="sync")Sync();
    else if(msg=="resume"){if(string.IsNullOrEmpty(c.Source)||c.Source=="about:blank")Sync();else online.BringToFront();}
    else if(msg=="clear")Clear();
    else if(msg.StartsWith("/")){syncing=false;Open(msg);}
   };
   h.NavigationCompleted+=async(s,e)=>{
    if(test){
     await System.Threading.Tasks.Task.Delay(400);
     if(personal && CanvasOrigin==""){
      await h.ExecuteScriptAsync("editSite();document.getElementById('url').value='canvas.example.org/courses/1';document.getElementById('save').click()");
      return;
     }
     await h.ExecuteScriptAsync("runTest().then(value=>window.testResult=value)");
     await System.Threading.Tasks.Task.Delay(600);
     string result=await h.ExecuteScriptAsync("window.testResult");
     File.WriteAllText(Path.Combine(dir,"result.txt"),result);
     using(var f=File.Create(Path.Combine(dir,"screen.png")))await h.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,f);
     ExitApp();
    }else if(!ready && File.Exists(marker))Sync();
   };
   home.NavigateToString(Dashboard());
   CheckUpdates(false);
  }catch(Exception ex){if(test)File.WriteAllText(Path.Combine(dir,"result.txt"),ex.Message);else MessageBox.Show(ex.Message);ExitApp();}
 }
}
