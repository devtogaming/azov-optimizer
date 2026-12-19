using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Shapes;
using System.Windows.Media;
using System.Windows.Markup;
using System.Windows.Threading;
using Forms=System.Windows.Forms;

class Azov {
 Window w;
 Forms.NotifyIcon tray;
 Forms.ToolStripMenuItem menu;
 bool active=true,busy;
 Stopwatch clock=Stopwatch.StartNew();
 long next=5000, sample=-1000;
 List<double> history=new List<double>();

 T Get<T>(string n) where T:class{return (T)w.FindName(n);}
 Button B(string n){return Get<Button>(n);}
 TextBlock T(string n){return Get<TextBlock>(n);}
 Brush ColorOf(string hex){return (Brush)new BrushConverter().ConvertFromString(hex);}
 void Log(string text){
   if(!T("Recent").Text.Contains("em intervalo")&&!T("Recent").Text.Contains("Nenhum processo"))T("Previous").Text=T("Recent").Text;
   T("Recent").Text=DateTime.Now.ToString("HH:mm:ss")+"     "+text;
   T("Recent").ToolTip=T("Recent").Text;
   T("Previous").ToolTip=T("Previous").Text;
 }
 void Restore(){
   w.Show();w.WindowState=WindowState.Normal;w.Activate();
 }
 void Toggle(){
   active=!active;
   if(active)next=clock.ElapsedMilliseconds+5000;
   B("Toggle").Background=ColorOf(active?"#E41332":"#545457");
   Get<Ellipse>("Knob").HorizontalAlignment=active?HorizontalAlignment.Right:HorizontalAlignment.Left;
   T("Status").Text=active?"Automático ativo":"Pausado";
   Get<Border>("StatusBox").Background=ColorOf(active?"#350F14":"#302F31");
   Get<Ellipse>("Dot").Fill=T("Status").Foreground=ColorOf(active?"#FF7381":"#EEECEE");
   menu.Text=active?"Pausar limpeza":"Retomar limpeza";
   Log(active?"Limpeza automática retomada.":"Limpeza automática pausada.");
   Tick();
 }
 async void Clean(bool manual){
   if(busy)return;
   busy=true;B("Clean").IsEnabled=false;T("Action").Text="Limpando…";
   next=manual || clock.ElapsedMilliseconds-next>500 ? clock.ElapsedMilliseconds+5000 : next+5000;
   try{
     string result=await Task.Run(()=>Memoria.Clean(manual));
     Log((manual?"Manual":"Automática")+"   ·   "+result);
   }catch(Exception){Log("Falha ao consultar os processos neste ciclo.");}
   finally{busy=false;B("Clean").IsEnabled=true;T("Action").Text="Limpar agora";}
 }
 string GB(ulong value){return (value/1073741824.0).ToString("N2")+" GB";}
 void Update(){
   var e=Memoria.Ler();
   double use=100.0*(e.total-e.livre)/e.total;
   usage=use;cpu=Memoria.Cpu();T("Cpu").Text=cpu<0?"CPU —":"CPU "+cpu+"%";
   T("Percent").Text=use.ToString("F0")+"%";
   T("Total").Text=GB(e.total)+" no total";
   T("Used").Text=GB(e.total-e.livre);
   T("Free").Text=GB(e.livre);
   double angle=Math.Min(use,99.99)*Math.PI/50;
   var geo=new StreamGeometry();
   using(var ctx=geo.Open()){
     ctx.BeginFigure(new Point(98,14.5),false,false);
     ctx.ArcTo(new Point(98+83.5*Math.Sin(angle),98-83.5*Math.Cos(angle)),new Size(83.5,83.5),0,use>50,SweepDirection.Clockwise,true,false);
   }
   Get<Path>("Arc").Data=geo;
   history.Add(use);if(history.Count>61)history.RemoveAt(0);
   double width=Math.Max(10,Get<Grid>("Plot").ActualWidth)-8;
   double low=Math.Max(0,Math.Min(96,Math.Floor(use)-2)),high=low+4;
   foreach(double v in history){low=Math.Min(low,Math.Floor(v));high=Math.Max(high,Math.Ceiling(v));}
   var pts=new PointCollection();
   for(int i=0;i<history.Count;i++)
     pts.Add(new Point(4+width*(60-history.Count+1+i)/60,51-46*(history[i]-low)/(high-low)));
   var tip=Get<Ellipse>("Tip");Canvas.SetLeft(tip,width+.5);Canvas.SetTop(tip,pts[pts.Count-1].Y-3.5);
   Get<Polyline>("Line").Points=pts;
   var fill=pts.Clone();fill.Add(new Point(width+4,56));fill.Add(new Point(pts[0].X,56));
   Get<Polygon>("Area").Points=fill;
   T("Range").Text="Uso de RAM  ·  60 s  ·  Escala de "+low+"% a "+high+"%";
   tray.Text="Azov Optimizer  •  "+T("Percent").Text+" em uso  •  "+T("Status").Text;
 }
 void Tick(){
   long ms=clock.ElapsedMilliseconds;
   if(ms-sample>=1000){
     sample=ms-sample>1500 ? ms : sample+1000;
     try{Update();}catch(InvalidOperationException){T("Percent").Text="—";}
   }
   string wait=usage<limit?"Aguardando uso de RAM ≥ "+limit+"%":idleOnly&&(cpu<0||cpu>=20)?"Aguardando CPU abaixo de 20%":"";
   if(active&&!busy&&ms>=next){
     if(wait=="")Clean(false);else next=ms+5000;
   }
   T("Next").Text=busy?"Otimizando e medindo a RAM disponível…":!active?"Pausada   ·   Monitoramento de RAM ativo":"A cada 5 s   ·   "+(wait!=""?wait:"Próximo ciclo em "+Math.Max(1,(int)Math.Ceiling((next-ms)/1000.0))+" s");
 }
 const string setting="Azov Optimizer";
 const string key=@"Software\Microsoft\Windows\CurrentVersion\Run";

