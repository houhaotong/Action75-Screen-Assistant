using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
static class Action75Keyboard {
 [StructLayout(LayoutKind.Sequential)]
 struct RawDevice {public IntPtr handle;public uint type;}
 [DllImport("user32.dll")]
 static extern uint GetRawInputDeviceList([Out] RawDevice[] list,ref uint count,uint size);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]
 static extern uint GetRawInputDeviceInfoW(IntPtr handle,uint command,StringBuilder name,ref uint count);
 internal static bool Present(){
  uint count=0,size=(uint)Marshal.SizeOf(typeof(RawDevice));
  if(GetRawInputDeviceList(null,ref count,size)!=0||count==0)return false;
  var devices=new RawDevice[count];
  uint found=GetRawInputDeviceList(devices,ref count,size);
  if(found==uint.MaxValue)return false;
  var path=new StringBuilder(1024);
  for(int i=0;i<found;i++){
   if(devices[i].type!=1)continue; // RIM_TYPEKEYBOARD
   uint length=(uint)path.Capacity;path.Clear();
   if(GetRawInputDeviceInfoW(devices[i].handle,0x20000007,path,ref length)==uint.MaxValue)continue;
   if(path.ToString().IndexOf(@"HID#VID_1CA6&PID_1A0B&",StringComparison.OrdinalIgnoreCase)>=0)return true;
  }
  return false;
 }
}
class IceRipple {
 [DllImport("user32.dll")]static extern short GetAsyncKeyState(int v);

