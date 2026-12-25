using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Web.Script.Serialization;
using WF=System.Windows.Forms;

partial class FloatDesk {
 sealed class Wallpaper {
  public string ProjectPath,Entry,Title,Kind,Id,Preview;
  public bool Matches(string file){
   return string.Equals(Entry,file,StringComparison.OrdinalIgnoreCase)||string.Equals(ProjectPath,file,StringComparison.OrdinalIgnoreCase);
  }
 }
 const int PerPage=8;
 Wallpaper[] library=new Wallpaper[0];
 int sheet,scanVersion;
 string activeFile="",customRoot;
 bool loaded,favoritesOnly;
 readonly HashSet<string> favorites=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 static string FavoriteFile {get{return Path.Combine(Path.GetDirectoryName(folderSetting),"favorites.txt");}}
 void ToggleFavorite(Wallpaper item){
  if(!Action75Keyboard.Present()){Refresh();return;}
  string key=item.ProjectPath;
  bool removing=favorites.Remove(key);
  if(!removing)favorites.Add(key);
  try{
   Directory.CreateDirectory(Path.GetDirectoryName(FavoriteFile));
   string temp=FavoriteFile+".new";
   File.WriteAllLines(temp,favorites);
   if(File.Exists(FavoriteFile)){
    try{File.Replace(temp,FavoriteFile,null);}
    catch(IOException){File.Copy(temp,FavoriteFile,true);}
    catch(UnauthorizedAccessException){File.Copy(temp,FavoriteFile,true);}
   }else File.Move(temp,FavoriteFile);
  }catch(Exception){
   if(removing)favorites.Add(key);else favorites.Remove(key);
   Notice("无法保存收藏，请检查本地目录权限",true);return;
  }
  ShowLibrary();
 }
 static readonly string folderSetting=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FloatDesk","library.txt");
 static string Asset(string dir,string name){
  if(string.IsNullOrWhiteSpace(name)||Path.IsPathRooted(name)||name.Contains(":"))return null;
  string f=Path.GetFullPath(Path.Combine(dir,name));
  return f.StartsWith(dir+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)&&File.Exists(f)?f:null;
 }
 static string Field(Dictionary<string,object> data,string key){
  object value;return data.TryGetValue(key,out value)?value as string:null;
 }
 static Wallpaper ReadWallpaper(string dir){
  string file=Path.Combine(dir,"project.json");
  if(!File.Exists(file))return null;
  var json=new JavaScriptSerializer{MaxJsonLength=16777216};
  var data=json.Deserialize<Dictionary<string,object>>(File.ReadAllText(file));
  string type=(Field(data,"type")??"").ToLowerInvariant();
  string entry=Asset(dir,Field(data,"file"));
  if(type==""&&entry!=null&&entry.EndsWith(".json",StringComparison.OrdinalIgnoreCase)
     &&dir.StartsWith(Path.Combine(engine,"projects","defaultprojects")+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))type="scene";
  string kind;
  if(type=="scene"){
   kind="场景";entry=Asset(dir,"scene.pkg")??entry;
  }else if(type=="video")kind="视频";
  else if(type=="web")kind="网页";
  else return null;
  if(entry==null)return null;
  string id=Path.GetFileName(dir),title=Field(data,"title");
  if(string.IsNullOrWhiteSpace(title)||title.StartsWith("ui_"))title=id;
  return new Wallpaper{Id=id,Title=title.Trim(),Kind=kind,ProjectPath=file,Entry=entry,Preview=Asset(dir,Field(data,"preview"))};
 }
 static Wallpaper[] ScanLibrary(string extra){
  var items=new List<Wallpaper>();
  var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(string root in new[]{Path.GetFullPath(Path.Combine(engine,@"..\..\workshop\content\431960")),Path.Combine(engine,@"projects\myprojects"),Path.Combine(engine,@"projects\defaultprojects"),extra}){
   if(!Directory.Exists(root))continue;
   string[] dirs;
   try{dirs=File.Exists(Path.Combine(root,"project.json"))?new[]{root}:Directory.GetDirectories(root);}
   catch(IOException){continue;}catch(UnauthorizedAccessException){continue;}
   foreach(string dir in dirs.OrderByDescending(x=>x)){
    if(!seen.Add(dir))continue;
    try{var item=ReadWallpaper(dir);if(item!=null)items.Add(item);}
    catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex.Message);}
   }
  }
  return items.ToArray();
 }
 async void Scan(){
  int version=++scanVersion;
  string root=customRoot;
  Get<TextBlock>("Count").Text="正在读取壁纸…";
  try{
   var items=await Task.Run(()=>ScanLibrary(root));
   if(version!=scanVersion)return;
   library=items;loaded=true;sheet=0;ShowLibrary();Refresh();
  }catch(Exception){Get<TextBlock>("Count").Text="读取失败，请检查壁纸目录";}
 }
 static BitmapImage Thumbnail(string path){
  if(path==null)return null;
  try{
   using(var stream=File.OpenRead(path)){
    var img=new BitmapImage();img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;
    img.DecodePixelWidth=360;img.StreamSource=stream;img.EndInit();img.Freeze();return img;
   }
  }catch(Exception){return null;}
 }
 void ShowLibrary(){
  string q=Get<TextBox>("Search").Text.Trim();
  var filtered=library.Where(w=>(!favoritesOnly||favorites.Contains(w.ProjectPath))&&(w.Title+" "+w.Id+" "+w.Kind).IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0).ToArray();
  int pages=Math.Max(1,(filtered.Length+PerPage-1)/PerPage);
  sheet=Math.Max(0,Math.Min(sheet,pages-1));
  Get<TextBlock>("Count").Text=filtered.Length+(favoritesOnly?" 张收藏":" 张壁纸")+"     ·     "+(sheet+1)+" / "+pages+" 页";
  Get<Button>("BackPage").IsEnabled=sheet>0;
  Get<Button>("MorePage").IsEnabled=sheet+1<pages;
  var grid=Get<System.Windows.Controls.Primitives.UniformGrid>("LibraryCards");
  grid.Children.Clear();
  Get<TextBlock>("Empty").Text=filtered.Length!=0?"":favoritesOnly&&q.Length==0?"在「我的壁纸」点击右上角的 ☆，就能在这里看到收藏。":library.Length==0?"没有找到可用壁纸，请选择 431960 或项目所在的文件夹。":"没有匹配的壁纸，试试其他名称或编号。";
  foreach(var w in filtered.Skip(sheet*PerPage).Take(PerPage)){
   bool on=w.Matches(activeFile);
   var b=new Button{Margin=new Thickness(5),Padding=new Thickness(0),ToolTip=w.Title+"\n"+w.ProjectPath,BorderBrush=Ink(on?"#65EFDA":"#334258")};
   System.Windows.Automation.AutomationProperties.SetName(b,w.Title);
   var box=new StackPanel{Width=192};
   var thumb=Thumbnail(w.Preview);
   var cover=new Border{Height=102,CornerRadius=new CornerRadius(8,8,0,0),Background=Ink("#101725")};
   if(thumb!=null)cover.Background=new ImageBrush(thumb){Stretch=Stretch.UniformToFill};
   else cover.Child=new TextBlock{Text=w.Kind,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
   box.Children.Add(cover);
   box.Children.Add(new TextBlock{Text=w.Title,Margin=new Thickness(9,7,9,2),TextTrimming=TextTrimming.CharacterEllipsis,FontWeight=FontWeights.SemiBold});
   box.Children.Add(new TextBlock{Text=on?"✓  使用中":w.Kind+"  ·  "+w.Id,Margin=new Thickness(9,0,9,6),FontSize=11,Foreground=Ink(on?"#79FFEA":"#9FB3CC"),TextTrimming=TextTrimming.CharacterEllipsis});
   b.Content=box;b.Click+=delegate{Pick(w);};
   var cell=new Grid();cell.Children.Add(b);
   bool saved=favorites.Contains(w.ProjectPath);
   var star=new Button{Content=saved?"★":"☆",Width=34,Height=32,FontSize=21,Padding=new Thickness(0),
    Background=Ink("#E4111929"),Foreground=Ink(saved?"#FFCB63":"#FFFFFF"),
    HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(0,12,12,0),
    ToolTip=saved?"取消收藏":"收藏壁纸"};
   System.Windows.Automation.AutomationProperties.SetName(star,(saved?"取消收藏 ":"收藏 ")+w.Title);
   star.Click+=delegate{ToggleFavorite(w);};cell.Children.Add(star);grid.Children.Add(cell);
  }
 }
 void SetupLibrary(){
  try{if(File.Exists(FavoriteFile))favorites.UnionWith(File.ReadAllLines(FavoriteFile));}
  catch(Exception){Notice("读取收藏失败",true);}
  try{if(File.Exists(folderSetting))customRoot=File.ReadAllText(folderSetting);}catch(IOException){}catch(UnauthorizedAccessException){}
  Get<TextBox>("Search").TextChanged+=delegate{sheet=0;if(loaded)ShowLibrary();};
  Get<Button>("Rescan").Click+=delegate{Scan();};
  Get<Button>("BackPage").Click+=delegate{sheet--;ShowLibrary();};
  Get<Button>("MorePage").Click+=delegate{sheet++;ShowLibrary();};
  Get<Button>("Folder").Click+=delegate{
   using(var dialog=new WF.FolderBrowserDialog{Description="选择额外的壁纸库目录或单个壁纸项目文件夹",ShowNewFolderButton=false}){
    if(dialog.ShowDialog()!=WF.DialogResult.OK||!Action75Keyboard.Present())return;
    customRoot=dialog.SelectedPath;
    try{Directory.CreateDirectory(Path.GetDirectoryName(folderSetting));File.WriteAllText(folderSetting,customRoot);}
    catch(Exception){Notice("本次可用，但未能保存目录",true);}
    Get<TextBox>("Search").Clear();Scan();
   }
  };
 }
}
