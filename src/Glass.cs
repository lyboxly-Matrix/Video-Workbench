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

 static readonly string[] landscapes={"aurora","forest","coast","ruby"};
 static readonly string[] landscapeNames={"极光峡湾","紫夜雪林","碧潮黑沙","绯光冰湖"};
 static readonly string[] accents={"#70F1D5","#DEB3FF","#72E3FF","#FFA4C0"};
 static readonly string[] darks={"#158A87","#8451B1","#187DAB","#AE426D"};
 static int skin;
 static string Accent{get{return accents[skin];}}
 static Brush Linear(string a,string b,double angle=90){return new LinearGradientBrush((Color)ColorConverter.ConvertFromString(a),(Color)ColorConverter.ConvertFromString(b),angle);}
 static BitmapSource Resource(string name,int width=0){
 using(var s=typeof(Desk).Assembly.GetManifestResourceStream(name)){var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.StreamSource=s;if(width>0)b.DecodePixelWidth=width;b.EndInit();b.Freeze();return b;}}
 static void Styles(){using(var s=typeof(Desk).Assembly.GetManifestResourceStream("Style.xaml"))Application.Current.Resources=(ResourceDictionary)System.Windows.Markup.XamlReader.Load(s);}

 static void Chrome(Window win,bool large){
 var c=new WindowChrome{CaptionHeight=large?52:39,ResizeBorderThickness=new Thickness(large?6:0),GlassFrameThickness=new Thickness(0),CornerRadius=new CornerRadius(0),UseAeroCaptionButtons=false};
 win.WindowStyle=WindowStyle.None;WindowChrome.SetWindowChrome(win,c);
 win.StateChanged+=delegate{if(win.Content is FrameworkElement)((FrameworkElement)win.Content).Margin=new Thickness(win.WindowState==WindowState.Maximized?7:0);};
 }
 static T1 Hot<T1>(T1 el)where T1:UIElement{WindowChrome.SetIsHitTestVisibleInChrome(el,true);return el;}
 static FrameworkElement Sign(){
 var g=G();g.Width=31;g.Height=26;
 var logo=Symbol("M2,6 Q2,3 5,3 H18 Q21,3 21,6 V18 Q21,21 18,21 H5 Q2,21 2,18 Z M21,10 L29,5 V19 L21,14 M8,8 L15,12 L8,16 Z",Accent,28);
 Add(g,logo);return g;}
 static void Caption(Window w,Panel container,bool full){
 Action<int,string,Action,string> icon=(n,d,f,t)=>{
 var b=new Button{Content=Symbol(d,"#D7E8EF",n==1?14:12),Foreground=B(Ink),Width=full?42:36,Height=34,Background=Brushes.Transparent,BorderThickness=new Thickness(0),ToolTip=t,Cursor=Cursors.Hand};
 b.Click+=delegate{f();};Add(container,Hot(b));};
 if(full){icon(1,"M1 9 H16",()=>w.WindowState=WindowState.Minimized,"最小化");
 icon(2,w.WindowState==WindowState.Maximized?"M3 4 V1 H14 V12 H11 M1 4 H11 V14 H1 Z":"M1 1 H14 V14 H1 Z",()=>w.WindowState=w.WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized,"最大化 / 还原");}
 icon(3,"M1 1 L14 14 M14 1 L1 14",w.Close,"关闭");}
 static Window Pop(Window owner,string title,double w,double h){
 var win=new Window{Title=title,Width=w,Height=Math.Min(SystemParameters.WorkArea.Height,h+40),Owner=owner,FontFamily=owner.FontFamily,FontSize=14,WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,Background=B("#0B1723"),Foreground=B(Ink),UseLayoutRounding=true};
 Chrome(win,false);
 win.PreviewKeyDown+=(o,a)=>{if(a.Key==Key.Escape&&!a.Handled&&!(a.OriginalSource is ComboBox)){win.Close();a.Handled=true;}};
 return win;}
 static void Mount(Window w,FrameworkElement el){
 var root=G("*","40,*");var top=Add(root,G("*,Auto"));top.Background=B("#AC07111E");Add(top,T(w.Title,13,Ink,true),0,0,M(17));Caption(w,Add(top,Stack(true),1,0,M(0,0,5)),false);
 var baseLayer=Add(root,G(),0,1);baseLayer.Background=Linear("#263F50","#0E1B27",70);
 Add(baseLayer,new Border{Background=new ImageBrush(Photo){Stretch=Stretch.UniformToFill},Opacity=.14,Effect=new BlurEffect{Radius=28},Margin=new Thickness(-22)});
 baseLayer.ClipToBounds=true;Add(baseLayer,el);w.Content=Box(root,"#102030","#516576",0);}
 static BitmapSource Photo;
 Image sky=new Image{Stretch=Stretch.UniformToFill},light=new Image{Stretch=Stretch.UniformToFill,IsHitTestVisible=false};
 DispatcherTimer pulse=new DispatcherTimer(DispatcherPriority.Background);Stopwatch phase=Stopwatch.StartNew();
 int sw=436,sh,level=1;byte[] output;int[] forces;WriteableBitmap drift;
 void Scenery(){
 pulse.Stop();Photo=Resource(landscapes[skin]+".png");sky.Source=Photo;sh=(int)Math.Round(sw*(double)Photo.PixelHeight/Photo.PixelWidth);
 var small=new FormatConvertedBitmap(Resource(landscapes[skin]+".png",sw),PixelFormats.Bgra32,null,0);
 sh=small.PixelHeight;output=new byte[sw*sh*4];small.CopyPixels(output,sw*4,0);forces=new int[sw*sh];
 // Only the emission in the upper sky varies. This overlay never resamples the photograph.
 for(int y=0;y<sh*.59;y++)for(int x=0;x<sw;x++){
 int k=sw*y+x;int r=output[k*4+2],g=output[k*4+1],b=output[k*4];double v=(double)y/sh;
 double c=skin==3?r-Math.Max(g,b*.67):skin==1?(r+b)*.5-g:skin==2?(g+b)*.5-r:g-(r+b)*.5;
 forces[k]=(int)(Math.Min(1,Math.Max(0,(c-10)/85))*Math.Min(1,(.59-v)*9)*118);}
 Array.Clear(output,0,output.Length);drift=new WriteableBitmap(sw,sh,96,96,PixelFormats.Pbgra32,null);light.Source=drift;
 light.Opacity=level==0?0:1; if(level!=0){Shimmer();pulse.Start();}
 }
 void Shimmer(){
 if(WindowState==WindowState.Minimized||!IsVisible||level==0)return;
 double t=phase.Elapsed.TotalSeconds;
 for(int x=0;x<sw;x++){double u=x/(double)sw;
 double bend=Math.Sin(8*u+.53*t)+.55*Math.Cos(16*u-.37*t);
 double peak=17*u+1.3*bend-t, filament=u*98+3*bend-.71*t;
 for(int y=0;y<sh*.59;y++){int i=y*sw+x;if(forces[i]==0)continue;
 double v=(double)y/sh;
 double a=Math.Sin(peak+v*4)+.46*Math.Sin(filament-v*8)+.28*Math.Cos(u*37+.83*t+v*6);
 int k=i*4;byte alpha=(byte)(forces[i]*Math.Abs(a)*(level==2?.86:.53));
 output[k+3]=alpha;output[k]=(byte)(alpha*(a>0?(skin==0?.63:1):.18));output[k+1]=(byte)(alpha*(a>0?(skin==1||skin==3?.64:1):.08));output[k+2]=(byte)(alpha*(a>0?(skin==1||skin==3?1:.46):.04));}}
 drift.WritePixels(new Int32Rect(0,0,sw,(int)(sh*.59)),output,sw*4,0);}
 Grid scene;
 FrameworkElement Glass(FrameworkElement child,int radius=19){
 var g=G();var backdrop=Add(g,new Border{Margin=new Thickness(-25),Effect=new BlurEffect{Radius=32,RenderingBias=RenderingBias.Performance}});
 var blur=new ImageBrush(Photo){Stretch=Stretch.Fill,ViewboxUnits=BrushMappingMode.Absolute};backdrop.Background=blur;
 g.SizeChanged+=delegate{g.Clip=new RectangleGeometry(new Rect(0,0,g.ActualWidth,g.ActualHeight),radius,radius);};
 Rect prev=Rect.Empty;
 g.LayoutUpdated+=delegate{
 if(scene==null||!scene.IsAncestorOf(g)||g.ActualWidth<1||sky.ActualWidth<1)return;
 var p=g.TranslatePoint(new Point(0,0),sky);
 double scale=Math.Max(sky.ActualWidth/Photo.Width,sky.ActualHeight/Photo.Height);
 var rect=new Rect((p.X-25+(Photo.Width*scale-sky.ActualWidth)/2)/scale,(p.Y-25+(Photo.Height*scale-sky.ActualHeight)/2)/scale,(g.ActualWidth+50)/scale,(g.ActualHeight+50)/scale);
 if(!prev.Equals(rect)){blur.Viewbox=rect;prev=rect;}};
 var fog=Box(child,"#BB0B1D2B",Line,radius);fog.Background=Linear("#991B2E40","#C2071725",56);fog.BorderBrush=Linear("#77DEEFF5","#36406A7D",57);Add(g,fog);return g;}
 void Themes(){
 var win=Pop(this,"外观",484,395);var body=Stack();body.Margin=new Thickness(18);
 var grid=Add(body,G("*,*","129,129"));
 foreach(int i in All){var label=G();label.Background=new ImageBrush(Resource(landscapes[i]+".png",400)){Stretch=Stretch.UniformToFill};
 Add(label,new Border{Background=Linear("#00000000","#C706101C")});
 Add(label,T(landscapeNames[i]+(i==skin?"   ✓":""),14,Ink,true),0,0,M(14,0,0,12)).VerticalAlignment=VerticalAlignment.Bottom;
 label.SizeChanged+=delegate{label.Clip=new RectangleGeometry(new Rect(0,0,label.ActualWidth,label.ActualHeight),9,9);};
 var a=Btn(label,()=>{skin=i;Set(db,"skin",i);Change();Scenery();Render();win.Close();},"",120);a.HorizontalContentAlignment=HorizontalAlignment.Stretch;a.Padding=new Thickness(0);a.BorderBrush=B(i==skin?Accent:Line);a.BorderThickness=new Thickness(i==skin?2:1);Add(grid,a,i%2,i/2,new Thickness(4));}
 var row=Add(body,G("*,80,80,80"),0,0,M(4,18,4));Add(row,T("极光微动",14,Ink,true));for(int j=0;j<3;j++){int i=j;Add(row,Btn(new[]{"关闭","轻柔","明亮"}[i],()=>{level=i;Set(db,"motion",i);Change();Scenery();Render();win.Close();},i==level?"sel":""),i+1,0,M(6));}Mount(win,body);win.ShowDialog();}
 void Library(){
 var win=Pop(this,"作品列表",426,520);var g=G("*","51,*");g.Margin=new Thickness(14);search="";
 var box=Input("",v=>{search=v;List();});box.ToolTip="搜索标题或文件名";Add(g,box,0,0,M(0,0,0,10));queue=Stack();Add(g,Scroll(queue),0,1);library=win;List();Mount(win,g);win.ShowDialog();library=null;queue=null;search="";Render();}
 Window library;

 XElement pending;
 XElement Current{get{return item??pending;}}
 Button ActionButton(string path,string label,Action f,string style="flat",double height=36){
 var h=Stack(true);string color=style=="primary"?"#05242B":style=="link"?Accent:Ink;
 Add(h,Symbol(path,color,16));if(label.Length>0)Add(h,T(label,14,color,style=="primary"),0,0,M(8));return Btn(h,f,style,height);}
 const string plus="M10 2 V18 M2 10 H18",photoIcon="M1 1 H21 V19 H1 Z M1 15 L7 9 L12 14 L16 10 L21 15 M15 5 A1.6 1.6 0 1 1 14.99 5";
 void Render(){
 Save();auto=null;queue=null;
 if(sky.Parent!=null)((Grid)sky.Parent).Children.Clear();
 scene=G("*","53,*,72");Content=scene;Background=B("#0A1722");Foreground=B(Ink);
 if(WindowState==WindowState.Maximized)scene.Margin=new Thickness(7);
 var layer=Add(scene,G(),0,1);layer.ClipToBounds=true;Add(layer,sky);Add(layer,light);Add(layer,new Border{Background=Linear("#00081322","#4D04121D",82),IsHitTestVisible=false});
 var nav=Add(scene,G("Auto,Auto,*,Auto,Auto"));nav.Background=B("#091520");
 var brand=Add(nav,Stack(true),0,0,M(21,0,30));Add(brand,Sign());Add(brand,T("视频工作台",16,Ink,true),0,0,M(9));
 var group=Add(nav,Hot(Stack(true)),1);
 string[] titles={"发布视频","作品管理","数据统计","平台后台"};
 for(int j=0;j<4;j++){int i=j;var a=Btn(titles[i],()=>{page=i;filter=-1;scope="全部状态";search="";Render();},"flat",43);a.FontSize=14;a.Foreground=B(i==page?Accent:"#C0D2DF");a.FontWeight=i==page?FontWeights.Bold:FontWeights.Normal;
 var tile=Add(group,G(),0,0,M(2,0,2));Add(tile,a);if(i==page)Add(tile,new Border{Background=B(Accent),Height=2,CornerRadius=new CornerRadius(1),Width=47,VerticalAlignment=VerticalAlignment.Bottom});}
 var tool=Hot(ActionButton("M3 6 H19 M3 15 H19 M8 3 V9 M15 12 V18",landscapeNames[skin],Themes));tool.ToolTip="切换背景与动效";Add(nav,tool,3,0,M(0,0,9));
 var cap=Add(nav,Stack(true),4,0,M(0,0,6));Caption(this,cap,true);
 if(page==0)Add(scene,Editor(),0,1);else Add(scene,Glass(page==3?Platforms():Report()),0,1,M(24,22,24,22));
 var bar=Add(scene,G("Auto,Auto,*,Auto,Auto"),0,2);bar.Background=Linear("#0E202C","#07131F");
 var list=ActionButton("M0 2 H2 M0 9 H2 M0 16 H2 M6 2 H21 M6 9 H21 M6 16 H21","作品列表  "+db.Elements("video").Count(),Library);
 Add(bar,list,0,0,M(12));if(item!=null||page!=0||CoverFile(Current,tab)!="")Add(bar,ActionButton(plus,"导入视频",()=>Pick(),""),1,0,M(8));
 status=Add(bar,T(notice,12,Sub),2,0,M(18,0,14));status.ToolTip=notice;
 if(page==0){auto=Add(bar,T(item==null&&pending.Attribute("draft")==null?"":dirty?"保存中…":"已保存",12,Sub),3,0,M(0,0,18));
 var send=ActionButton("M2 9 L21 1 L14 21 L10 13 Z M10 13 L21 1","发布助手",()=>Assistant(item),"primary",41);
 send.Width=145;send.IsEnabled=item!=null&&Count(item)>0&&F.Exists(V(item,"file"));Add(bar,send,4,0,M(0,0,26));}
 else Add(bar,T("本地工作台",12,Sub),4,0,M(0,0,25));}
 FrameworkElement Editor(){
 var main=G("*,0.93*");main.ColumnDefinitions[1].MinWidth=533;main.ColumnDefinitions[1].MaxWidth=695;var left=Add(main,G("*","*,Auto"),0,0,M(34,25,15,27));
 var data=Current;bool has=item!=null&&F.Exists(V(data,"file"));
 var pane=G("*","32,58,15,1,59,Auto,43,35,*,35,41,18,1,85");pane.Margin=M(22,17,22,5);pane.MinHeight=448;
 main.SizeChanged+=delegate{
 bool compact=main.ActualHeight<592;
 int[] spaces=compact?new[]{29,50,6,1,49,-1,39,29,-1,29,38,10,1,68}:new[]{32,58,15,1,59,-1,43,35,-1,35,41,18,1,85};
 for(int j=0;j<spaces.Length;j++)if(spaces[j]>=0)pane.RowDefinitions[j].Height=new GridLength(spaces[j]);
 pane.Margin=compact?M(17,10,17,4):M(22,17,22,5);
 };
 var p=Add(pane,G("*,Auto"));Add(p,T("发布平台",17,Ink,true));Add(p,T("已选 "+Count(data)+" / 4",13,Sub),1);
 var platforms=Add(pane,G("*,*,*,*"),0,1);
 foreach(int i in All){var c=Ch(data,i);bool on=V(c,"on")=="1";var line=G("Auto,*,15");Add(line,Logo(i));Add(line,T(Names[i],13,on?Ink:Sub,true),1,0,M(6));
 var ok=Box(on?Symbol("M1 5 L4 8 L10 1","#062A2C",9):null,on?Accent:"Transparent",on?Accent:"#698089",8);ok.Width=ok.Height=15;Add(line,ok,2);
 var a=Btn(line,()=>{Set(c,"on",on?0:1);if(item==null)active[i]=!on;Change();Render();},on?"sel":"",44);
 a.HorizontalContentAlignment=HorizontalAlignment.Stretch;a.Padding=M(6,0,6);Add(platforms,a,i,0,M(i==0?0:4,0,i==3?0:4));}
 Add(pane,new Border{Background=B(Line)},0,3);
 var row=Add(pane,G("*,Auto,122"),0,4);Add(row,T("发布文案",17,Ink,true));
 var sel=new ComboBox{ItemsSource=new[]{"通用文案"}.Concat(Names),SelectedIndex=tab+1,Height=33,FontSize=13};
 sel.SelectionChanged+=delegate{tab=sel.SelectedIndex-1;Render();};Add(row,sel,2);
 var current=tab<0?data:Ch(data,tab);bool own=tab<0||V(current,"own")=="1";
 if(tab>=0){var cb=Add(row,new CheckBox{Content="独立编辑",IsChecked=own,FontSize=13,VerticalAlignment=VerticalAlignment.Center},1,0,M(0,0,13));cb.Click+=delegate{if(current.Attribute("title")==null)foreach(var k in new[]{"title","body","tags"})Set(current,k,V(data,k));Set(current,"own",own?0:1);Change();Render();};}
 if(!own)Add(pane,T("跟随通用文案，勾选独立编辑可单独修改",12,Sub),0,5,M(0,0,0,6));
 TextBlock footTitle=null;
 foreach(string k in new[]{"title","body","tags"}){
 int r=k=="title"?6:k=="body"?8:10;string val=Val(data,tab,k);var counter=T(val.Length+" 字",12,Sub);
 var input=Input(val,x=>{Set(current,k,x);counter.Text=x.Length+" 字";Change();if(k=="title"&&tab<0&&footTitle!=null)footTitle.Text=WorkTitle(data);},k=="body");input.IsReadOnly=!own;
 var wrap=Add(pane,G(),0,r);Add(wrap,input);if(k=="title"){input.Padding=M(10,0,62);counter.HorizontalAlignment=HorizontalAlignment.Right;Add(wrap,counter,0,0,M(0,0,14));}
 string label=k=="title"?"输入视频标题":k=="body"?"写点关于这条视频的内容…":"# 添加话题";
 var hint=Add(wrap,T(label,14,"#92A9BC"),0,0,M(13,k=="body"?11:0));hint.IsHitTestVisible=false;
 if(k=="body")hint.VerticalAlignment=VerticalAlignment.Top;hint.Visibility=val==""?Visibility.Visible:Visibility.Hidden;input.TextChanged+=delegate{hint.Visibility=input.Text==""?Visibility.Visible:Visibility.Hidden;};
 if(k!="title"){var head=Add(pane,G("*,Auto"),0,r-1);Add(head,T(k=="body"?"描述":"话题",13,"#D1DFEB",true));if(k=="body")Add(head,counter,1);}}
 Add(pane,new Border{Background=B(Line)},0,12);
 string cover=CoverFile(data,tab);var thumb=ReadStill(cover);
 var cr=Add(pane,G("57,*,Auto"),0,13);var ico=Box(thumb==null?(UIElement)Symbol(photoIcon,Sub,20):new Image{Source=thumb,Stretch=Stretch.Uniform},Gray,Line,7);ico.Height=54;ico.Width=47;ico.HorizontalAlignment=HorizontalAlignment.Left;Add(cr,ico);
 var txt=Add(cr,Stack(),1);txt.VerticalAlignment=VerticalAlignment.Center;Add(txt,T("视频封面",15,Ink,true));Add(txt,T(thumb==null?"截取视频帧或选择图片":(tab>=0&&V(current,"cover")!=""?Names[tab]:"通用")+"  ·  "+V(CoverNode(data,tab),"aspect"),12,Sub),0,0,M(0,5));
 Add(cr,ActionButton("M1 19 L3 13 L15 1 L20 6 L8 18 Z M12 4 L17 9",thumb==null?"设计封面":"编辑封面",()=>Design(data,tab),"",37),2);
 Add(main,Glass(Scroll(pane)),1,0,M(15,23,26,23));
 if(item==null&&thumb==null){
 var blank=Add(left,Stack(),0,1,M(7,0,0,20));blank.HorizontalAlignment=HorizontalAlignment.Left;
 var imp=ActionButton("M2 15 V20 H22 V15 M12 15 V1 M5 8 L12 1 L19 8","选择视频",()=>Pick(),"",47);imp.Width=151;imp.Background=Linear("#A9365D66","#B3172935",60);imp.BorderBrush=B("#91D8F8F0");imp.HorizontalAlignment=HorizontalAlignment.Left;
 Add(blank,imp);Add(blank,T("或将视频拖入窗口，支持批量导入",13,"#DBE9F1"),0,0,M(1,13));return main;}
 var frame=Add(left,G(),0,0,M(0,10,0,15));var preview=Add(frame,new Image{Source=thumb,Stretch=Stretch.Uniform});RenderOptions.SetBitmapScalingMode(preview,BitmapScalingMode.HighQuality);preview.Effect=new DropShadowEffect{Opacity=.48,BlurRadius=23,ShadowDepth=5};
 var shade=Add(main,new Border{Background=Linear("#00061320","#DD030F18"),Height=139,VerticalAlignment=VerticalAlignment.Bottom,IsHitTestVisible=false});Panel.SetZIndex(shade,-1);Grid.SetColumnSpan(shade,2);
 var info=Add(left,G("*,Auto"),0,1);var names=Add(info,Stack());footTitle=Add(names,T(item==null?"待绑定视频":WorkTitle(data),21,Ink,true));var meta=Add(names,T(item==null?"导入视频后使用此封面":has?"正在读取视频信息":"原始文件已移动",13,"#D3E4EB"),0,0,M(0,6));
 if(has){
 string path=V(data,"file");var th=new Thread(new ThreadStart(delegate{try{string s=Info(path);var bmp=thumb==null?Thumb(path):null;Dispatcher.BeginInvoke(new Action(()=>{meta.Text=s;if(thumb==null)preview.Source=bmp;}));}catch{}}));th.IsBackground=true;th.SetApartmentState(ApartmentState.STA);th.Start();
 var play=Btn(Symbol("M2 1 L19 12 L2 23 Z",Ink,16),()=>Open(path),"",42);play.Width=46;play.ToolTip="播放原视频";play.Background=B("#B6203843");Add(info,play,1);}
 else if(item!=null)Add(info,Btn("重新定位",()=>Pick(true)),1);
 frame.Cursor=Cursors.Hand;frame.ToolTip="设计封面";frame.MouseLeftButtonUp+=delegate{Act(()=>Design(data,tab));};return main;}
}