 static readonly int[,] keys={{27,60,60},{112,180,60},{113,300,60},{114,420,60},{115,540,60},{116,660,60},{117,780,60},{118,900,60},{119,1020,60},{120,1140,60},{121,1260,60},{122,1380,60},{123,1500,60},{44,1620,60},{145,1740,60},{46,1860,60},{192,60,180},{49,180,180},{50,300,180},{51,420,180},{52,540,180},{53,660,180},{54,780,180},{55,900,180},{56,1020,180},{57,1140,180},{48,1260,180},{189,1380,180},{187,1500,180},{8,1680,180},{36,1860,180},{9,90,300},{81,240,300},{87,360,300},{69,480,300},{82,600,300},{84,720,300},{89,840,300},{85,960,300},{73,1080,300},{79,1200,300},{80,1320,300},{219,1440,300},{221,1560,300},{220,1710,300},{35,1860,300},{20,105,420},{65,270,420},{83,390,420},{68,510,420},{70,630,420},{71,750,420},{72,870,420},{74,990,420},{75,1110,420},{76,1230,420},{186,1350,420},{222,1470,420},{13,1665,420},{33,1860,420},{160,135,540},{90,330,540},{88,450,540},{67,570,540},{86,690,540},{66,810,540},{78,930,540},{77,1050,540},{188,1170,540},{190,1290,540},{191,1410,540},{161,1575,540},{38,1740,540},{34,1860,540},{162,75,660},{91,225,660},{164,375,660},{32,825,660},{165,1260,660},{163,1500,660},{37,1620,660},{40,1740,660},{39,1860,660}};
 static readonly string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FloatDesk");
 static readonly string capsFile=Path.Combine(root,"caps.txt");
 internal static volatile bool CapsEnabled=true;
 static long testUntil;
 internal static bool Locked {get{return Control.IsKeyLocked(Keys.CapsLock);}}
 internal static bool CapsLit {get{return (CapsEnabled&&Locked)||DateTime.UtcNow.Ticks<Interlocked.Read(ref testUntil);}}
 internal static void TestCaps(){Interlocked.Exchange(ref testUntil,DateTime.UtcNow.AddSeconds(3).Ticks);}
 internal static void SetCaps(bool value){
  File.WriteAllText(capsFile,value?"1":"0");CapsEnabled=value;Interlocked.Exchange(ref testUntil,0);
 }
 static volatile int fx=2;
 static readonly string fxFile=Path.Combine(root,"effect.txt");
 static void ReadMode(){
  try{int m;if(int.TryParse(File.ReadAllText(fxFile),out m)&&m>=0&&m<=6){fx=m;enabled=m!=0;}}catch(IOException){}catch(UnauthorizedAccessException){}
 }
 static volatile bool stop,enabled=true,demo,align;
 static volatile int theme,dx,dy,sx=100,sy=100;
 static string Settings(){return theme+","+dx+","+dy+","+sx+","+sy;}
 static void Save(){try{File.WriteAllText(Path.Combine(root,"style.txt"),Settings());}catch(IOException){}}
 static void Load(){
  try{
   var a=Array.ConvertAll(File.ReadAllText(Path.Combine(root,"style.txt")).Split(','),int.Parse);
   if(a.Length==5&&a[0]>=0&&a[0]<=4&&Math.Abs(a[1])<=180&&Math.Abs(a[2])<=180&&a[3]>=85&&a[3]<=115&&a[4]>=85&&a[4]<=115){
    theme=a[0];dx=a[1];dy=a[2];sx=a[3];sy=a[4];
   }
  }catch(Exception){}
 }
 internal static volatile bool Connected;
 internal static void SetConnection(bool value){
  Connected=value;
  if(value)return;
  demo=false;align=false;Interlocked.Exchange(ref testUntil,0);
  if(panel!=null&&!panel.IsDisposed)panel.Close();
 }
 static Form panel;
 internal static void ControlPanel(){
  if(!Connected)return;
  if(panel!=null&&!panel.IsDisposed){panel.Show();panel.Activate();return;}
  var f=panel=new Form{Text="Action75 键盘屏助手 · 键位校准",ClientSize=new Size(480,350),StartPosition=FormStartPosition.CenterScreen,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,Font=new Font("Microsoft YaHei UI",10)};
  f.Controls.Add(new Label{Left=24,Top=20,Width=250,Text="按键位置与缩放"});
  var test=new Button{Left=300,Top=16,Width=150,Height=32,Text="试放按键特效"};
  test.Click+=delegate{demo=true;};f.Controls.Add(test);
  var mark=new CheckBox{Left=24,Top=62,Width=430,Text="显示键位中心点，按键时高亮对应位置"};
  mark.CheckedChanged+=delegate{align=mark.Checked;};f.Controls.Add(mark);
  var nums=new NumericUpDown[4];int[] values={dx,dy,sx,sy};
  string[] names={"左右偏移  (像素)","上下偏移  (像素)","横向间距  (%)","纵向间距  (%)"};
  for(int i=0;i<4;i++){
   int y=98+i*39;
   f.Controls.Add(new Label{Left=24,Top=y+4,Width=185,Text=names[i]});
   var n=nums[i]=new NumericUpDown{Left=210,Top=y,Width=110,Minimum=i<2?-180:85,Maximum=i<2?180:115,Value=values[i],Increment=i<2?4:1};
   n.ValueChanged+=delegate{dx=(int)nums[0].Value;dy=(int)nums[1].Value;sx=(int)nums[2].Value;sy=(int)nums[3].Value;Save();};
   f.Controls.Add(n);
  }
  f.Controls.Add(new Label{Left=24,Top=257,Width=440,Height=30,Text="正值向右、向下移动。调整自动保存，关闭后隐藏中心点。"});
  var reset=new Button{Text="重置位置",Left=24,Top=298,Width=130,Height=34};
  reset.Click+=delegate{for(int i=0;i<4;i++)nums[i].Value=i<2?0:100;};f.Controls.Add(reset);
  var done=new Button{Text="完成",Left=320,Top=298,Width=130,Height=34};
  done.Click+=delegate{f.Close();};f.Controls.Add(done);
  f.FormClosed+=delegate{align=false;};f.Show();f.Activate();
 }
 [DllImport("user32.dll")]static extern bool SetProcessDpiAwarenessContext(IntPtr value);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool EnumDisplayDevices(string name,uint i,IntPtr data,uint flags);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool EnumDisplaySettings(string device,int mode,IntPtr mem);
 static Rectangle Target(){
  var mem=Marshal.AllocHGlobal(840);
  try{foreach(var s in Screen.AllScreens){
   if(s.Primary)continue;
     Marshal.WriteInt16(mem,68,220);Marshal.WriteInt16(mem,70,0);
     if(!EnumDisplaySettings(s.DeviceName,-1,mem)||Marshal.ReadInt32(mem,172)!=1920||Marshal.ReadInt32(mem,176)!=720)continue;
     var bounds=new Rectangle(Marshal.ReadInt32(mem,76),Marshal.ReadInt32(mem,80),1920,720);
   Marshal.WriteInt32(mem,840);
   if(EnumDisplayDevices(s.DeviceName,0,mem,0)&&Marshal.PtrToStringUni(IntPtr.Add(mem,328)).StartsWith(@"MONITOR\HIV1230\",StringComparison.OrdinalIgnoreCase))return bounds;
  }}finally{Marshal.FreeHGlobal(mem);}
  return Rectangle.Empty;
 }

 static readonly string stylePath=Path.Combine(root,"caps-style.txt");
 internal static volatile int CapsStyle=1;
 internal static void SelectLight(int n){
  File.WriteAllText(stylePath,n.ToString());CapsStyle=n;
 }
 static void Halo(Graphics g,float x,float y,float w,float h,Color c,int alpha){
  using(var path=new GraphicsPath()){
   path.AddEllipse(x-w,y-h,w*2,h*2);
   using(var b=new PathGradientBrush(path)){
    b.CenterColor=Color.FromArgb(alpha,c);b.SurroundColors=new[]{Color.FromArgb(0,c)};
    g.FillPath(b,path);
   }
  }
 }
 static void Ribbon(Graphics g,PointF[] line,Color c,float weight){
  using(var pen=new Pen(c)){
   pen.StartCap=pen.EndCap=LineCap.Round;pen.LineJoin=LineJoin.Round;
   // Keep the luminous core legible on bright wallpaper without wide bands.
   pen.Width=weight+10;pen.Color=Color.FromArgb(29,c);g.DrawLines(pen,line);
   pen.Width=weight+5;pen.Color=Color.FromArgb(104,c);g.DrawLines(pen,line);
   pen.Width=weight+2;pen.Color=c;g.DrawLines(pen,line);
   pen.Width=weight;pen.Color=Color.White;g.DrawLines(pen,line);
  }
 }
 static void Glint(Graphics g,float x,float y,Color c,float r){
  Halo(g,x,y,r*1.55f,r*1.55f,c,165);
  float w=r*.23f;
  using(var edge=new SolidBrush(c)){
   for(int i=0;i<2;i++){
    float a=r*(i==0?2.1f:1.7f),b=w*(i==0?1.8f:1);
    g.FillPolygon(i==0?(Brush)edge:Brushes.White,new[]{
     new PointF(x-a,y),new PointF(x-b,y-b),new PointF(x,y-a*.78f),new PointF(x+b,y-b),
     new PointF(x+a,y),new PointF(x+b,y+b),new PointF(x,y+a*.78f),new PointF(x-b,y+b)});
   }
  }
 }
 static void Star(Graphics g,float x,float y,Color c,float r){
  Halo(g,x,y,r*3,r*3,c,170);
  Halo(g,x,y,r*5,r*.45f,Color.White,235);
  Halo(g,x,y,r*.45f,r*3,Color.White,235);
  g.FillEllipse(Brushes.White,x-r*.32f,y-r*.32f,r*.64f,r*.64f);
 }
 static PointF Orbit(double a,float tilt,float h){
  float u=102*(float)Math.Cos(a),v=h*(float)Math.Sin(a);
  return new PointF(u*(float)Math.Cos(tilt)-v*(float)Math.Sin(tilt),u*(float)Math.Sin(tilt)+v*(float)Math.Cos(tilt));
 }
 internal const int FirstHole=8,LightCount=FirstHole+3;
 internal static void DrawLight(Graphics g,int n,float x,float y,double t){
  var state=g.Save();g.TranslateTransform(x,y);
  float pulse=(float)(.5+.5*Math.Sin(t*2.8));
  if(n>=FirstHole){BlackHole.Draw(g,n-FirstHole,t);g.Restore(state);return;}
  var c=Color.FromArgb(new[]{0x19eaff,0xb573ff,0x22ffbd,0xff983f,0xff4824,0xff35bc,0x64cbff,0x945aff}[n]|unchecked((int)0xff000000));
  Halo(g,0,0,111,66,c,18+(int)(13*pulse));
  if(n==0){
   var line=new PointF[101];
   for(int i=0;i<=100;i++){
    double a=i*Math.PI/50,cs=Math.Cos(a),sn=Math.Sin(a);
    line[i]=new PointF(89*Math.Sign(cs)*(float)Math.Pow(Math.Abs(cs),.34),48*Math.Sign(sn)*(float)Math.Pow(Math.Abs(sn),.34));
   }
   Ribbon(g,line,c,2.7f);
   float phase=(float)(t*.48%1)*100;
   for(int j=0;j<2;j++){
    int k=((int)phase+50*j)%100;
    var a=line[k];var b=line[k+1];float f=phase-(int)phase;
    Glint(g,a.X+(b.X-a.X)*f,a.Y+(b.Y-a.Y)*f,c,9+4*pulse);
   }
  }else if(n==1){
   for(int j=0;j<2;j++){
    float tilt=-.41f+.16f*(float)Math.Sin(t*1.5+j*3.14);
    float h=24+11*j+6*(float)Math.Sin(t*2+j);
    var line=new PointF[81];
    for(int i=0;i<=80;i++)line[i]=Orbit(i*Math.PI/40,tilt,h);
    Ribbon(g,line,j==0?c:Color.MediumSlateBlue,1.9f);
    var head=Orbit(t*(j==0?2.7:-2.1)+j*3,tilt,h);
    Glint(g,head.X,head.Y,c,11);
    for(int i=0;i<24;i++){
     var p=Orbit(i*2.4+t*.32,tilt,h+17*(float)Math.Sin(i*43));
     float r=1.15f+.65f*(float)Math.Sin(i*32+t*4);
     g.FillEllipse(Brushes.Lavender,p.X,p.Y,r*2,r*2);
    }
   }
  }else if(n==2){
   using(var brush=new LinearGradientBrush(new Point(0,-205),new Point(0,205),Color.Transparent,c)){
    var fade=Color.FromArgb(0,c);
    brush.InterpolationColors=new ColorBlend{Positions=new[]{0f,.38f,.5f,.62f,1f},Colors=new[]{fade,Color.FromArgb(24,c),Color.FromArgb(66,Color.LightCyan),Color.FromArgb(22,Color.Turquoise),fade}};
    using(var pen=new Pen(brush,2.4f)){
     for(int j=0;j<32;j++){
      var line=new PointF[51];
      for(int i=0;i<=50;i++){
       float v=(i-25)*8;
       line[i]=new PointF((float)((Math.Sin(t*1.6+v*.028+j*.06)*34+(j-16)*3.1)*Math.Abs(v)/130+Math.Sin(t+j)*6),v);
      }
      pen.Width=j%8==0?1.8f:2.4f;
      if(j%8==0)pen.Color=Color.FromArgb(175,167,255,248);
      else pen.Brush=brush;
      g.DrawLines(pen,line);
     }
    }
   }
   Halo(g,0,0,42,100,c,78);Glint(g,0,0,c,14+6*pulse);
  }else if(n==3){
   Halo(g,45,0,185,6,c,200);
   Halo(g,25,0,165,1.6f,Color.White,255);
   Halo(g,0,0,36,36,c,205);
   Glint(g,0,0,c,16+8*pulse);
   for(int i=0;i<36;i++){
    float f=(float)((i*.618+t*.21)%1),v=(float)Math.Sin(i*42+t)*55*f;
    float r=(float)Math.Sin(f*Math.PI)*2.6f;
    g.FillEllipse(Brushes.PeachPuff,f*192,v,r,r);
   }
  }else if(n==4){
   float radius=46+5*pulse;
   Halo(g,0,0,86,80,c,150);
   g.FillEllipse(Brushes.MidnightBlue,-radius,-radius,radius*2,radius*2);
   for(int j=0;j<3;j++){
    var arc=new PointF[39];
    for(int k=0;k<arc.Length;k++){
     double a=t*1.7+j*2.094+k*.055;
     arc[k]=Polar(a,radius+3*Math.Sin(a*9+t*4));
    }
    Ribbon(g,arc,j==0?Color.Gold:c,2.3f);Glint(g,arc[0].X,arc[0].Y,c,8);
   }
  }else if(n==5){
   for(int i=-6;i<=6;i++){
    float h=9+44*(float)Math.Pow(Math.Cos(t*3+i*.54),2);
    Ribbon(g,new[]{new PointF(i*14,-h),new PointF(i*14,h)},i<0?Color.DeepSkyBlue:c,2.2f);
   }
  }else if(n==6){
   for(int i=0;i<6;i++){
    double a=t*.46+i*Math.PI/3;
    var tip=Polar(a,66);var fork=Polar(a,37);
    Ribbon(g,new[]{PointF.Empty,tip},c,2);
    for(int side=-1;side<=1;side+=2){
     var delta=Polar(a+side*.8,21);
     Ribbon(g,new[]{fork,new PointF(fork.X+delta.X,fork.Y+delta.Y)},Color.Cyan,1.4f);
    }
    Glint(g,tip.X,tip.Y,c,4+3*pulse);
   }
  }else{
   for(int j=0;j<2;j++){
    var trail=new PointF[32];
    for(int i=0;i<trail.Length;i++){
     double a=t*2.1+j*Math.PI-i*.046;
     trail[i]=new PointF(94*(float)Math.Cos(a),51*(float)Math.Sin(a+.38*Math.Sin(2*a)));
    }
    Color tint=j==0?Color.DeepPink:Color.Cyan;
    Ribbon(g,trail,tint,2.5f);Glint(g,trail[0].X,trail[0].Y,tint,12);
   }
  }
  g.Restore(state);
 }
 static PointF Polar(double angle,double r){
  return new PointF((float)(Math.Cos(angle)*r),(float)(Math.Sin(angle)*r));
 }
 internal static void DrawStrike(Graphics g,int mode,float x,float y,float t,int seed){
  var state=g.Save();g.TranslateTransform(x,y);
  float fade=Math.Min(1,(1-t)*2);
  if(fade<=.015f){g.Restore(state);return;}
  Color tint=mode==4?Color.DodgerBlue:mode==5?Color.Gold:Color.Magenta;
  Halo(g,0,0,155,130,tint,(int)(160*fade));
  using(var aura=new Pen(tint,12))
  using(var core=new Pen(Color.White,3)){
   core.LineJoin=aura.LineJoin=LineJoin.Round;
   core.EndCap=aura.EndCap=LineCap.Round;
   for(int j=0;j<(mode==4?7:mode==5?16:5);j++){
    float alpha=fade;
    var line=new PointF[mode==4?15:mode==5?2:34];
    Color color=tint;
    if(mode==4){
     var rng=new Random(seed+j*3271+(int)(t*12));
     double a=j*.8976+seed*.01;
     double reach=310*(1-Math.Exp(-8*t))*(.76+.24*Math.Sin(j*43+seed));
     for(int k=1;k<line.Length;k++){
      var v=Polar(a,reach*k/14);
      var offset=Polar(a+Math.PI/2,(rng.NextDouble()-.5)*52);
      line[k]=new PointF(v.X+offset.X,v.Y+offset.Y);
     }
     alpha*=.5f+.5f*(float)rng.NextDouble();
     if(j%2==0)color=Color.MediumPurple;
    }else if(mode==5){
     float u=(t-j%5*.055f)*1.3f;
     if(u<=0||u>=1)continue;
     float px=(float)Math.Sin(j*43+seed)*185+110-u*300;
     float py=(float)Math.Cos(j*31)*72-180+u*410;
     line[0]=new PointF(px+92,py-125);line[1]=new PointF(px,py);
     alpha*=(float)Math.Sin(u*Math.PI);
     color=j%2==0?Color.OrangeRed:Color.Gold;
    }else{
     color=j%2==0?Color.DeepPink:Color.Cyan;
     for(int k=0;k<line.Length;k++){
      double a=t*7+j*1.25664+k*.058+seed*.01;
      line[k]=Polar(a,(45+k*5.8)*(1-Math.Exp(-7*t))+t*75);
     }
    }
    aura.Color=Color.FromArgb((int)(78*alpha),color);
    core.Color=Color.FromArgb((int)(255*alpha),color);
    g.DrawLines(aura,line);g.DrawLines(core,line);
    var end=line[line.Length-1];
    if(alpha>.15f)Star(g,end.X,end.Y,color,alpha*9);
   }
  }
  g.Restore(state);
 }
 sealed class Layer:Form{
  [DllImport("user32.dll")]static extern bool UpdateLayeredWindow(IntPtr h,IntPtr dst,ref Point pt,ref Size size,IntPtr dc,ref Point zero,uint key,ref uint blend,uint flags);
  [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int ht,uint flags);
  [DllImport("gdi32.dll")]static extern IntPtr CreateCompatibleDC(IntPtr h);
  [DllImport("gdi32.dll")]static extern bool DeleteDC(IntPtr dc);
  [DllImport("gdi32.dll")]static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
  [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr obj);
  [DllImport("gdi32.dll")]static extern IntPtr CreateDIBSection(IntPtr dc,int[] info,uint usage,out IntPtr data,IntPtr file,uint offset);
  protected override bool ShowWithoutActivation{get{return true;}}
  protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x080800A0;return p;}}
  readonly System.Diagnostics.Stopwatch time=System.Diagnostics.Stopwatch.StartNew();
  readonly bool[] pressed=new bool[keys.GetLength(0)];
  static readonly int[] palette={0x00eaff,0xff289b,0xffd217,0x9550ff,0x00ffaa,0xff6526};
  int serial,previous=-1;
  readonly Random burstRandom=new Random();
  readonly Firework.Pattern[] patterns=(Firework.Pattern[])Enum.GetValues(typeof(Firework.Pattern));
  int nextPattern;
  struct Drop{public Firework firework;public Color ink;public float x,y;public long at;}
  readonly System.Collections.Generic.List<Drop> waves=new System.Collections.Generic.List<Drop>();
  readonly System.Windows.Forms.Timer tick=new System.Windows.Forms.Timer{Interval=15};
  IntPtr dc,dib,old;
  Bitmap bitmap;Graphics screen;
  Rectangle area;
  long checkAt,nextFrame,nextDemo;int stage;bool lastAlign;
  public Layer(){
   ShowInTaskbar=false;FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
   AutoScaleMode=AutoScaleMode.None;
   dc=CreateCompatibleDC(IntPtr.Zero);
   IntPtr addr;dib=CreateDIBSection(dc,new int[]{40,1920,-720,2097153,0,0,0,0,0,0},0,out addr,IntPtr.Zero,0);
   old=SelectObject(dc,dib);
   bitmap=new Bitmap(1920,720,1920*4,System.Drawing.Imaging.PixelFormat.Format32bppPArgb,addr);
   screen=Graphics.FromImage(bitmap);screen.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   tick.Tick+=delegate{Step();};tick.Start();
  }
  protected override void Dispose(bool disposing){
   if(disposing&&dc!=IntPtr.Zero){tick.Dispose();screen.Dispose();bitmap.Dispose();SelectObject(dc,old);DeleteObject(dib);DeleteDC(dc);dc=IntPtr.Zero;}
   base.Dispose(disposing);
  }
  static float X(int x){return 960+(x-960)*sx*.01f+dx;}
  static float Y(int y){return 360+(y-360)*sy*.01f+dy;}
  void Add(int x,int y,long now){
   if(waves.Count>=10)waves.RemoveAt(0);
   var drop=new Drop{x=X(x),y=Y(y),at=now,ink=Color.FromArgb(palette[serial])};
   if(fx==3){
    drop.firework=new Firework(patterns[nextPattern],burstRandom);
    nextPattern=(nextPattern+1)%patterns.Length;
   }
   waves.Add(drop);serial=(serial+1)%palette.Length;
  }
  void Step(){
   if(!Connected){
    if(Visible)Hide();
    waves.Clear();stage=0;tick.Interval=80;checkAt=0;return;
   }
   long now=time.ElapsedMilliseconds;
   if(previous!=fx){previous=fx;waves.Clear();stage=0;Array.Clear(pressed,0,pressed.Length);if(!enabled)demo=false;}
   if(now>=checkAt){area=Target();checkAt=now+1800;}
   bool local=enabled||align;
   bool lit=CapsLit;
   if(!local){waves.Clear();stage=0;}
   if(area.IsEmpty||(!local&&!lit)){
    if(Visible)Hide();waves.Clear();tick.Interval=80;return;
   }
   int interval=local?15:30;
   if(tick.Interval!=interval)tick.Interval=interval;
   if(local){
   if(demo){demo=false;stage=3;nextDemo=0;}
   if(stage>0&&now>=nextDemo){Add(stage==3?390:stage==2?960:1530,stage==2?300:420,now);stage--;nextDemo=now+190;}
   for(int i=0;i<pressed.Length;i++){
    bool active=GetAsyncKeyState(keys[i,0])<0;
    if(active&&!pressed[i]){Add(keys[i,1],keys[i,2],now);nextFrame=0;}
    pressed[i]=active;
   }
   }
   waves.RemoveAll(delegate(Drop d){return now-d.at>(d.firework!=null?Firework.DurationMs:1060);});
   if(waves.Count==0&&!align&&!lit){if(Visible)Hide();return;}
   if(now<nextFrame&&align==lastAlign)return;
   lastAlign=align;nextFrame=now+(waves.Count==0&&!lit?95:29);
   screen.Clear(Color.Transparent);
   if(align){
    screen.Clear(Color.FromArgb(164,2,13,43));
    for(int i=0;i<pressed.Length;i++)screen.FillEllipse(Brushes.Cyan,X(keys[i,1])-9,Y(keys[i,2])-9,18,18);
   }
   foreach(var d in waves){
    float t=(now-d.at)/1060f,fade=(1-t)*(1-t);
    if(align){screen.FillEllipse(Brushes.Orange,d.x-34,d.y-34,68,68);continue;}
    if(fx>=4){DrawStrike(screen,fx,d.x,d.y,t,(int)(d.at%997));continue;}
    if(d.firework!=null){d.firework.Paint(screen,d.x,d.y,(int)(now-d.at),waves.Count);continue;}
    if(fx==2){
     Color c=d.ink;
     float r=18+695*t-211*t*t,a=(1-t)*(1-t*t);
     Ring(d,r,56,a*40,c.R,c.G,c.B);
     Ring(d,r,32,a*108,c.R,c.G,c.B);
     Ring(d,r,16,a*245,c.R,c.G,c.B);
     Ring(d,r,5,a*238,190+c.R/4,190+c.G/4,190+c.B/4);
     if(r>64)Ring(d,r-46,6,a*131,c.R,c.G,c.B);
     if(t<.29f){
      float f=1-t/.29f;
      for(int i=3;i>=1;i--){
       float h=14+i*15;
       using(var b=new SolidBrush(Color.FromArgb((int)(f*(240-52*i)),c)))screen.FillEllipse(b,d.x-h,d.y-h,h*2,h*2);
      }
      using(var b=new SolidBrush(Color.FromArgb((int)(250*f),Color.White)))screen.FillEllipse(b,d.x-16,d.y-16,32,32);
     }
     continue;
    }
    for(int k=0;k<3;k++){
     float r=15+650*t-148*t*t-k*52;if(r<=2)continue;
     float a=fade*(1-k*.22f);
     Ring(d,r,25,a*108,0,58,168);Ring(d,r,14,a*230,0,113,225);
     Ring(d,r,9,a*250,30,229,255);Ring(d,r,3,a*255,255,255,255);
    }
    if(t<.25f)using(var b=new SolidBrush(Color.FromArgb((int)(215*(1-t*4)),0,184,255)))screen.FillEllipse(b,d.x-32,d.y-32,64,64);
   }
   if(lit)DrawLight(screen,CapsStyle,X(105),Y(420),now*.001);
   screen.Flush();
   Point dest=area.Location,zero=new Point();Size size=area.Size;uint blend=0x01FF0000;
   UpdateLayeredWindow(Handle,IntPtr.Zero,ref dest,ref size,dc,ref zero,0,ref blend,2);
   if(!Visible){Show();SetWindowPos(Handle,new IntPtr(1),area.X,area.Y,1920,720,0x10);}
  }
  void Ring(Drop d,float r,float width,float a,int red,int green,int blue){
   if(a<1)return;
   using(var p=new Pen(Color.FromArgb((int)a,red,green,blue),width))screen.DrawEllipse(p,d.x-r,d.y-r,r*2,r*2);
  }
 }

