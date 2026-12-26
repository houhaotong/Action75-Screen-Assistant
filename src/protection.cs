using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Drawing;
using WF=System.Windows.Forms;

partial class FloatDesk {
 sealed class MainScreenProtection {
  [StructLayout(LayoutKind.Sequential)]
  struct Placement {
   public int length,flags,show;
   public Point min,max;
   public int left,top,right,bottom;
  }
  sealed class Entry {
   public IntPtr handle;
   public uint process,thread;
   public Placement position;
   public bool parked;
   public bool Valid(){
    uint id;
    return GetWindowThreadProcessId(handle,out id)==thread && id==process && IsWindowVisible(handle);
   }
  }
  delegate bool Visit(IntPtr hwnd,IntPtr data);
  [DllImport("user32.dll")]static extern bool EnumWindows(Visit callback,IntPtr data);
  [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint process);
  [DllImport("kernel32.dll")]static extern uint GetCurrentProcessId();
  [DllImport("user32.dll")]static extern bool IsIconic(IntPtr hwnd);
  [DllImport("user32.dll")]static extern bool IsWindowEnabled(IntPtr hwnd);
  [DllImport("user32.dll",EntryPoint="GetWindowLongW")]static extern int Style(IntPtr hwnd,int index);
  [DllImport("user32.dll")]static extern bool GetWindowPlacement(IntPtr hwnd,ref Placement position);
  [DllImport("user32.dll")]static extern bool SetWindowPlacement(IntPtr hwnd,ref Placement position);
  [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(IntPtr hwnd,int attr,out int value,int size);
  readonly List<Entry> saved=new List<Entry>();
  public bool enabled,keepOnMain;
  bool away;
  int stable,unknown;
  Size resolution;
  void VisitApps(Action<Entry> visit){
   uint self=GetCurrentProcessId();
   EnumWindows(delegate(IntPtr h,IntPtr unused){
    // Skip tool windows, owned dialogs, other virtual desktops and borderless overlays.
    if(!IsWindowVisible(h)||IsIconic(h)||!IsWindowEnabled(h)||GetWindow(h,4)!=IntPtr.Zero ||
       (Style(h,-16)&0x20000)==0 || (Style(h,-20)&0x80)!=0)return true;
    uint pid;
    uint tid=GetWindowThreadProcessId(h,out pid);
    int cloaked;
    if(tid==0||pid==self||DwmGetWindowAttribute(h,14,out cloaked,4)!=0||cloaked!=0)return true;
    var pos=new Placement{length=Marshal.SizeOf(typeof(Placement))};
    if(GetWindowPlacement(h,ref pos)&&(pos.show==1||pos.show==3))
     visit(new Entry{handle=h,process=pid,thread=tid,position=pos});
    return true;
   },IntPtr.Zero);
  }
  [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out Bounds rect);
  [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
  [StructLayout(LayoutKind.Sequential)]
  struct Bounds {public int left,top,right,bottom;}
  readonly Dictionary<IntPtr,uint> onKeyboard=new Dictionary<IntPtr,uint>();
  int recheck;
  [DllImport("dwmapi.dll",EntryPoint="DwmGetWindowAttribute")]
  static extern int GetFrame(IntPtr hwnd,int attr,out Bounds rect,int size);
  static void KeepInside(Entry item,Rectangle main,Rectangle keyboard){
   Bounds frame,outer;
   IntPtr h=item.handle;
   // Visible edges exclude the invisible resize border of maximized windows.
   if(GetFrame(h,9,out frame,16)!=0 || !GetWindowRect(h,out outer))return;
   var visible=Rectangle.FromLTRB(frame.left,frame.top,frame.right,frame.bottom);
   if(!keyboard.IntersectsWith(visible) || !item.Valid())return;
   int left=Math.Max(main.Left,Math.Min(visible.Left,main.Right-visible.Width));
   int top=Math.Max(main.Top,Math.Min(visible.Top,main.Bottom-visible.Height));
   if(!main.IntersectsWith(visible)){
    left=main.Left+Math.Max(0,(main.Width-visible.Width)/2);
    top=main.Top+Math.Max(0,(main.Height-visible.Height)/2);
   }
   int dx=left-visible.Left,dy=top-visible.Top;
   if(dx!=0 || dy!=0)SetWindowPos(h,IntPtr.Zero,outer.left+dx,outer.top+dy,0,0,0x4015);
  }
  // WinForms caches DPI-scaled Screen.Bounds. DWM reports physical pixels.
  static Rectangle PhysicalDesktop(WF.Screen screen){
   IntPtr mem=Marshal.AllocHGlobal(220);
   try{
    Marshal.WriteInt16(mem,68,220);
    Marshal.WriteInt16(mem,70,0);
    if(!EnumDisplaySettings(screen.DeviceName,-1,mem))return Rectangle.Empty;
    return new Rectangle(Marshal.ReadInt32(mem,76),Marshal.ReadInt32(mem,80),
                         Marshal.ReadInt32(mem,172),Marshal.ReadInt32(mem,176));
   }finally{Marshal.FreeHGlobal(mem);}
  }
  void Capture(){
   saved.Clear();
   if(recheck==0)onKeyboard.Clear();
   var screens=WF.Screen.AllScreens;
   if(screens.Length!=2)return;
   var main=screens[0].Primary?screens[0]:screens[1];
   var keyboard=screens[0].Primary?screens[1]:screens[0];
   var physical=keepOnMain?PhysicalDesktop(keyboard):Rectangle.Empty;
   bool enforce=!physical.IsEmpty && WF.Control.MouseButtons==WF.MouseButtons.None;
   VisitApps(delegate(Entry item){
    if(enforce)KeepInside(item,main.WorkingArea,physical);
    if(!enabled)return;
    if(WF.Screen.FromHandle(item.handle).Primary)saved.Add(item);
    else if(recheck==0)onKeyboard[item.handle]=item.process;
   });
  }
  // Re-enumerate: apps may recreate windows or move themselves after Windows restores them.
  public void Recover(bool manual){
   if(!KeyboardDisplayPresent())return;
   var area=WF.Screen.PrimaryScreen.WorkingArea;
   VisitApps(delegate(Entry item){
    IntPtr h=item.handle;
    uint pid;
    if(!manual && onKeyboard.TryGetValue(h,out pid) && pid==item.process)return;
    Bounds r;
    var screen=WF.Screen.FromHandle(h);
    if(screen.Primary || !GetWindowRect(h,out r) || !item.Valid())return;
    int x=area.Left+Math.Max(0,(area.Width-(r.right-r.left))/2);
    int y=area.Top+Math.Max(0,(area.Height-(r.bottom-r.top))/2);
    // Keep size, stacking and focus; let each app handle its own DPI change.
    SetWindowPos(h,IntPtr.Zero,x,y,0,0,0x4015);
   });
  }
  void Park(){
   foreach(var item in saved){
    if(item.Valid()&&!IsIconic(item.handle)&&IsWindowEnabled(item.handle))
     item.parked=ShowWindowAsync(item.handle,7); // SW_SHOWMINNOACTIVE
   }
  }
  public void Reset(bool restoreLayout){
   if(away)foreach(var item in saved){
    if(!item.Valid())continue;
    if(!restoreLayout){
     if(item.parked&&IsIconic(item.handle))ShowWindowAsync(item.handle,item.position.show==3?3:4);
     continue;
    }
    if(!item.parked&&IsIconic(item.handle))continue;
    var pos=item.position;
    pos.flags=4; // WPF_ASYNCWINDOWPLACEMENT

    if(pos.show==1)pos.show=4;
    SetWindowPlacement(item.handle,ref pos);
   }
   saved.Clear();away=false;stable=0;
  }
  public void Tick(bool dual,bool keyboardOnly,Size size){
   if(!enabled){
    Reset(false);recheck=0;onKeyboard.Clear();
    if(dual && keepOnMain)Capture();
    return;
   }
   if(dual||keyboardOnly)unknown=0;
   if(dual){
    if(away){
     // Allow Windows to finish rearranging the desktop before restoring.
     // Unminimize first: some apps ignore new bounds during the restore animation.
     if(++stable==3 && size==resolution){
      foreach(var item in saved)
       if(item.parked && item.Valid() && IsIconic(item.handle))ShowWindowAsync(item.handle,4);
     }
     if(stable>=4){Reset(size==resolution);recheck=10;}
    }else{
     if(recheck>0){
      if(recheck==10 || recheck==7 || recheck==1)Recover(false);
      recheck--;
     }
     resolution=size;
     Capture();
    }
    return;
   }
   stable=0;
   if(keyboardOnly){
    if(!away){away=true;Park();}
   }else if(++unknown>=6)Reset(false);
  }
 }
 readonly MainScreenProtection protection=new MainScreenProtection();
}
