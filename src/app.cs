using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Windows.Threading;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using WF=System.Windows.Forms;
using Shape=System.Windows.Shapes.Ellipse;
[assembly: AssemblyTitle("Action75 键盘屏助手")]
[assembly: AssemblyProduct("Action75 键盘屏助手")]
[assembly: AssemblyVersion("1.9.4.0")]
partial class FloatDesk {
 static readonly string engine=FindEngine();
 static readonly string player=Path.Combine(engine,"wallpaper64.exe");
 static string FindEngine(){
  string custom=Environment.GetEnvironmentVariable("ACTION75_ENGINE_DIR");
  if(!string.IsNullOrWhiteSpace(custom)&&Directory.Exists(custom))return Path.GetFullPath(custom);
  foreach(var proc in Process.GetProcessesByName("wallpaper64")){
   using(proc){
    try{return Path.GetDirectoryName(proc.MainModule.FileName);}
    catch(System.ComponentModel.Win32Exception){}catch(InvalidOperationException){}
   }
  }
  string steam=Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string;
  if(string.IsNullOrWhiteSpace(steam))steam=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam");
  return Path.GetFullPath(Path.Combine(steam,"steamapps","common","wallpaper_engine"));
 }
 static Stream Res(string name){return Assembly.GetExecutingAssembly().GetManifestResourceStream(name);}
 static Brush Ink(string hex){return (Brush)new BrushConverter().ConvertFromString(hex);}
 static BitmapImage Picture(string name){
  var image=new BitmapImage();using(var stream=Res(name)){image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;image.StreamSource=stream;image.EndInit();image.Freeze();}return image;
 }
 Window win;WF.NotifyIcon tray;bool busy,online;string note;DateTime expires;
 T Get<T>(string n)where T:class{return win.FindName(n) as T;}
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool EnumDisplayDevices(string name,uint i,IntPtr data,uint flags);
 [DllImport("user32.dll")]static extern bool SetProcessDpiAwarenessContext(IntPtr value);
 [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool EnumDisplaySettings(string name,int mode,IntPtr data);
 static bool ScreenReady(string cfg){
  if(!Regex.IsMatch(cfg,@"DISPLAY#HIV1230#[^""]+""\s*:\s*\{[^}]*""location""\s*:\s*1\b",RegexOptions.IgnoreCase))return false;
  return KeyboardDisplayPresent();
 }
 [DllImport("user32.dll")]static extern bool ClipCursor(ref System.Drawing.Rectangle rect);
 [DllImport("user32.dll")]static extern bool ClipCursor(IntPtr empty);
 [DllImport("user32.dll")]static extern bool GetClipCursor(out System.Drawing.Rectangle rect);
 // Win32 RECT stores right and bottom in the last two fields.
 static System.Drawing.Rectangle NativeRect(System.Drawing.Rectangle b){
  return new System.Drawing.Rectangle(b.Left,b.Top,b.Right,b.Bottom);
 }
 System.Drawing.Rectangle? applied;
 bool guard;
 void ReleaseGuard(){
  System.Drawing.Rectangle current;
  if(applied.HasValue && GetClipCursor(out current)){
   if(current!=applied.Value || ClipCursor(IntPtr.Zero))applied=null;
  }
 }
 [DllImport("user32.dll")]static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
 void UpdateGuard(bool keyboardPresent){
  IntPtr old=SetThreadDpiAwarenessContext(new IntPtr(-4));
  try{ApplyGuard(keyboardPresent);}
  finally{if(old!=IntPtr.Zero)SetThreadDpiAwarenessContext(old);}
 }
 void ApplyGuard(bool keyboardPresent){
  if(!guard || !keyboardPresent){ReleaseGuard();return;}
  var primary=WF.Screen.PrimaryScreen;
  if(primary==null){ReleaseGuard();return;}
  var target=NativeRect(primary.Bounds);
  if(applied.HasValue && applied.Value!=target)ReleaseGuard();
  System.Drawing.Rectangle current;
  if(!GetClipCursor(out current))return;
  if(current==target)return;
  // Respect tighter cursor limits set by games and other applications.
  if(current.X>target.X || current.Y>target.Y ||
     current.Width<target.Width || current.Height<target.Height)return;
  if(ClipCursor(ref target))applied=target;
 }
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]
 static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string title);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr hwnd);
 [DllImport("user32.dll")]static extern bool ShowWindowAsync(IntPtr hwnd,int command);
 [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr hwnd,uint command);
 // Some Explorer versions keep Start in a separate top-level window.
 static IntPtr StartButton(IntPtr bar){
  const uint GW_OWNER=4;
  IntPtr button=IntPtr.Zero;
  while((button=FindWindowEx(IntPtr.Zero,button,"Button",null))!=IntPtr.Zero){
   if(GetWindow(button,GW_OWNER)==bar)return button;
  }
  return IntPtr.Zero;
 }
 IntPtr hiddenBar,hiddenStart;
 bool hideTaskbar;
 static void SetHidden(IntPtr hwnd,bool hide,ref IntPtr hidden){
  if(hidden!=hwnd)hidden=IntPtr.Zero;
  if(hwnd==IntPtr.Zero)return;
  if(hide){
   if(IsWindowVisible(hwnd) && ShowWindowAsync(hwnd,0))hidden=hwnd;
  }else if(hidden==hwnd && ShowWindowAsync(hwnd,4))hidden=IntPtr.Zero;
 }
 void UpdateTaskbar(bool keyboardPresent){
  bool hide=hideTaskbar && keyboardPresent;
  if(!hide && hiddenBar==IntPtr.Zero && hiddenStart==IntPtr.Zero)return;
  IntPtr bar=FindWindowEx(IntPtr.Zero,IntPtr.Zero,"Shell_SecondaryTrayWnd",null);
  IntPtr start=bar==IntPtr.Zero?IntPtr.Zero:StartButton(bar);
  hide=hide && bar!=IntPtr.Zero && !WF.Screen.FromHandle(bar).Primary;
  SetHidden(bar,hide,ref hiddenBar);
  SetHidden(start,hide,ref hiddenStart);
 }
 bool keyboardScreenReady;
 void UpdateDisplays(){
  bool present=keyboardScreenReady=KeyboardDisplayPresent();
  UpdateTaskbar(present);
  UpdateGuard(present);
  // DWM frame bounds are physical pixels, even on mixed-DPI desktops.
  IntPtr old=SetThreadDpiAwarenessContext(new IntPtr(-4));
  try{
   var screens=WF.Screen.AllScreens;
   protection.Tick(present,screens.Length==1 && HasKeyboardDisplay(screens,true),
                   present?WF.Screen.PrimaryScreen.Bounds.Size:System.Drawing.Size.Empty);
  }finally{if(old!=IntPtr.Zero)SetThreadDpiAwarenessContext(old);}
 }
 void SetupDisplayOption(WF.ContextMenu menu,string name,Action<bool> apply){
  const string path=@"HKEY_CURRENT_USER\Software\FloatDesk";
  var box=Get<CheckBox>(name);
  var item=menu.MenuItems.Add((string)box.Content);
  bool enabled=true;
  try{enabled=!object.Equals(Microsoft.Win32.Registry.GetValue(path,name,1),0);}
  catch{Notice("无法读取"+box.Content+"设置",true);}
  box.IsChecked=item.Checked=enabled;
  apply(enabled);
  RoutedEventHandler toggle=delegate{
   item.Checked=box.IsChecked==true;
   apply(item.Checked);
   UpdateDisplays();
   try{Microsoft.Win32.Registry.SetValue(path,name,item.Checked?1:0);}
   catch{Notice("无法保存"+box.Content+"设置",true);}
  };
  box.Click+=toggle;
  item.Click+=delegate{box.IsChecked=!item.Checked;toggle(null,null);};
 }
 static bool KeyboardDisplayPresent(){
  var screens=WF.Screen.AllScreens;
  return screens.Length==2 && HasKeyboardDisplay(screens,false);
 }
 static bool HasKeyboardDisplay(WF.Screen[] screens,bool primary){
  IntPtr mem=Marshal.AllocHGlobal(840);
  try{
   foreach(var s in screens){
    if(s.Primary!=primary)continue;
    Marshal.WriteInt16(mem,68,220);Marshal.WriteInt16(mem,70,0);
    if(!EnumDisplaySettings(s.DeviceName,-1,mem)||Marshal.ReadInt32(mem,172)!=1920||Marshal.ReadInt32(mem,176)!=720)continue;
    Marshal.WriteInt32(mem,840);
    if(EnumDisplayDevices(s.DeviceName,0,mem,0)&&Marshal.PtrToStringUni(IntPtr.Add(mem,328)).StartsWith(@"MONITOR\HIV1230\",StringComparison.OrdinalIgnoreCase))return true;
   }
   return false;
  }finally{Marshal.FreeHGlobal(mem);}
 }
 static string Config(){try{using(var s=new FileStream(engine+@"\config.json",FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))using(var r=new StreamReader(s))return r.ReadToEnd();}catch{return "";}}
 static string SelectedFile(string cfg){
  foreach(Match m in Regex.Matches(cfg,@"""wallpaperconfig""\s*:\s*\{[^{}]*""selectedwallpapers""\s*:\s*\{((?:[^{}]|\{[^{}]*\})*)\}")){
   var found=Regex.Match(m.Groups[1].Value,@"""Monitor1""\s*:\s*\{[^}]*""file""\s*:\s*""([^""]+)""");
   if(found.Success){
    return found.Groups[1].Value.Replace('/','\\');
   }
  }return "";
 }
 static bool Running(string name){var ps=Process.GetProcessesByName(name);foreach(var p in ps)p.Dispose();return ps.Length>0;}
 static void Launch(string exe,string args){using(var p=Process.Start(new ProcessStartInfo(exe,args){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(exe),CreateNoWindow=true})){}}
 void Info(string msg,bool error){
  Get<TextBlock>("Status").Text=msg;Get<Shape>("StatusDot").Fill=Ink(error?"#FFA369":"#65EFDA");
 }
 void Notice(string msg,bool error){
  note=msg;expires=DateTime.UtcNow.AddSeconds(5);Info(msg,error);
  if(!win.IsVisible&&error)tray.ShowBalloonTip(3500,"Action75 键盘屏助手",msg,WF.ToolTipIcon.Warning);
 }
 static int Mode(){return IceRipple.Mode;} void SelectMode(int n){
  try{
   IceRipple.SetMode(n);
   note=null;Refresh();
  }catch{Notice("无法保存特效设置",true);}
 }
 WF.MenuItem trayDemo,trayCalibration;
 static string audioFile {get{return Path.Combine(Path.GetDirectoryName(folderSetting),"volume.txt");}}
 int level=0,restoreLevel=30;
 string volumeTarget="";
 bool syncing;
 readonly DispatcherTimer volumeDelay=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(180)};
 void ShowVolume(){
  syncing=true;
  Get<Slider>("Volume").Value=level;
  Get<TextBlock>("Level").Text=level+"%";
  var b=Get<Button>("Mute");
  b.Content=level==0?"小屏已静音":"小屏静音";
  b.ToolTip=level==0?"点击恢复至 "+restoreLevel+"%":"仅静音键盘屏壁纸";
  b.Foreground=Ink(level==0?"#91FFF1":"#D1D9E9");
  b.BorderBrush=Ink(level==0?"#498F8D":"#313A4F");
  syncing=false;
 }
 void ApplyVolume(){
  volumeDelay.Stop();
  string cfg=Config();
  if(!Action75Keyboard.Present()||!ScreenReady(cfg)||!Running("wallpaper64"))return;
  string target=SelectedFile(cfg);
  if(target.Length==0)return;
  try{
   Launch(player,"-control applyProperties -properties RAW~({\"volume\":"+level+"})~END -monitor 1");
   volumeTarget=target;
  }catch{volumeTarget="";Notice("无法设置键盘屏音量",true);}
 }
 void ChangeVolume(int value,bool immediate){
  level=value;if(level>0)restoreLevel=level;
  ShowVolume();
  volumeDelay.Stop();
  if(immediate)CommitVolume();else volumeDelay.Start();
 }
 void CommitVolume(){
  ApplyVolume();
  try{
   Directory.CreateDirectory(Path.GetDirectoryName(audioFile));
   File.WriteAllText(audioFile,level+","+restoreLevel);
  }catch{Notice("无法保存音量偏好",true);}
 }
 void SetupVolume(){
  try{
   if(File.Exists(audioFile)){
    var parts=File.ReadAllText(audioFile).Split(',');
    int a,b;
    if(parts.Length==2&&int.TryParse(parts[0],out a)&&a>=0&&a<=100&&int.TryParse(parts[1],out b)&&b>0&&b<=100){
     level=a;restoreLevel=b;
    }
   }
  }catch(IOException){}catch(UnauthorizedAccessException){}
  ShowVolume();
  volumeDelay.Tick+=delegate{CommitVolume();};
  Get<Button>("Mute").Click+=delegate{ChangeVolume(level==0?restoreLevel:0,true);};
  Get<Slider>("Volume").ValueChanged+=delegate{if(!syncing)ChangeVolume((int)Get<Slider>("Volume").Value,false);};
 }
 void Refresh(){
  bool connected=Action75Keyboard.Present();
  if(connected!=IceRipple.Connected){IceRipple.SetConnection(connected);note=null;}
  Get<Border>("Disconnected").Visibility=connected||page==4?Visibility.Collapsed:Visibility.Visible;
  foreach(string id in new[]{"Nav0","Nav1","Nav2","Nav3","Library","Effects","Indicators"})
   Get<FrameworkElement>(id).IsEnabled=connected;
  trayDemo.Enabled=trayCalibration.Enabled=connected;
  if(!connected){
   Get<StackPanel>("Audio").IsEnabled=false;volumeTarget="";online=false;
   Get<TextBlock>("Device").Text="未连接";
   Get<Shape>("LED").Fill=Ink("#FF986A");
   tray.Text="Action75 键盘屏助手 · 未连接";
   Info("等待键盘连接，仍可调整设置",true);return;
  }
  if(busy)return;
  string cfg=Config();online=ScreenReady(cfg);
  Get<TextBlock>("Device").Text=online?"已连接":"未识别小屏";
  Get<Shape>("LED").Fill=Ink(online?"#65EFDA":"#FF986A");
  var file=online?SelectedFile(cfg):"";
  bool canAdjust=online&&file.Length>0&&Running("wallpaper64");
  Get<StackPanel>("Audio").IsEnabled=canAdjust;
  if(!canAdjust)volumeTarget="";
  else if(file!=volumeTarget&&!volumeDelay.IsEnabled)ApplyVolume();
  if(file!=activeFile){activeFile=file;if((page==3||page==0)&&loaded)ShowLibrary();}

  if(!loaded&&scanVersion==0&&connected)Scan();
  var selected=library.FirstOrDefault(w=>w.Matches(file));
  string title=selected!=null?selected.Title:null;
  if(title!=null&&title.Length>24)title=title.Substring(0,23)+"…";
  tray.Text="Action75 键盘屏助手 · "+(title??"双击打开");
  int m=Mode();
  for(int j=0;j<titles.Length;j++){
   var b=Get<Button>("Fx"+j);b.Background=Ink(j==m?"#16434E":"#1C2435");b.BorderBrush=Ink(j==m?"#65EFDA":"#313A4F");b.Foreground=Ink(j==m?"#91FFF1":"#D1D9E9");
  }
  Get<Button>("Demo").IsEnabled=m!=0&&online;
  if(note!=null&&DateTime.UtcNow<expires)return;
  if(!online)Info("请连接 1920 × 720 键盘屏并使用双屏扩展模式",true);
  else if(!Running("wallpaper64"))Info("Wallpaper Engine 未运行，请先从 Steam 启动",true);
  else Info((title==null?"当前使用其他壁纸":"当前壁纸   "+title)+"     ·     "+titles[m],false);
 }
 async void Pick(Wallpaper item){
  if(!Action75Keyboard.Present()){Refresh();return;}
  if(busy)return;
  busy=true;note=null;
  try{
   if(!ScreenReady(Config())){Notice("没有认出键盘副屏，已取消切换",true);return;}
   if(!Running("wallpaper64")||!File.Exists(player)){Notice("请先从 Steam 启动 Wallpaper Engine",true);return;}
   string path=item.ProjectPath;if(!File.Exists(path)||!File.Exists(item.Entry)){Notice("壁纸文件已失效，请刷新壁纸库",true);return;}
   Info("正在切换到   "+item.Title+" …",false);
   Launch(player,"-control openWallpaper -file \""+path+"\" -monitor 1");
   for(int n=0;n<25;n++){
    await Task.Delay(n==0?650:220);
    if(!IceRipple.Connected)return;
    var selectedFile=SelectedFile(Config());
    if(item.Matches(selectedFile)){

     ApplyVolume();
     await Task.Delay(600);ApplyVolume();return;
    }
   }
   Notice("没有收到切换确认，请稍后再试",true);
  }catch(Exception){Notice("切换未完成，请检查 Wallpaper Engine 和壁纸文件",true);}
  finally{busy=false;Refresh();}
 }
 void Demo(){
  if(!Action75Keyboard.Present()){Refresh();return;}
  if(Mode()==0){Notice("请先选择按键特效",false);return;}
  if(busy)return;
  if(!ScreenReady(Config())){Notice("未识别到键盘副屏",true);return;}
  IceRipple.Preview();Notice("正在试放按键特效",false);
 }
 const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
 const string RunName="Action75ScreenAssistant";
 static readonly bool background=Environment.GetCommandLineArgs().Contains("--tray");
 static string StartupCommand {
  get {return "\""+Assembly.GetExecutingAssembly().Location+"\" --tray";}
 }
 void SetupStartup(WF.ContextMenu menu){
  var box=Get<CheckBox>("AutoStart");
  var item=menu.MenuItems.Add("开机自启");
  bool syncingStartup=false;
  Action sync=delegate{
   syncingStartup=true;
   try{
    using(var key=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey)){
     bool enabled=key!=null&&string.Equals(key.GetValue(RunName) as string,StartupCommand,StringComparison.OrdinalIgnoreCase);
     box.IsChecked=enabled;
     item.Checked=enabled;
    }
   }catch(Exception){
    box.IsEnabled=item.Enabled=false;
    box.ToolTip="无法读取当前用户的启动设置";
   }finally{syncingStartup=false;}
  };
  Action<bool> set=delegate(bool enabled){
   try{
    using(var key=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey)){
     if(enabled)key.SetValue(RunName,StartupCommand);
     else key.DeleteValue(RunName,false);
    }
    Notice(enabled?"开机自启已开启，登录后在托盘运行":"开机自启已关闭",false);
   }catch(Exception){Notice("无法修改当前用户的启动设置",true);}
   sync();
  };
  box.Checked+=delegate{if(!syncingStartup)set(true);};
  box.Unchecked+=delegate{if(!syncingStartup)set(false);};
  item.Click+=delegate{set(!item.Checked);};
  win.Activated+=delegate{sync();};
  menu.Popup+=delegate{sync();};
  sync();
 }
 void Restore(){win.Show();win.WindowState=WindowState.Normal;win.Activate();Refresh();}
 int page;
 Button[] lights=new Button[IceRipple.LightCount];
 int selectedLight=-1;
 void Navigate(int n){
  page=n;
  Get<Grid>("Settings").Visibility=n==4?Visibility.Visible:Visibility.Collapsed;
  Get<Border>("Disconnected").Visibility=n==4||IceRipple.Connected?Visibility.Collapsed:Visibility.Visible;
  Get<Grid>("Library").Visibility=n==0||n==3?Visibility.Visible:Visibility.Collapsed;
  Get<Grid>("Effects").Visibility=n==1?Visibility.Visible:Visibility.Collapsed;
  Get<Grid>("Indicators").Visibility=n==2?Visibility.Visible:Visibility.Collapsed;
  for(int i=0;i<5;i++){

   var b=Get<Button>("Nav"+i);
   b.Background=Ink(n==i?"#20494C":"Transparent");
   b.BorderBrush=Ink(n==i?"#498F8D":"Transparent");
   b.Foreground=Ink(n==i?"#95FFF1":"#B6C5D9");
  }
  if(n==0||n==3){
   if(favoritesOnly!=(n==0)){favoritesOnly=n==0;sheet=0;Get<TextBox>("Search").Clear();}
   if(loaded)ShowLibrary();else if(IceRipple.Connected)Scan();
  }
  UpdateCaps();
 }
 void UpdateCaps(){
  bool on=IceRipple.CapsEnabled,locked=IceRipple.Locked;
  var b=Get<Button>("CapsToggle");
  b.Content=on?"●   指示灯已开启":"○   指示灯已关闭";
  b.Background=Ink(on?"#16434E":"#1C2435");
  b.BorderBrush=Ink(on?"#65EFDA":"#313A4F");
  b.Foreground=Ink(on?"#91FFF1":"#D1D9E9");
  Get<TextBlock>("CapsState").Text=locked?"当前为大写   ·   Caps Lock 开":"当前为小写   ·   Caps Lock 关";
  if(selectedLight==IceRipple.CapsStyle)return;
  selectedLight=IceRipple.CapsStyle;
  for(int i=0;i<lights.Length;i++){
   bool active=i==selectedLight;
   lights[i].BorderBrush=Ink(active?"#65EFDA":"#313A4F");
   lights[i].Background=Ink(active?"#17363F":"#141D2E");
   lights[i].Foreground=Ink(active?"#91FFF1":"#D1D9E9");
  }
 }
 static BitmapImage LightArt(int n,bool strike=false){
  using(var bmp=new System.Drawing.Bitmap(340,250))
  using(var g=System.Drawing.Graphics.FromImage(bmp))
  using(var stream=new MemoryStream()){
   g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   if(!strike)IceRipple.DrawLight(g,n,n==3?118:170,125,.63);
   else {g.TranslateTransform(170,125);g.ScaleTransform(.5f,.5f);IceRipple.DrawStrike(g,n,0,0,.36f,2);}
   bmp.Save(stream,System.Drawing.Imaging.ImageFormat.Png);stream.Position=0;
   var img=new BitmapImage();img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;img.StreamSource=stream;img.EndInit();img.Freeze();return img;
  }
 }
 static readonly string[] titles={"按键特效已关闭","冰蓝水波","彩色扩散","按键烟花","雷霆裂隙","流星雨","霓虹旋涡"};
 void SetupPages(){
  for(int i=0;i<5;i++){int n=i;Get<Button>("Nav"+i).Click+=delegate{Navigate(n);};}
  var styles=new[]{"冰蓝流光","紫色星环","青色极光","金色星芒","赤焰日蚀","霓虹律动","霜晶六芒","双生彗星","金色黑洞","冰蓝黑洞","赤红黑洞"};
  var captions=new[]{"双光点沿键缘流转","星尘环绕双轨旋转","光带随呼吸起伏","暖金星光向外散开","赤红日冕缓缓旋转","霓虹光柱交替跳动","冰晶折射冷白微光","两颗彗星相互追逐","金色薄盘掠过暗影","冰蓝星云环绕光弧","赤红漩涡向内流转"};
  for(int i=0;i<styles.Length;i++){
   int k=i;
   var stack=new StackPanel{Orientation=Orientation.Horizontal};
   var preview=new Image{Source=LightArt(i),Width=78,Height=74,SnapsToDevicePixels=true};
   RenderOptions.SetBitmapScalingMode(preview,BitmapScalingMode.HighQuality);
   stack.Children.Add(preview);
   var labels=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Width=106,Margin=new Thickness(4,0,0,0)};
   stack.Children.Add(labels);
   labels.Children.Add(new TextBlock{Text=styles[i],FontSize=16,FontWeight=FontWeights.Bold});
   labels.Children.Add(new TextBlock{Text=captions[i],FontSize=12,Margin=new Thickness(0,5,0,0),Foreground=Ink("#B1C3D7")});
   var b=lights[i]=new Button{Content=stack,Margin=new Thickness(5),Padding=new Thickness(0)};
   System.Windows.Automation.AutomationProperties.SetName(b,styles[i]);
   b.Click+=delegate{
    try{IceRipple.SelectLight(k);if(online)IceRipple.TestCaps();UpdateCaps();}
    catch{Notice("无法保存光效设置",true);}
   };
   Get<System.Windows.Controls.Primitives.UniformGrid>("Lights").Children.Add(b);
  }
  Get<Button>("CapsToggle").Click+=delegate{
   try{IceRipple.SetCaps(!IceRipple.CapsEnabled);UpdateCaps();}catch{Notice("无法保存指示灯设置",true);}
  };
  Get<Button>("CapsTest").Click+=delegate{if(!online){Notice("未识别到键盘屏",true);return;}IceRipple.TestCaps();UpdateCaps();};
  Get<Button>("Calibrate").Click+=delegate{IceRipple.ControlPanel();};


  string[] inks={"#FFB34F","#63DFFF","#FF629D","#AF9CFF","#64F1BF"};
  for(int n=1;n<titles.Length;n++){
   var b=Get<Button>("Fx"+n);
   System.Windows.Automation.AutomationProperties.SetName(b,titles[n]);
   var box=new StackPanel();
   var art=new Canvas{Width=200,Height=138,HorizontalAlignment=HorizontalAlignment.Center};
   for(int i=0;n<=3&&i<(n==3?64:4);i++){
    var color=Ink(inks[n==1?1:i%5]);
    if(n==3){
     double a=i*2.39996,r=31+i*31%35,x=Math.Cos(a),y=Math.Sin(a);
     art.Children.Add(new System.Windows.Shapes.Line{X1=100+x*r*.48,Y1=66+y*r*.48,X2=100+x*r,Y2=66+y*r,Stroke=color,StrokeThickness=2,StrokeEndLineCap=PenLineCap.Round});
    }else{
     double r=17+14*i;
     var ring=new Shape{Width=2*r,Height=2*r,Stroke=color,StrokeThickness=3,Opacity=1-i*.16};
     Canvas.SetLeft(ring,100-r);Canvas.SetTop(ring,66-r);art.Children.Add(ring);
    }
   }
   if(n<=3)box.Children.Add(new Viewbox{Child=art,Height=86});
   else box.Children.Add(new Image{Source=LightArt(n,true),Height=86});
   box.Children.Add(new TextBlock{Text=titles[n],FontSize=18,FontWeight=FontWeights.Bold,TextAlignment=TextAlignment.Center});
   b.Content=box;
  }
  Navigate(3);
  var poll=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(200)};
  poll.Tick+=delegate{if(page==2&&win.IsVisible)UpdateCaps();};poll.Start();
  win.Closed+=delegate{poll.Stop();};
 }
 public void Run(Application app,EventWaitHandle wake){
  using(var file=Res("ui"))win=(Window)XamlReader.Load(file);
  double scale=Math.Min(1,Math.Min((SystemParameters.WorkArea.Height-24)/624,(SystemParameters.WorkArea.Width-24)/872));
  win.Height=624*scale;win.Width=872*scale;
  var logo=Picture("logo");win.Icon=logo;Get<Image>("Logo").Source=logo;
  win.SourceInitialized+=delegate{int round=2;DwmSetWindowAttribute(new System.Windows.Interop.WindowInteropHelper(win).Handle,33,ref round,4);};
  Get<Grid>("Header").MouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs e){if(e.LeftButton==MouseButtonState.Pressed)win.DragMove();};
  for(int j=0;j<titles.Length;j++){int n=j;Get<Button>("Fx"+j).Click+=delegate{SelectMode(n);};}
  Get<Button>("Demo").Click+=delegate{Demo();};Get<Button>("Quit").Click+=delegate{win.Hide();};Get<Button>("Min").Click+=delegate{win.Hide();};
  win.StateChanged+=delegate{if(win.WindowState==WindowState.Minimized)win.Hide();};
  win.PreviewKeyDown+=delegate(object o,KeyEventArgs e){if(e.Key==Key.Escape){win.Hide();e.Handled=true;}};
  tray=new WF.NotifyIcon{Icon=System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location),Text="Action75 键盘屏助手"};
  var menu=new WF.ContextMenu();menu.MenuItems.Add("打开Action75 键盘屏助手",delegate{Restore();});menu.MenuItems.Add("-");
  trayDemo=menu.MenuItems.Add("试放按键特效",delegate{Demo();});trayCalibration=menu.MenuItems.Add("键位校准",delegate{IceRipple.ControlPanel();});menu.MenuItems.Add("-");menu.MenuItems.Add("退出Action75 键盘屏助手并停止特效",delegate{win.Close();});
  var recover=menu.MenuItems.Add("将键盘屏窗口移回主屏",delegate{protection.Recover(true);});
  SetupStartup(menu);
  SetupDisplayOption(menu,"MouseGuard",v=>guard=v);
  SetupDisplayOption(menu,"WindowGuard",v=>protection.keepOnMain=v);
  SetupDisplayOption(menu,"ProtectMain",v=>protection.enabled=v);
  SetupDisplayOption(menu,"HideTaskbar",v=>hideTaskbar=v);
  menu.Popup+=delegate{recover.Enabled=KeyboardDisplayPresent();Refresh();};tray.ContextMenu=menu;tray.DoubleClick+=delegate{Restore();};tray.Visible=true;
  var wait=ThreadPool.RegisterWaitForSingleObject(wake,delegate(object o,bool timed){win.Dispatcher.BeginInvoke(new Action(Restore));},null,-1,false);
  // Windows can clear the clip when focus changes. Recheck without polling hardware.
  var guardTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(32)};
  guardTimer.Tick+=delegate{if(guard && keyboardScreenReady)UpdateGuard(true);};
  guardTimer.Start();
  int checks=0;
  var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(500)};
  timer.Tick+=delegate{UpdateDisplays();
   if(Action75Keyboard.Present()!=IceRipple.Connected||(++checks%6==0&&IceRipple.Connected))Refresh();
  };timer.Start();
  win.Closed+=delegate{timer.Stop();guardTimer.Stop();UpdateTaskbar(false);ReleaseGuard();if(volumeDelay.IsEnabled)CommitVolume();wait.Unregister(null);tray.Visible=false;tray.Dispose();IceRipple.Shutdown();};
  IceRipple.Start(win.Dispatcher);SetupLibrary();SetupVolume();SetupPages();
  app.MainWindow=win;
  app.ShutdownMode=ShutdownMode.OnMainWindowClose;
  app.Startup+=delegate{if(!background)win.Show();Refresh();};
  try{UpdateDisplays();app.Run();}finally{UpdateTaskbar(false);ReleaseGuard();protection.Reset(false);}
 }
 [STAThread]static void Main(){
  try{
   SetProcessDpiAwarenessContext(new IntPtr(-4));bool first;
   using(var wake=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\FloatDesk_431960_Keyboard",out first)){
    if(!first){if(!background)wake.Set();return;}
    using(var owner=new Mutex(true,@"Local\IceCurrentRipple45876",out first)){
     if(!first){MessageBox.Show("请先退出旧版小屏特效，再打开Action75 键盘屏助手。");return;}
     WF.Application.EnableVisualStyles();
     new FloatDesk().Run(new Application(),wake);
    }
   }
  }catch(Exception ex){MessageBox.Show(ex.GetBaseException().Message,"Action75 键盘屏助手");}
 }
}