 internal static int Mode {get{return fx;}}
 internal static void SetMode(int n){
  File.WriteAllText(fxFile,n.ToString());fx=n;enabled=n!=0;
 }
 internal static void Preview(){if(Connected&&enabled)demo=true;}
 internal static void Start(System.Windows.Threading.Dispatcher ui){
  Directory.CreateDirectory(root);Load();ReadMode();
  try{int n;if(File.Exists(stylePath)&&int.TryParse(File.ReadAllText(stylePath),out n)&&n>=0&&n<LightCount)CapsStyle=n;}catch(IOException){}catch(UnauthorizedAccessException){}
  try{CapsEnabled=!File.Exists(capsFile)||File.ReadAllText(capsFile).Trim()!="0";}catch(IOException){}catch(UnauthorizedAccessException){}
  var renderer=new Thread(RenderLoop){IsBackground=true};
  renderer.SetApartmentState(ApartmentState.STA);renderer.Start();
  Listen(@"Local\IceDemo45876",Preview);
  Listen(@"Local\IceFxChange45876",ReadMode);
  for(int i=0;i<6;i++){
   int n=i;
   Listen(@"Local\IceSelect45876_"+i,delegate{
    ui.BeginInvoke(new Action(delegate{
     if(!Connected)return;
     if(n==4){ControlPanel();return;}
     if(panel!=null&&!panel.IsDisposed)panel.Close();
     theme=n==5?4:n;Save();
    }));
   });
  }
 }
 [DllImport("user32.dll")]static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
 static volatile Layer layer;
 static void RenderLoop(){
  SetThreadDpiAwarenessContext(new IntPtr(-4));
  using(var surface=new Layer()){
   var handle=surface.Handle;layer=surface;
   if(!stop)Application.Run();
  }
 }
 static readonly System.Collections.Generic.List<Action> cleanup=new System.Collections.Generic.List<Action>();
 static void Listen(string name,Action action){
  var e=new EventWaitHandle(false,EventResetMode.AutoReset,name);
  var wait=ThreadPool.RegisterWaitForSingleObject(e,delegate{if(Connected)action();},null,-1,false);
  cleanup.Add(delegate{wait.Unregister(null);e.Dispose();});
 }
 internal static void Shutdown(){
  stop=true;foreach(var close in cleanup)close();
  if(panel!=null&&!panel.IsDisposed)panel.Close();
  if(layer!=null&&layer.IsHandleCreated)layer.BeginInvoke(new Action(Application.ExitThread));
 }
}
