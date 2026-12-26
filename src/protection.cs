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
  public bool enabled;
  bool away;
  int stable,unknown;
  Size resolution;
  void Capture(){
   saved.Clear();
   uint self=GetCurrentProcessId();
   EnumWindows(delegate(IntPtr h,IntPtr unused){
    // Skip tool windows, owned dialogs, other virtual desktops and borderless overlays.
    if(!IsWindowVisible(h)||IsIconic(h)||!IsWindowEnabled(h)||GetWindow(h,4)!=IntPtr.Zero ||
       (Style(h,-16)&0x20000)==0 || (Style(h,-20)&0x80)!=0)return true;
    uint pid;
    uint tid=GetWindowThreadProcessId(h,out pid);
    int cloaked;
    if(tid==0||pid==self||DwmGetWindowAttribute(h,14,out cloaked,4)!=0||cloaked!=0||
       !WF.Screen.FromHandle(h).Primary)return true;
    var pos=new Placement{length=Marshal.SizeOf(typeof(Placement))};
    if(GetWindowPlacement(h,ref pos)&&(pos.show==1||pos.show==3))
     saved.Add(new Entry{handle=h,process=pid,thread=tid,position=pos});
    return true;
   },IntPtr.Zero);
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
   if(!enabled){Reset(false);return;}
   if(dual||keyboardOnly)unknown=0;
   if(dual){
    if(away){
     // Allow Windows to finish rearranging the desktop before restoring.
     // Unminimize first: some apps ignore new bounds during the restore animation.
     if(++stable==3 && size==resolution){
      foreach(var item in saved)
       if(item.parked && item.Valid() && IsIconic(item.handle))ShowWindowAsync(item.handle,4);
     }
     if(stable>=4)Reset(size==resolution);
    }else{
     resolution=size;
     Capture();
    }
    return;
   }
   stable=0;
   if(keyboardOnly){
    if(!away&&saved.Count>0){away=true;Park();}
   }else if(++unknown>=6)Reset(false);
  }
 }
 readonly MainScreenProtection protection=new MainScreenProtection();
}
