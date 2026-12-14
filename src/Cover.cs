using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using System.Diagnostics;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Effects;
using System.Windows.Shell;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using System.Globalization;
using System.Collections.Generic;
using Microsoft.Win32;
using F=System.IO.File;
using P=System.IO.Path;
partial class Desk {

 static int Num(XElement e,string key,int def,int max){int v;return int.TryParse(V(e,key),out v)&&v>=0&&v<=max?v:def;}
 static string Folder{get{return P.Combine(Dir,"封面");}}
 static XElement CoverNode(XElement e,int site){return site>=0&&V(Ch(e,site),"cover")!=""?Ch(e,site):e;}
 static string CoverFile(XElement e,int site){string name=V(CoverNode(e,site),"cover");return name.Length==0?"":P.Combine(Folder,P.GetFileName(name));}
 static BitmapSource ReadStill(string path,int w=0){
 if(!F.Exists(path))return null;
 try{using(var fs=F.OpenRead(path)){var img=new BitmapImage();img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;img.StreamSource=fs;if(w>0)img.DecodePixelWidth=w;img.EndInit();img.Freeze();return img;}}catch{return null;}}
 static byte[] Grab(string path,double at){
 var exe=P.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Microsoft\WinGet\Links\ffmpeg.exe");
 if(!F.Exists(exe))exe="ffmpeg.exe";
 var psi=new ProcessStartInfo(exe,"-nostdin -v error -ss "+at.ToString("F3",CultureInfo.InvariantCulture)+" -i \""+path+"\" -map 0:v:0 -frames:v 1 -an -sn -vf \"scale='min(3000,iw)':-1\" -c:v png -f image2pipe pipe:1"){CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true};
 using(var p=Process.Start(psi))using(var buf=new MemoryStream()){
 p.BeginErrorReadLine();
 using(var timeout=new System.Threading.Timer(o=>{try{if(!p.HasExited)p.Kill();}catch{}},null,15000,Timeout.Infinite)){
 p.StandardOutput.BaseStream.CopyTo(buf);p.WaitForExit();if(p.ExitCode!=0||buf.Length==0)throw new Exception("未能读取该帧，请换一个时间点或导入图片。");}
 return buf.ToArray();}}
 static BitmapSource FromBytes(byte[] bytes){
 using(var s=new MemoryStream(bytes,false)){
 var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.StreamSource=s;b.EndInit();
 var flat=new WriteableBitmap(b);flat.Freeze();return flat;}}
 static double Seconds(string file){
 try{dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));dynamic folder=shell.NameSpace(P.GetDirectoryName(file));dynamic v=folder.ParseName(P.GetFileName(file));double d=Convert.ToDouble(v.ExtendedProperty("System.Media.Duration"))/10000000;if(d>0)return d;}catch{}
 try{var psi=new ProcessStartInfo("ffprobe.exe","-v error -show_entries format=duration -of csv=p=0 \""+file+"\""){CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true};using(var p=Process.Start(psi)){if(!p.WaitForExit(6000)){p.Kill();return 0;}return double.Parse(p.StandardOutput.ReadToEnd().Trim(),CultureInfo.InvariantCulture);}}catch{return 0;}}
 static void Encode(BitmapSource src,string path,bool raw){
 BitmapEncoder encoder=raw?(BitmapEncoder)new PngBitmapEncoder():new JpegBitmapEncoder{QualityLevel=94};encoder.Frames.Add(BitmapFrame.Create(src));
 using(var s=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))encoder.Save(s);}
 static readonly string[] ratios={"3:4","9:16","1:1","16:9"},inks={"#FFFFFF","#FFE15B","#77FFD7","#FFA3BE","#9BD2FF"};
 static readonly int[] widths={1080,1080,1080,1920},heights={1440,1920,1080,1080};
 class Art{
 public BitmapSource source;public int ratio,style,tint;public string title,sub;
 public double scale,x,y,top,size,sec;
 public int W{get{return widths[ratio];}} public int H{get{return heights[ratio];}}
 public Art(XElement e,XElement parent){
 ratio=Num(e,"ratio",0,3);style=Num(e,"design",0,3);tint=Num(e,"tint",0,4);
 x=Num(e,"panX",500,1000)*.001;y=Num(e,"panY",500,1000)*.001;
 top=Num(e,"anchor",78,100)/100.0;scale=Math.Max(1,Num(e,"zoom",100,340)*.01);size=Num(e,"type",96,145);
 sec=Num(e,"millis",0,int.MaxValue)/1000.0;
 title=e.Attribute("headline")==null?V(parent,"title"):V(e,"headline");sub=V(e,"deck");
 source=ReadStill(P.Combine(Folder,P.GetFileName(V(e,"baseImage"))));}
 public void Commit(XElement to){
 if(source==null)throw new Exception("请先选择图片或视频画面。");
 Directory.CreateDirectory(Folder);string key=Guid.NewGuid().ToString("N");
 Encode(source,P.Combine(Folder,key+".png"),true);
 Encode(Paint(true),P.Combine(Folder,key+".jpg"),false);
 Set(to,"baseImage",key+".png");Set(to,"cover",key+".jpg");Set(to,"aspect",ratios[ratio]);Set(to,"ratio",ratio);Set(to,"tint",tint);Set(to,"design",style);
 Set(to,"headline",title);Set(to,"deck",sub);Set(to,"panX",(int)Math.Round(x*1000));Set(to,"panY",(int)Math.Round(y*1000));Set(to,"zoom",(int)Math.Round(scale*100));Set(to,"anchor",(int)Math.Round(top*100));Set(to,"type",(int)size);Set(to,"millis",(long)Math.Round(sec*1000));}
 public Rect Bounds(){double f=Math.Max(W/(double)source.PixelWidth,H/(double)source.PixelHeight)*scale;
 double w=f*source.PixelWidth,h=f*source.PixelHeight;return new Rect((W-w)*x,(H-h)*y,w,h);}
 static FormattedText Letters(string s,double size,string color,bool bold,double width,int lines,bool center){
 var text=new FormattedText(s,CultureInfo.GetCultureInfo("zh-CN"),FlowDirection.LeftToRight,new Typeface(new FontFamily("Microsoft YaHei UI"),FontStyles.Normal,bold?FontWeights.Bold:FontWeights.Medium,FontStretches.Normal),size,B(color),1.0);
 text.MaxTextWidth=width;text.MaxLineCount=lines;text.Trimming=TextTrimming.CharacterEllipsis;text.TextAlignment=center?TextAlignment.Center:TextAlignment.Left;return text;}
 public BitmapSource Paint(bool large){
 if(source==null)return null;
 var visual=new DrawingVisual();double f=large?1:Math.Min(1,860.0/Math.Max(W,H));
 using(var dc=visual.RenderOpen()){
 dc.PushTransform(new ScaleTransform(f,f));dc.DrawRectangle(Brushes.Black,null,new Rect(0,0,W,H));
 dc.DrawImage(source,Bounds());
 if(style!=0&&(title.Trim()!=""||sub.Trim()!="")){
 bool center=style==2;string color=inks[tint];double pad=W*.069;
 double span=W-pad*2;
 var hd=Letters(title.Trim(),size,style==3?"#0A1822":color,true,span,3,center);
 var deck=Letters(sub.Trim(),size*.48,style==3?"#192932":"#F2FAFF",false,span,2,center);
 double h1=title.Trim()==""?0:hd.Height,h2=sub.Trim()==""?0:deck.Height+16;double total=h1+h2;
 double pos=Math.Max(96,Math.Min(H-total-83,top*H-total/2));
 if(style==3){dc.DrawRoundedRectangle(B(color),null,new Rect(pad-28,pos-20,span+56,total+46),10,10);}
 else{
 var shade=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(0,1)};
 shade.GradientStops.Add(new GradientStop(Colors2("#0004111A"),0));shade.GradientStops.Add(new GradientStop(Colors2("#B3050B14"),.45));shade.GradientStops.Add(new GradientStop(Colors2("#94050B14"),.62));shade.GradientStops.Add(new GradientStop(Colors2("#00050B14"),1));
 dc.DrawRectangle(shade,null,new Rect(0,pos-330,W,total+660));
 dc.DrawRoundedRectangle(B(color),null,new Rect(center?W*.5-58:pad,pos-35,116,8),4,4);}
 if(h1>0)dc.DrawText(hd,new Point(pad,pos));if(h2>0)dc.DrawText(deck,new Point(pad,pos+h1+16));}
 dc.Pop();}
 var target=new RenderTargetBitmap((int)Math.Round(W*f),(int)Math.Round(H*f),96,96,PixelFormats.Pbgra32);target.Render(visual);target.Freeze();return target;}
 static Color Colors2(string s){return (Color)ColorConverter.ConvertFromString(s);}
 }
 static string ClockText(double sec){var t=TimeSpan.FromSeconds(sec);return t.ToString(@"hh\:mm\:ss\.ff");}
 static double Clamp(double x){return Math.Min(1,Math.Max(0,x));}
 void Design(XElement data,int site){
 var node=CoverNode(data,site);var art=new Art(node,data);var path=V(data,"file");bool video=F.Exists(path);
 var win=Pop(this,"封面设计   /   "+(site<0?"通用封面":Names[site]),954,650);
 var grid=G("*,346","*,68");var work=Add(grid,G("*","48,*,Auto,32"),0,0,M(23,11,23,6));
 var side=Stack();side.Margin=M(20,19,20,10);Add(grid,Box(Scroll(side),"#5D0A1825",Line,0,M(1)),1);
 var tools=Add(work,G("Auto,Auto,*"));var img=Add(work,new Image{Stretch=Stretch.Uniform,Cursor=Cursors.SizeAll},0,1,M(3,9,3,10));
 var zero=Add(work,T("选择一张图片，或从视频截帧",14,Sub),0,1);zero.HorizontalAlignment=HorizontalAlignment.Center;
 var dim=Add(tools,T("",12,Sub),2);dim.TextAlignment=TextAlignment.Right;var msg=Add(work,T("拖动画面调整构图，滚轮缩放",12,Sub),0,3);
 var timeline=Add(work,G("*,107"),0,2);timeline.Visibility=video?Visibility.Visible:Visibility.Collapsed;
 var line=Add(timeline,new Slider{Minimum=0,Maximum=1,IsEnabled=false,Foreground=B(Accent)});var time=Add(timeline,T(ClockText(art.sec),13,Sub),1);time.TextAlignment=TextAlignment.Right;
 var saveBar=G("*,Auto,Auto,Auto");var baseBar=Add(grid,Box(saveBar,"#AD081624",Line,0,M(0,1)),0,1);Grid.SetColumnSpan(baseBar,2);
 Button save=null,export=null;bool working=false,closed=false;int generation=0;
 var zoom=new Slider{Minimum=1,Maximum=3.4,Value=art.scale,Foreground=B(Accent)};
 Action repaint=()=>{img.Source=art.Paint(false);zero.Visibility=art.source==null?Visibility.Visible:Visibility.Hidden;
 dim.Text=art.W+" × "+art.H;save.IsEnabled=export.IsEnabled=art.source!=null&&!working;};
 Action center=()=>{art.x=art.y=.5;art.scale=zoom.Value=1;repaint();};
 var delay=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(220)};
 Action<double> take=sec=>{
 int id=++generation;working=true;save.IsEnabled=export.IsEnabled=false;msg.Text="正在截取 "+ClockText(sec)+" …";
 ThreadPool.QueueUserWorkItem(delegate{byte[] bytes=null;string error=null;
 try{bytes=Grab(path,sec);}catch(Exception ex){error=ex.Message;}
 Dispatcher.BeginInvoke(new Action(()=>{if(id!=generation||closed)return;working=false;
 BitmapSource bmp=null;
 if(bytes!=null)try{bmp=FromBytes(bytes);}catch(Exception ex){error=ex.Message;}
 if(bmp==null){msg.Text="截帧失败，请换个时间点或导入图片";msg.ToolTip=error;repaint();return;}
 art.source=bmp;art.sec=sec;msg.Text="已截取 "+ClockText(sec)+"   ·   拖动画面调整构图";center();}));});};
 delay.Tick+=delegate{delay.Stop();take(line.Value);};
 win.Closed+=delegate{closed=true;delay.Stop();};
 if(video){
 ThreadPool.QueueUserWorkItem(delegate{var d=Seconds(path);Dispatcher.BeginInvoke(new Action(()=>{
 if(closed||d<=0)return;line.Maximum=Math.Max(.01,d-.055);line.Value=Math.Min(line.Maximum,art.sec);line.IsEnabled=true;line.SmallChange=.04;line.LargeChange=1;
 line.ValueChanged+=delegate{time.Text=ClockText(line.Value);delay.Stop();generation++;save.IsEnabled=export.IsEnabled=false;working=true;delay.Start();};}));});}
 Action<string> select=s=>{var b=ReadStill(s);if(b==null)throw new Exception("无法读取图片。");generation++;delay.Stop();working=false;art.source=b;msg.Text=P.GetFileName(s);center();};
 win.AllowDrop=true;win.PreviewDrop+=(o,a)=>{if(a.Data.GetDataPresent(DataFormats.FileDrop)){a.Handled=true;Act(()=>select(((string[])a.Data.GetData(DataFormats.FileDrop))[0]));}};
 Add(tools,ActionButton(photoIcon,"本地图片",()=>{var d=new OpenFileDialog{Filter="图片|*.jpg;*.jpeg;*.png;*.bmp"};if(d.ShowDialog(win)==true)select(d.FileName);},""));
 Add(tools,Btn("视频截帧",()=>{delay.Stop();take(line.Value);}),1,0,M(9)).IsEnabled=video;
 Point point=new Point();double ox=0,oy=0;
 img.MouseLeftButtonDown+=(o,a)=>{if(art.source==null)return;point=a.GetPosition(img);ox=art.x;oy=art.y;img.CaptureMouse();};
 img.MouseLeftButtonUp+=delegate{img.ReleaseMouseCapture();};
 img.MouseMove+=(o,a)=>{if(!img.IsMouseCaptured||art.source==null)return;Point next=a.GetPosition(img);double f=Math.Min(img.ActualWidth/art.W,img.ActualHeight/art.H);var rect=art.Bounds();
 if(rect.Width-art.W>1)art.x=Clamp(ox-(next.X-point.X)/(f*(rect.Width-art.W)));
 if(rect.Height-art.H>1)art.y=Clamp(oy-(next.Y-point.Y)/(f*(rect.Height-art.H)));repaint();};
 img.MouseWheel+=(o,a)=>{zoom.Value=Math.Max(1,Math.Min(3.4,zoom.Value+a.Delta/1200.0));};
 Action<string> label=s=>{Add(side,T(s,14,Ink,true),0,0,M(0,12,0,8));};
 var orig=Add(side,G("*,Auto"));Add(orig,T("画面比例",14,Ink,true));Add(orig,Btn("重置构图",center,"link",29),1);
 var sizes=Add(side,G("*,*,*,*"),0,0,M(0,6));var style=G("*,*,*,*");var swatches=G("*,*,*,*,*");
 Action buttons=null;buttons=()=>{
 sizes.Children.Clear();style.Children.Clear();swatches.Children.Clear();
 foreach(int i in All){var r=Add(sizes,Btn(ratios[i],()=>{art.ratio=i;buttons();repaint();},i==art.ratio?"sel":""),i,0,M(0,0,4));r.Padding=M(3);
 var b=Add(style,Btn(new[]{"原图","海报","居中","色块"}[i],()=>{art.style=i;buttons();repaint();},art.style==i?"sel":""),i,0,M(0,0,4));b.Padding=M(2);}
 for(int j=0;j<inks.Length;j++){int i=j;var dot=Box(null,inks[i],inks[i],10);dot.Width=dot.Height=19;Add(swatches,Btn(dot,()=>{art.tint=i;if(art.style==0)art.style=1;buttons();repaint();},art.tint==i?"sel":"flat",32),i,0,M(0,0,4));}};
 buttons();
 Action<string,Slider> slider=(name,s)=>{var row=Add(side,G("77,*"),0,0,M(0,11,5));Add(row,T(name,13,Sub));Add(row,s,1);};
 slider("画面缩放",zoom);zoom.ValueChanged+=delegate{art.scale=zoom.Value;repaint();};
 label("文字样式");Add(side,style);label("主标题");var headline=Add(side,Input(art.title,s=>{art.title=s;if(art.style==0&&s!=""){art.style=1;buttons();}repaint();},true));headline.Height=68;headline.MaxLength=100;
 label("副标题");var deck=Add(side,Input(art.sub,s=>{art.sub=s;if(art.style==0&&s!=""){art.style=1;buttons();}repaint();}));deck.MaxLength=64;
 label("强调色");Add(side,swatches);
 var textSize=new Slider{Minimum=48,Maximum=145,Value=art.size,Foreground=B(Accent)};slider("文字大小",textSize);textSize.ValueChanged+=delegate{art.size=textSize.Value;repaint();};
 var y=new Slider{Minimum=.07,Maximum=.94,Value=art.top,Foreground=B(Accent)};slider("文字位置",y);y.ValueChanged+=delegate{art.top=y.Value;repaint();};
 var dst=site<0?data:Ch(data,site);
 if(V(dst,"cover")!="")Add(saveBar,Btn(site<0?"移除封面":"恢复通用封面",()=>{Set(dst,"cover",null);Set(dst,"baseImage",null);Change();Save();win.Close();},"link"),0,0,M(13)).HorizontalAlignment=HorizontalAlignment.Left;
 export=Add(saveBar,Btn("导出 JPG",()=>{
 var d=new SaveFileDialog{Filter="JPEG 图片|*.jpg",FileName="封面_"+art.W+"x"+art.H+".jpg",OverwritePrompt=true};
 if(d.ShowDialog(win)==true){var enc=new JpegBitmapEncoder{QualityLevel=94};enc.Frames.Add(BitmapFrame.Create(art.Paint(true)));using(var s=F.Create(d.FileName))enc.Save(s);msg.Text="已导出 "+d.FileName;}}),1,0,M(0,0,16));
 Add(saveBar,Btn("取消",win.Close,"flat"),2,0,M(0,0,10));
 save=Add(saveBar,Btn(site<0?"应用通用封面":"应用到"+Names[site],()=>{art.Commit(dst);Change();Save();Say("封面已保存   "+art.W+" × "+art.H);win.Close();},"primary",38),3,0,M(0,0,22));
 Mount(win,grid);repaint();if(video&&art.source==null)take(art.sec);win.ShowDialog();Render();}
}