 string command="\""+Forms.Application.ExecutablePath+"\" --tray";
 bool Enabled(){
   using(var k=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(key))
     return k!=null && command.Equals(k.GetValue(setting));
 }
 void StartupState(){
   try{
     bool on=Enabled();
     B("Startup").Background=ColorOf(on?"#E41332":"#545457");
     Get<Ellipse>("StartKnob").HorizontalAlignment=on?HorizontalAlignment.Right:HorizontalAlignment.Left;
     T("StartText").Text=on?"Ativado   ·   Abre na bandeja ao entrar na sua conta":"Desativado   ·   Abra o app pelo atalho da Área de Trabalho";
   }catch(Exception){T("StartText").Text="Não foi possível consultar a configuração.";B("Startup").IsEnabled=false;}
 }
 void ChangeStartup(){
   try{
     bool on=Enabled();
     using(var k=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(key)){
       if(on)k.DeleteValue(setting,false);
       else k.SetValue(setting,command);
     }
     if(Enabled()==on)throw new InvalidOperationException();
     Log(on?"Inicialização com o Windows desativada.":"Inicialização com o Windows ativada para esta conta.");
   }catch(Exception ex){MessageBox.Show(w,"Falha ao alterar a inicialização. "+ex.Message,setting);}
   StartupState();
 }
 int limit=0,cpu=-1;
 bool idleOnly=true;
 double usage;
 string preference=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AzovOptimizer","modo.txt");
 string LimitLabel(int n){return n==0?"Qualquer uso":n+"% de RAM ou mais";}
 void RefreshMode(bool save){
   B("Limit").Content=LimitLabel(limit)+"   ▾";
   B("Idle").Content=idleOnly?"✓  Só com CPU ociosa":"○  Só com CPU ociosa";
   B("Idle").Foreground=ColorOf(idleOnly?"#FF8390":"#D0CCCF");
   if(save)try{
     System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(preference));
     System.IO.File.WriteAllLines(preference,new[]{limit.ToString(),idleOnly.ToString()});
   }catch(Exception){Log("Erro ao salvar o modo de otimização.");}
 }
 void SetupMode(){
   int[] levels={0,50,60,70,75,80,85,90,95};
   try{
     var lines=System.IO.File.ReadAllLines(preference);
     int n=int.Parse(lines[0]);if(Array.IndexOf(levels,n)>=0)limit=n;
     idleOnly=bool.Parse(lines[1]);
   }catch(Exception){}
   var options=new ContextMenu();
   foreach(int n in levels){
     int value=n;
     var choice=new MenuItem{Header=LimitLabel(n)};
     choice.Click+=(s,e)=>{limit=value;RefreshMode(true);};
     options.Items.Add(choice);
   }
   options.PlacementTarget=B("Limit");options.Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom;
   B("Limit").Click+=(s,e)=>options.IsOpen=true;
   B("Idle").Click+=(s,e)=>{idleOnly=!idleOnly;RefreshMode(true);};
   RefreshMode(false);
 }
 void Run(){


   var app=new Application();
   using(var stream=typeof(Azov).Assembly.GetManifestResourceStream("Painel.xaml"))w=(Window)XamlReader.Load(stream);
   SetupMode();StartupState();
   w.Activated+=(s,e)=>StartupState();
   B("Startup").Click+=(s,e)=>ChangeStartup();
   bool quiet=Array.IndexOf(Environment.GetCommandLineArgs(),"--tray")>=0;
   if(quiet){w.ShowActivated=false;w.WindowState=WindowState.Minimized;}
   var work=SystemParameters.WorkArea;
   double scale=Math.Min(1,Math.Min(work.Width/780,work.Height/724));
   w.Width=780*scale;w.Height=724*scale;
   tray=new Forms.NotifyIcon{Icon=System.Drawing.Icon.ExtractAssociatedIcon(Forms.Application.ExecutablePath),Text="Azov Optimizer"};
   var context=new Forms.ContextMenuStrip();
   context.Items.Add("Abrir Azov Optimizer",null,(s,e)=>Restore());
   context.Items.Add("Limpar agora",null,(s,e)=>Clean(true));
   menu=new Forms.ToolStripMenuItem("Pausar limpeza");menu.Click+=(s,e)=>Toggle();context.Items.Add(menu);
   context.Items.Add("Encerrar",null,(s,e)=>w.Close());
   tray.ContextMenuStrip=context;tray.DoubleClick+=(s,e)=>Restore();tray.Visible=true;
   Get<Grid>("Header").MouseLeftButtonDown+=(s,e)=>{if(e.LeftButton==System.Windows.Input.MouseButtonState.Pressed)w.DragMove();};
   B("Min").Click+=(s,e)=>w.WindowState=WindowState.Minimized;
   w.StateChanged+=(s,e)=>{if(w.WindowState==WindowState.Minimized)w.Hide();};
   B("Exit").Click+=(s,e)=>w.Close();
   B("Toggle").Click+=(s,e)=>Toggle();
   B("Clean").Click+=(s,e)=>Clean(true);
   B("Info").Click+=(s,e)=>MessageBox.Show(w,"A cada 5 s, o Azov verifica as condições escolhidas. Você pode escolher um limite de RAM e aguardar CPU abaixo de 20%.\n\nO Windows recebe pedidos para reduzir a memória residente de processos pouco ativos da sua conta, com pelo menos 24 MB. Janelas visíveis não minimizadas, o aplicativo em foco e programas da pasta Windows são protegidos.\n\nNo automático, até 5 processos por ciclo e 60 s de espera por processo. Limpar agora ignora essas condições e os limites de RAM e CPU global.\n\nO histórico mede a mudança na RAM disponível do PC, incluindo outros programas. Ela pode cair ou voltar a subir. Retomar apps pode ficar mais lento.\n\nMinimize para a bandeja. O X encerra o app.","Como funciona",MessageBoxButton.OK,MessageBoxImage.Information);
   var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(200)};
   timer.Tick+=(s,e)=>Tick();
   w.Loaded+=(s,e)=>{
     Log("Monitoramento iniciado. Otimização de processos em segundo plano.");
     clock.Restart();Tick();timer.Start();if(quiet)w.Hide();
   };
   w.Closed+=(s,e)=>{timer.Stop();tray.Visible=false;tray.Dispose();context.Dispose();};

   app.Run(w);
 }
 [STAThread] static void Main(){
   Thread.CurrentThread.CurrentCulture=new CultureInfo("pt-BR");
   bool created;
   const string mutexName=@"Local\AzovRamDesktop_v1";

   using(var single=new Mutex(true,mutexName,out created)){
     if(!created){if(Array.IndexOf(Environment.GetCommandLineArgs(),"--tray")>=0)return;MessageBox.Show("O Azov Optimizer já está aberto. Procure o ícone na bandeja do Windows.","Azov Optimizer");return;}
     try{new Azov().Run();}catch(Exception ex){
       MessageBox.Show(ex.Message,"Azov Optimizer");

     }
   }
 }

}
