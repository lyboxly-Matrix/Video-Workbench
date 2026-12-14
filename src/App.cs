using System;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Xml.Linq;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Win32;
using System.Globalization;
using System.Threading;
using F=System.IO.File;
using P=System.IO.Path;

[ComImport,Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Factory{void GetImage(System.Drawing.Size size,int flags,out IntPtr handle);}
partial class Desk:Window{
 const string Blue="#72EDDA", Ink="#F5FAFF", Sub="#B4C7D7", Line="#354D6275", Gray="#49071827", Light="#304CC6BD", White="Transparent", Green="#80EFAC";
 static readonly string[] Names={"抖音","小红书","视频号","快手"},Colors={"#17191F","#F22C4B","#F59119","#FD5A16"},Urls={"https://creator.douyin.com/creator-micro/content/upload","https://creator.xiaohongshu.com/publish/publish","https://channels.weixin.qq.com/platform/post/create","https://cp.kuaishou.com/article/publish/video"},Homes={"https://creator.douyin.com/","https://creator.xiaohongshu.com/","https://channels.weixin.qq.com/","https://cp.kuaishou.com/"},States={"草稿","待确认","审核中","已发布","需修改"},Keys={"plays","likes","comments","shares","saves"},Labels={"播放","点赞","评论","分享","收藏"};
 static readonly string Dir=P.Combine(AppDomain.CurrentDomain.BaseDirectory,"工作台数据"),Db=P.Combine(Dir,"作品.xml");
 bool[] active={true,true,true,true};XElement db,item; int page,tab=-1,filter=-1; string search="",scope="全部状态",notice=""; bool dirty; DispatcherTimer timer=new DispatcherTimer();TextBlock status,auto;StackPanel queue;
 static string V(XElement e,string k){return (string)e.Attribute(k)??"";}
 static void Set(XElement e,string k,object v){e.SetAttributeValue(k,v);}
 static string Now(){return DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");}
 static XElement Ch(XElement e,int i){return e.Elements("channel").ElementAt(i);}
 static string Val(XElement e,int i,string k){return V(i>=0&&V(Ch(e,i),"own")=="1"?Ch(e,i):e,k);}
 static string WorkTitle(XElement e){return V(e,"title").Trim()==""?P.GetFileName(V(e,"file")):V(e,"title");}
 static string State(XElement e){return V(e,"state");}
 static int Count(XElement e){return e.Elements("channel").Count(x=>V(x,"on")=="1");}
 static string Desc(XElement e,int i){return (Val(e,i,"body").Trim()+"\r\n"+Val(e,i,"tags").Trim()).Trim();}
 static IEnumerable<int> All=Enumerable.Range(0,4);
 static XElement Create(string path){
 var e=new XElement("video",new XAttribute("id",Guid.NewGuid().ToString("N")),new XAttribute("file",path),new XAttribute("title",P.GetFileNameWithoutExtension(path)),new XAttribute("created",Now()));
 foreach(int i in All)e.Add(new XElement("channel",new XAttribute("name",Names[i]),new XAttribute("on",1),new XAttribute("state",States[0])));
 return e;
 }
 void Save(){
 if(!dirty)return;
 Directory.CreateDirectory(Dir);
 var tmp=Db+".tmp";db.Save(tmp);XElement.Load(tmp);
 if(F.Exists(Db))F.Replace(tmp,Db,Db+".bak");else F.Move(tmp,Db);
 dirty=false;if(auto!=null)auto.Text="已保存";
 }
 void Change(){if(item==null&&pending!=null)Set(pending,"draft",1);dirty=true;if(auto!=null)auto.Text="保存中…";timer.Stop();timer.Start();}
 void Act(Action f){try{f();}catch(Exception ex){MessageBox.Show(ex.Message,"操作未完成",MessageBoxButton.OK,MessageBoxImage.Warning);}}
 void Say(string msg){notice=msg;if(status!=null){status.Text=msg;status.ToolTip=msg;}}
 static void Open(string url){Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}
 static void Check(XElement e){if(!F.Exists(V(e,"file")))throw new Exception("找不到原视频，请在编辑页重新定位文件。");}
 static Brush B(string h){return (Brush)new BrushConverter().ConvertFromString(h==Blue?Accent:h);}
 static Thickness M(double l=0,double t=0,double r=0,double b=0){return new Thickness(l,t,r,b);}
 static TextBlock T(string s,double size=14,string color=Ink,bool bold=false){
 return new TextBlock{Text=s,FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,Foreground=B(color),VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};}
 static StackPanel Stack(bool horiz=false){return new StackPanel{Orientation=horiz?Orientation.Horizontal:Orientation.Vertical};}
 static Grid G(string cols="*",string rows="*"){
 Grid g=new Grid();foreach(var x in cols.Split(','))g.ColumnDefinitions.Add(new ColumnDefinition{Width=Len(x)});
 foreach(var x in rows.Split(','))g.RowDefinitions.Add(new RowDefinition{Height=Len(x)});return g;}
 static GridLength Len(string x){return (GridLength)new GridLengthConverter().ConvertFromString(x);}
 static A Add<A>(Panel p,A a,int c=0,int r=0,Thickness? m=null)where A:FrameworkElement{Grid.SetRow(a,r);Grid.SetColumn(a,c);if(m!=null)a.Margin=m.Value;p.Children.Add(a);return a;}
 static Border Box(UIElement child,string bg=White,string border=Line,double radius=0,Thickness? edge=null){return new Border{Child=child,Background=B(bg),BorderBrush=B(border),CornerRadius=new CornerRadius(radius),BorderThickness=edge??new Thickness(1)};}
 static ScrollViewer Scroll(UIElement v){return new ScrollViewer{Content=v,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,CanContentScroll=false};}
 Button Btn(object label,Action f,string type="",double height=34){
 var a=new Button{Content=label,Height=height,Padding=M(13,0,13),FontSize=13,Cursor=Cursors.Hand,Background=B(type=="sel"?"#22"+Accent.Substring(1):type==""?"#3046667D":"Transparent"),BorderThickness=new Thickness(type=="flat"||type=="link"?0:1),BorderBrush=B(type=="sel"?"#90"+Accent.Substring(1):type=="primary"?"#BCFFFFFF":"#505D8599"),Foreground=B(type=="primary"?"#032B2F":type=="link"||type=="sel"?Accent:Ink),HorizontalContentAlignment=HorizontalAlignment.Center};
 if(type=="primary"){a.Background=Linear("#CAFFFF",Accent,60);a.FontWeight=FontWeights.Bold;}a.Click+=delegate{Act(f);};return a;}
 TextBox Input(string value,Action<string> change,bool multi=false){
 var t=new TextBox{Text=value,AcceptsReturn=multi,TextWrapping=multi?TextWrapping.Wrap:TextWrapping.NoWrap,VerticalContentAlignment=multi?VerticalAlignment.Top:VerticalAlignment.Center,VerticalScrollBarVisibility=multi?ScrollBarVisibility.Auto:ScrollBarVisibility.Hidden,Padding=multi?M(10,9,10,9):M(10),Foreground=B(Ink),BorderBrush=B("#44557789"),Background=B("#69041221"),MinHeight=36};
 t.TextChanged+=delegate{change(t.Text);};return t;}
 static FrameworkElement Symbol(string data,string col,double size=17){
 return new Viewbox{Height=size,Width=size,Child=new System.Windows.Shapes.Path{Data=Geometry.Parse(data),Stroke=B(col),StrokeThickness=1.65,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,Fill=Brushes.Transparent}};}
 static FrameworkElement Logo(int i){
 var g=G();g.Height=g.Width=26;
 if(i==1)Add(g,T("小红书",8.3,Ink,true)).HorizontalAlignment=HorizontalAlignment.Center;
 else{var v=Symbol(i==0?"M14,15 A5,5 0 1 1 10,10 M14,15 L14,2 Q15,7 20,7":i==2?"M11,6 C2,-3 -4,11 5,13 C12,16 14,0 21,6 C28,12 18,21 12,14 Q5,8 4,10":"M3,9 L19,9 Q22,9 22,12 L22,19 Q22,22 19,22 L3,22 Q0,22 0,19 L0,12 Q0,9 3,9 M14,15.5 A3,3 0 1 1 8,15.5 A3,3 0 1 1 14,15.5 M9,3 A3,3 0 1 1 3,3 A3,3 0 1 1 9,3 M19,3 A3,3 0 1 1 13,3 A3,3 0 1 1 19,3",Ink,16);
 ((System.Windows.Shapes.Path)((Viewbox)v).Child).StrokeThickness=2.7;Add(g,v);}
 var b=Box(g,Colors[i],Colors[i],6,new Thickness(0));b.VerticalAlignment=VerticalAlignment.Center;b.HorizontalAlignment=HorizontalAlignment.Center;return b;}
 static StackPanel Brand(int i){var h=Stack(true);Add(h,Logo(i));Add(h,T(Names[i],14,Ink,true),0,0,M(9));return h;}
 [DllImport("shell32.dll",CharSet=CharSet.Unicode,PreserveSig=false)]
 static extern void SHCreateItemFromParsingName(string path,IntPtr ctx,ref Guid id,[MarshalAs(UnmanagedType.Interface)]out Factory obj);
 [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr obj);
 static BitmapSource Thumb(string path){
 Factory obj=null;IntPtr h=IntPtr.Zero;try{var id=typeof(Factory).GUID;SHCreateItemFromParsingName(path,IntPtr.Zero,ref id,out obj);
 obj.GetImage(new System.Drawing.Size(560,320),1|8,out h);
 var img=System.Windows.Interop.Imaging.CreateBitmapSourceFromHBitmap(h,IntPtr.Zero,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());img.Freeze();return img;}
 catch{return null;}finally{if(h!=IntPtr.Zero)DeleteObject(h);if(obj!=null)Marshal.ReleaseComObject(obj);}}
 static string Info(string path){
 var file=new FileInfo(path);string result=(file.Length/1048576.0).ToString("0.##")+" MB";
 try{dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));dynamic folder=shell.NameSpace(file.DirectoryName);dynamic o=folder.ParseName(file.Name);
 var w=Convert.ToInt32(o.ExtendedProperty("System.Video.FrameWidth"));var h=Convert.ToInt32(o.ExtendedProperty("System.Video.FrameHeight"));var d=Convert.ToInt64(o.ExtendedProperty("System.Media.Duration"));if(w>0)result=w+" × "+h+"    ·    "+result;if(d>0)result=TimeSpan.FromTicks(d).ToString(d>=36000000000L?@"hh\:mm\:ss":@"mm\:ss")+"    ·    "+result;
 }catch{}return result;}
 const string types=".mp4 .mkv .mov .avi .wmv .m4v .webm .flv .ts .mpg .mpeg";
 void Pick(bool locate=false){
 var d=new OpenFileDialog{Multiselect=!locate,Filter="视频文件|*"+types.Replace(" ",";*")};if(d.ShowDialog()!=true)return;
 if(!locate)Import(d.FileNames);else{if(db.Elements("video").Any(x=>x!=item&&Same(V(x,"file"),d.FileName)))throw new Exception("此文件已有作品记录。");
 if(MessageBox.Show("将当前作品关联到 "+d.SafeFileName+"？原有发布记录与数据将保留。","重新定位",MessageBoxButton.OKCancel)==MessageBoxResult.OK){Set(item,"file",d.FileName);Change();Render();}}}
 static bool Same(string a,string b){return string.Equals(a,b,StringComparison.OrdinalIgnoreCase);}
 void Import(string[] paths){
 int n=0;XElement first=null;
 foreach(var path in paths){if(!F.Exists(path)||!types.Split(' ').Contains(P.GetExtension(path).ToLowerInvariant())||new FileInfo(path).Length==0)continue;
 var x=db.Elements("video").FirstOrDefault(y=>Same(V(y,"file"),path));if(x==null){x=Create(path);
 if(item==null){foreach(var att in pending.Attributes())if(att.Name!="file"&&att.Name!="id"&&att.Name!="created"&&att.Name!="draft"&&att.Value!="")Set(x,att.Name.LocalName,att.Value);
 x.ReplaceNodes(pending.Elements().Select(c=>new XElement(c)));}else foreach(int j in All)Set(Ch(x,j),"on",active[j]?1:0);db.AddFirst(x);n++;Change();}if(first==null)first=x;}
 if(first!=null){if(item==null&&n>0){pending.Remove();pending=Create("");pending.Name="pending";db.Add(pending);}item=first;page=0;tab=-1;search="";}
 Say("新增 "+n+" 条作品"+(paths.Length>n?"，已跳过 "+(paths.Length-n)+" 个重复或无效文件":""));Render();}

 void Forget(XElement x){
 if(jobs.Count>0)throw new Exception("请先关闭正在准备发布的助手浏览器。");
 if(MessageBox.Show(this,"从工作台移除「"+WorkTitle(x)+"」及其本地文案、记录和统计？原视频和平台作品会保留。","移除记录",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
 x.Remove();if(item==x){item=db.Elements("video").FirstOrDefault();tab=-1;}Change();library.Close();}
 void List(){queue.Children.Clear();foreach(var x in db.Elements("video").Where(Matches)){
 var g=G("*","26,20");Add(g,T(WorkTitle(x),14,x==item?Blue:Ink,true));int n=x.Elements().Count(y=>State(y)=="已发布");Add(g,T((n==0?"未发布":"已发布 "+n+" 个平台")+"   ·   "+V(x,"created").Substring(5,11),12,Sub),0,1);
 var a=Btn(g,()=>{item=x;tab=-1;library.Close();},x==item?"sel":"flat",60);a.HorizontalContentAlignment=HorizontalAlignment.Stretch;a.ToolTip=V(x,"file")+"\n右键管理作品";var menu=new ContextMenu();var folder=new MenuItem{Header="打开所在文件夹"};folder.Click+=delegate{Act(()=>Open(P.GetDirectoryName(V(x,"file"))));};var rm=new MenuItem{Header="移除本地记录…"};rm.Click+=delegate{Act(()=>Forget(x));};menu.Items.Add(folder);menu.Items.Add(rm);a.ContextMenu=menu;Add(queue,a,0,0,M(0,0,0,3));}
 if(queue.Children.Count==0)Add(queue,T(search==""?"暂无作品":"没有匹配的作品",13,Sub),0,0,M(12,14)).TextAlignment=TextAlignment.Center;}
 bool Matches(XElement x){return (WorkTitle(x)+" "+P.GetFileName(V(x,"file"))).IndexOf(search.Trim(),StringComparison.OrdinalIgnoreCase)>=0;}
 FrameworkElement Platforms(){
 var p=Stack();p.Margin=new Thickness(28);Add(p,T("创作者后台",17,Ink,true));Add(p,T("使用默认浏览器登录，账号与登录状态由各平台管理。",13,Sub),0,0,M(0,10,0,24));
 foreach(int i in All){var g=G("155,*,Auto,Auto");g.Height=69;Add(g,Brand(i));Add(g,T(new Uri(Homes[i]).Host,14,Sub),1);Add(g,Btn("进入后台",()=>Open(Homes[i])),2);Add(g,Btn("发布入口 ↗",()=>Open(Urls[i]),"link"),3,0,M(10));Add(p,Box(g,White,Line,0,M(0,0,0,1)));}
 Add(p,T("本地资料",15,Ink,true),0,0,M(0,35,0,8));var d=Add(p,G("*,Auto"));Add(d,T(Dir,13,Sub));Add(d,Btn("打开目录",()=>{Directory.CreateDirectory(Dir);Open(Dir);}),1);return Scroll(p);}

 Dictionary<int,Process> jobs=new Dictionary<int,Process>();string[] notes=new string[4];Action refresh;
 void Note(int i,string s){notes[i]=s;Say(Names[i]+" · "+s);if(refresh!=null)refresh();}
 static string PythonPath(){
 string[] dirs=(Environment.GetEnvironmentVariable("PATH")??"").Split(';');
 return new[]{@"D:\Python311\python.exe"}.Concat(dirs.Where(y=>P.IsPathRooted(y)).Select(y=>P.Combine(y.Trim('"'),"python.exe"))).FirstOrDefault(y=>F.Exists(y)&&F.Exists(P.Combine(P.GetDirectoryName(y),@"Lib\site-packages\playwright\__init__.py")));}
 void Launch(XElement e,int i){
 Check(e);if(jobs.ContainsKey(i))throw new Exception("请先处理并关闭该平台上次打开的助手浏览器。");
 var python=PythonPath();if(python==null)throw new Exception("自动填表需要 Python 和 Playwright。仍可用「打开网页」手动发布。");
 Directory.CreateDirectory(Dir);var session=P.Combine(Dir,"浏览器");
 string code;using(var sr=new StreamReader(typeof(Desk).Assembly.GetManifestResourceStream("assist.py")))code=Convert.ToBase64String(Encoding.UTF8.GetBytes(sr.ReadToEnd()));
 var psi=new ProcessStartInfo(python,"-I -X utf8 -c \"import base64;exec(base64.b64decode('"+code+"'))\" \""+session+"\""){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,WorkingDirectory=Dir};
 var p=new Process{StartInfo=psi,EnableRaisingEvents=true};
 p.OutputDataReceived+=(o,a)=>{if(!string.IsNullOrEmpty(a.Data))Dispatcher.BeginInvoke(new Action(()=>Note(i,a.Data)));};
 p.Exited+=delegate{Dispatcher.BeginInvoke(new Action(()=>{jobs.Remove(i);if(p.ExitCode!=0)Note(i,"启动异常，请检查环境或使用手动入口");else Note(i,"助手浏览器已关闭，请核对记录");p.Dispose();}));};
 var c=Ch(e,i);
 Set(c,"state",States[1]);Set(c,"updated",Now());Change();Save();
 p.Start();jobs.Add(i,p);p.BeginOutputReadLine();p.BeginErrorReadLine();
 string data=new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(new{site=i,url=Urls[i],file=V(e,"file"),title=Val(e,i,"title").Trim(),body=Desc(e,i)});
 using(var stream=p.StandardInput.BaseStream){byte[] raw=Encoding.UTF8.GetBytes(data+"\n");stream.Write(raw,0,raw.Length);}
 Note(i,"正在启动 Edge…");}
 void StartJobs(XElement e,int[] list,Window owner){
 if(list.Length==0)throw new Exception("没有可自动准备的草稿。已有记录请先核对，避免重复上传。");
 if(MessageBox.Show(owner,"将把「"+WorkTitle(e)+"」上传到 "+string.Join("、",list.Select(i=>Names[i]))+" 的官方编辑页。\n请确认账号和视频、配乐的发布权限。最终由你在网页点击发布。","确认上传 "+list.Length+" 个平台",MessageBoxButton.OKCancel,MessageBoxImage.Question,MessageBoxResult.Cancel)!=MessageBoxResult.OK)return;
 foreach(int i in list)Act(()=>Launch(e,i));}
 void Assistant(XElement e){
 Check(e);Save();foreach(int j in All)if(!jobs.ContainsKey(j))notes[j]=null;var win=Pop(this,"发布助手",452,646);win.Topmost=true;win.WindowStartupLocation=WindowStartupLocation.Manual;
 var area=SystemParameters.WorkArea;win.Left=area.Right-win.Width-20;win.Top=area.Top+Math.Max(0,(area.Height-win.Height)/2);
 var ids=All.Where(j=>V(Ch(e,j),"on")=="1").ToArray();int pick=ids.First();Action draw=null;
 draw=()=>{
 int i=pick;var c=Ch(e,i);var g=Stack();g.Margin=M(18,16,18,12);Mount(win,Scroll(g));
 var h=Add(g,G("*,Auto"));Add(h,T(WorkTitle(e),15,Ink,true));var pin=Add(h,new CheckBox{IsChecked=win.Topmost,Content="置顶",FontSize=13,VerticalAlignment=VerticalAlignment.Center},1);pin.Click+=delegate{win.Topmost=pin.IsChecked==true;};
 var row=Add(g,G("*,*,*,*"),0,0,M(0,16,0,15));
 foreach(int j in All){var a=Add(row,Btn(Names[j],()=>{pick=j;draw();},i==j?"sel":""),j,0,M(2,0,2));a.IsEnabled=ids.Contains(j);}
 var bar=Add(g,G("*,Auto"));Add(bar,Brand(i));Add(bar,Btn(State(c)+"  ·  记录结果",()=>{Record(e,i,win);draw();},"link"),1);
 var note=Add(g,T(notes[i]??"等待操作",13,Sub),0,0,M(0,8,0,14));refresh=()=>{note.Text=notes[i]??"等待操作";};
 var actions=Add(g,G("*,*"));
 Add(actions,Btn("上传并填表",()=>{StartJobs(e,new[]{i},win);draw();},"primary",38),0,0,M(0,0,5)).IsEnabled=!jobs.ContainsKey(i)&&(State(c)==States[0]||State(c)==States[4]);
 Add(actions,Btn("批量上传草稿",()=>{StartJobs(e,ids.Where(j=>State(Ch(e,j))==States[0]&&!jobs.ContainsKey(j)).ToArray(),win);draw();},"",38),1,0,M(5));
 Add(g,T("首次使用请登录平台，发布前核对账号与内容。",12,Sub),0,0,M(0,9,0,18));
 var line=Add(g,G("*,Auto"));Add(line,T("手动发布",14,Ink,true));Add(line,Btn("打开网页 ↗",()=>Open(Urls[i]),"link"),1);
 var drop=Add(g,Box(T("拖动此处的视频到网页上传区",13,Blue),Light,"#BCD2F3",4),0,0,M(0,7,0,8));drop.Height=47;drop.Cursor=Cursors.Hand;((TextBlock)drop.Child).TextAlignment=TextAlignment.Center;
 drop.MouseMove+=(o,a)=>{if(a.LeftButton==MouseButtonState.Pressed)Act(()=>{Check(e);DragDrop.DoDragDrop(drop,new DataObject(DataFormats.FileDrop,new[]{V(e,"file")}),DragDropEffects.Copy);});};
 var cv=CoverFile(e,i);
 if(F.Exists(cv)){
 var r=Add(g,G("54,*,Auto"),0,0,M(0,6,0,6));var im=Add(r,new Image{Source=ReadStill(cv,128),Height=50,Stretch=Stretch.Uniform});im.Cursor=Cursors.Hand;
 im.MouseMove+=(o,a)=>{if(a.LeftButton==MouseButtonState.Pressed)Act(()=>DragDrop.DoDragDrop(im,new DataObject(DataFormats.FileDrop,new[]{cv}),DragDropEffects.Copy));};
 Add(r,T("请手动拖入封面",13,Ink),1,0,M(8));Add(r,Btn("复制封面路径",()=>{Clipboard.SetText(cv);note.Text="已复制封面路径";}),2);}
 foreach(var key in new[]{"文件路径","标题","描述和话题"}){
 string s=key=="文件路径"?V(e,"file"):key=="标题"?Val(e,i,"title"):Desc(e,i);
 var l=Add(g,G("*,Auto"),0,0,M(0,4,0,2));var txt=Add(l,T(s.Length==0?"—":s.Replace("\r"," ").Replace("\n"," "),13,Sub),0,0,M(0,0,8));txt.ToolTip=s;
 Add(l,Btn("复制"+key,()=>{Clipboard.SetText(s);note.Text="已复制"+key;}),1).IsEnabled=s!="";}
 Add(g,T("已上传或已发布的作品请先核对状态，避免重复。",12,Sub),0,0,M(0,12));};
 draw();win.ShowDialog();refresh=null;Render();}
 static string Metric(XElement c,string key){return V(c,key)==""?"—":long.Parse(V(c,key)).ToString("N0");}
 static bool Link(string s){Uri u;return Uri.TryCreate(s,UriKind.Absolute,out u)&&u.Scheme=="https"&&!string.IsNullOrEmpty(u.Host);}
 void Record(XElement e,int i,Window owner){
 var c=Ch(e,i);var win=Pop(owner,Names[i]+"  ·  更新记录",478,535);var panel=Stack();panel.Margin=new Thickness(22);Mount(win,Scroll(panel));
 Add(panel,T(Val(e,i,"title"),16,Ink,true));var top=Add(panel,G("105,*"),0,0,M(0,19,0,14));Add(top,T("发布状态"));
 var state=Add(top,new ComboBox{ItemsSource=States,SelectedItem=State(c),Height=34,VerticalContentAlignment=VerticalAlignment.Center},1);
 Add(panel,T("作品链接",13,Sub));var url=Add(panel,Input(V(c,"url"),s=>{}),0,0,M(0,6,0,15));
 Add(panel,T("平台累计数据   ·   未知请留空",13,Sub));
 var g=Add(panel,G("*,*,*","76,76"),0,0,M(0,6));var fields=new List<TextBox>();
 for(int j=0;j<5;j++){var a=Add(g,Stack(),j%3,j/3,M(0,0,8));Add(a,T(Labels[j],13));fields.Add(Add(a,Input(V(c,Keys[j]),s=>{}),0,0,M(0,5)));}
 Add(panel,T("上次记录   "+(V(c,"updated")==""?"—":V(c,"updated")),12,Sub),0,0,M(0,7,0,16));
 var buttons=Add(panel,Stack(true));buttons.HorizontalAlignment=HorizontalAlignment.Right;Add(buttons,Btn("取消",()=>win.Close(),"flat"));
 Add(buttons,Btn("保存记录",()=>{
 if(url.Text.Trim()!=""&&!Link(url.Text.Trim()))throw new Exception("作品链接请填写完整的 https:// 地址。");
 var values=fields.Select(t=>t.Text.Trim()).ToArray();long val;
 for(int j=0;j<5;j++)if(values[j]!=""&&(!long.TryParse(values[j],NumberStyles.None,CultureInfo.InvariantCulture,out val)||val>99999999999999))throw new Exception(Labels[j]+"请填写不超过 14 位的非负整数。");
 for(int j=0;j<5;j++)Set(c,Keys[j],values[j]);Set(c,"updated",Now());Set(c,"state",state.SelectedItem);Set(c,"url",url.Text.Trim());Change();Save();win.Close();Say(Names[i]+" 记录已更新");},"primary"),0,0,M(12));
 win.ShowDialog();}

 static string Csv(string s){return "\""+("=+-@\t\r\n".Contains(s.TrimStart().FirstOrDefault())?"'":"")+s.Replace("\"","\"\"")+"\"";}
 static string Export(List<XElement> rows){
 var data=new StringBuilder("作品,平台,平台标题,状态,播放,点赞,评论,分享,收藏,作品链接,记录时间\r\n");
 foreach(var c in rows){var e=c.Parent;int i=Array.IndexOf(Names,V(c,"name"));data.AppendLine(string.Join(",",new[]{WorkTitle(e),Names[i],Val(e,i,"title"),State(c)}.Concat(Keys.Select(k=>V(c,k))).Concat(new[]{V(c,"url"),V(c,"updated")}).Select(Csv)));}return data.ToString();}
 List<XElement> Rows(){
 return db.Elements("video").Where(Matches).SelectMany(e=>e.Elements()).Where(c=>(V(c,"on")=="1"||State(c)!=States[0]||c.Attribute("updated")!=null)&&(filter<0||Names[filter]==V(c,"name"))&&(scope=="全部状态"||State(c)==scope)).ToList();}
 FrameworkElement Report(){
 bool stats=page==2;var root=G("*","62,Auto,41,*");root.Margin=M(22,6,22,10);var head=Add(root,G("220,128,128,*,Auto"));
 var q=Add(head,Input(search,v=>{}));q.Height=34;q.ToolTip="输入标题或文件名，按回车搜索";
 var hint=Add(head,T("搜索标题或文件名  ↵",13,Sub),0,0,M(11));hint.IsHitTestVisible=false;hint.Visibility=search==""?Visibility.Visible:Visibility.Collapsed;
 q.TextChanged+=delegate{hint.Visibility=q.Text==""?Visibility.Visible:Visibility.Collapsed;};q.KeyDown+=(o,a)=>{if(a.Key==Key.Enter){search=q.Text;Render();}};
 var f=Add(head,new ComboBox{ItemsSource=new[]{"全部平台"}.Concat(Names),SelectedIndex=filter+1,VerticalContentAlignment=VerticalAlignment.Center,Height=35},1,0,M(12));
 f.SelectionChanged+=delegate{filter=f.SelectedIndex-1;search=q.Text;Render();};
 var st=Add(head,new ComboBox{ItemsSource=new[]{"全部状态"}.Concat(States),SelectedItem=scope,VerticalContentAlignment=VerticalAlignment.Center,Height=35},2,0,M(12));st.SelectionChanged+=delegate{scope=(string)st.SelectedItem;search=q.Text;Render();};
 var rows=Rows();
 Add(head,Btn("导出 CSV",()=>{var d=new SaveFileDialog{FileName="作品数据_"+DateTime.Now.ToString("yyyyMMdd_HHmm"),Filter="CSV|*.csv"};if(d.ShowDialog()==true){F.WriteAllText(d.FileName,Export(rows),new UTF8Encoding(true));Say("已导出 "+rows.Count+" 条记录");}}),4).IsEnabled=rows.Any();
 if(stats){
 var sum=Stack();Add(root,sum,0,1);var numbers=Add(sum,G("*,*,*,*,*"));numbers.Height=82;
 for(int j=0;j<5;j++){var k=Keys[j];var vals=rows.Where(x=>V(x,k)!="").Select(x=>decimal.Parse(V(x,k))).ToArray();var p=Stack();p.VerticalAlignment=VerticalAlignment.Center;p.Margin=M(15);Add(p,T("总"+Labels[j],13,Sub));Add(p,T(vals.Length==0?"—":vals.Sum().ToString("N0"),21,Ink,true),0,0,M(0,4));Add(numbers,Box(p,Gray,Line,0,M(0,0,1)),j);}
 var totals=All.Select(i=>rows.Where(x=>V(x,"name")==Names[i]&&V(x,"plays")!="").Select(x=>decimal.Parse(V(x,"plays"))).ToArray()).ToArray();
 decimal max=Math.Max(1,totals.Max(x=>x.Sum()));
 foreach(int i in All.Where(i=>filter<0||filter==i)){
 var g=Add(sum,G("88,*,125"),0,0,M(2,10,0));Add(g,T(Names[i],13));var bar=Add(g,new ProgressBar{Minimum=0,Maximum=(double)max,Value=(double)totals[i].Sum(),Height=7,Background=B("#37596E84"),Foreground=B(Blue),BorderThickness=new Thickness(0)},1);Add(g,T(totals[i].Length==0?"—":totals[i].Sum().ToString("N0"),13),2).TextAlignment=TextAlignment.Right;}
 Add(sum,T("各平台播放量  ·  按手工录入的最新累计值汇总，未去重。空白数据不计入合计。",12,Sub),0,0,M(0,10,0,13));}
 string cols=stats?"*,110,93,84,84,84,84,90":"*,125,108,160,90,88,90";
 var hd=G(cols);var labels=stats?new[]{"作品","平台","播放","点赞","评论","分享","收藏","操作"}:new[]{"作品","平台","状态","记录时间","链接","文案","操作"};
 for(int j=0;j<labels.Length;j++)Add(hd,T(labels[j],13,Sub,true),j,0,M(12));Add(root,Box(hd,Gray,Line,0,M(0,1,0,1)),0,2);
 var list=Stack();Add(root,Scroll(list),0,3);
 foreach(var c in rows){
 var e=c.Parent;int i=Array.IndexOf(Names,V(c,"name"));var g=G(cols);g.Height=53;
 var t=Add(g,T(Val(e,i,"title")==""?WorkTitle(e):Val(e,i,"title"),14),0,0,M(12,0,8));t.ToolTip=WorkTitle(e)+"\n"+V(e,"file");Add(g,Brand(i),1,0,M(12));
 if(stats){for(int j=0;j<5;j++){var txt=Metric(c,Keys[j]);Add(g,T(txt,13),j+2,0,M(12)).ToolTip=txt;}}
 else{
 Add(g,T(State(c),13,State(c)=="已发布"?Green:State(c)=="草稿"?Sub:Blue),2,0,M(12));Add(g,T(V(c,"updated")==""?"—":V(c,"updated").Substring(0,16),12,Sub),3,0,M(12));
 Add(g,Btn("查看 ↗",()=>Open(V(c,"url")),"link"),4).IsEnabled=Link(V(c,"url"));
 Add(g,Btn("编辑",()=>{item=e;page=0;tab=i;search="";Render();},"link"),5);}
 Add(g,Btn(stats?"录入":"更新",()=>{Record(e,i,this);Render();},"link"),labels.Length-1);
 Add(list,Box(g,White,Line,0,M(0,0,0,1)));}
 if(rows.Count==0)Add(list,T(db.Elements("video").Any()?"没有匹配的记录":"暂无作品，请先导入视频",14,Sub),0,0,M(0,75)).TextAlignment=TextAlignment.Center;
 return root;}
 Desk(){
 Title="视频工作台";Width=1170;Height=760;MinWidth=1030;MinHeight=655;Chrome(this,true);WindowStartupLocation=WindowStartupLocation.CenterScreen;
 FontFamily=new FontFamily("Microsoft YaHei UI");FontSize=14;UseLayoutRounding=true;TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
 db=F.Exists(Db)?XElement.Load(Db):new XElement("library");pending=db.Element("pending");if(pending==null){pending=Create("");pending.Name="pending";db.Add(pending);}
 item=db.Elements("video").FirstOrDefault();skin=Num(db,"skin",0,3);level=Num(db,"motion",1,2);
 pulse.Interval=TimeSpan.FromMilliseconds(60);pulse.Tick+=delegate{Shimmer();};Scenery();Closed+=delegate{pulse.Stop();};
 timer.Interval=TimeSpan.FromMilliseconds(600);timer.Tick+=delegate{timer.Stop();Act(Save);};
 Closing+=(o,a)=>{try{Save();}catch(Exception ex){a.Cancel=MessageBox.Show("保存失败："+ex.Message+"\n放弃未保存更改并关闭？","视频工作台",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes;}};
 AllowDrop=true;PreviewDragOver+=(o,a)=>{if(a.Data.GetDataPresent(DataFormats.FileDrop)){a.Effects=DragDropEffects.Copy;a.Handled=true;}};
 PreviewDrop+=(o,a)=>{if(a.Data.GetDataPresent(DataFormats.FileDrop)){a.Handled=true;Act(()=>Import((string[])a.Data.GetData(DataFormats.FileDrop)));}};
 PreviewKeyDown+=(o,a)=>{if(Keyboard.Modifiers==ModifierKeys.Control&&a.Key==Key.O){Act(()=>Pick());a.Handled=true;}if(Keyboard.Modifiers==ModifierKeys.Control&&a.Key==Key.S){Act(Save);a.Handled=true;}};
 Render();}
 [STAThread]static void Main(){
 bool first;using(var mutex=new Mutex(true,@"Local\VideoDesk_DFEC1226",out first)){
 if(!first){MessageBox.Show("视频工作台已在运行，请切换到已有窗口。");return;}
 try{var app=new Application();app.DispatcherUnhandledException+=(o,a)=>{a.Handled=true;MessageBox.Show(a.Exception.Message,"操作未完成");};Styles();var desk=new Desk();app.Run(desk);}
 catch(Exception e){MessageBox.Show(e.ToString(),"视频工作台启动或运行异常");}}}
}



