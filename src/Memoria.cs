using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Security.Principal;

static class Memoria {
 [StructLayout(LayoutKind.Sequential)]
 internal struct Estado {
   public uint tamanho, carga;
   public ulong total, livre, t1,t2,t3,t4,t5;
 }
 [DllImport("kernel32")] static extern bool GlobalMemoryStatusEx(ref Estado e);
 internal static Estado Ler(){
   var e=new Estado{tamanho=(uint)Marshal.SizeOf(typeof(Estado))};
   if(!GlobalMemoryStatusEx(ref e))throw new InvalidOperationException();
   return e;
 }
 delegate bool Visit(IntPtr wnd, IntPtr ctx);
 [DllImport("user32")] static extern bool EnumWindows(Visit v,IntPtr ctx);
 [DllImport("user32")] static extern bool IsWindowVisible(IntPtr w);
 [DllImport("user32")] static extern bool IsIconic(IntPtr w);
 [DllImport("user32")] static extern int GetWindowLongW(IntPtr w,int i);
 [DllImport("user32")] static extern uint GetWindowThreadProcessId(IntPtr w,out int pid);
 [DllImport("user32")] static extern IntPtr GetForegroundWindow();
 [DllImport("kernel32")] static extern IntPtr OpenProcess(int rights,bool inherit,int pid);
 [DllImport("kernel32")] static extern bool CloseHandle(IntPtr h);
 [DllImport("advapi32")] static extern bool OpenProcessToken(IntPtr h,int access,out IntPtr token);
 [DllImport("psapi")] static extern bool EmptyWorkingSet(IntPtr h);
 static int Pid(IntPtr w){int pid; GetWindowThreadProcessId(w,out pid);return pid;}
 static readonly string win=Environment.GetFolderPath(Environment.SpecialFolder.Windows)+@"\";
 static readonly SecurityIdentifier user=WindowsIdentity.GetCurrent().User;
 static bool SameUser(IntPtr h){
   IntPtr tok;
   if(!OpenProcessToken(h,8,out tok))return false;
   try{using(var id=new WindowsIdentity(tok))return user.Equals(id.User);}
   finally{CloseHandle(tok);}
 }
 [DllImport("kernel32")] static extern bool GetSystemTimes(out long idle,out long kernel,out long usr);
 static long prevIdle,prevTotal;
 internal static int Cpu(){
   long idle,k,u;
   if(!GetSystemTimes(out idle,out k,out u))return -1;
   long elapsed=k+u-prevTotal,free=idle-prevIdle;
   bool valid=prevTotal!=0 && elapsed>0;
   prevTotal=k+u;prevIdle=idle;
   return valid?(int)Math.Max(0,Math.Min(100,100-100.0*free/elapsed)):-1;
 }
 static readonly int self=Process.GetCurrentProcess().Id,session=Process.GetCurrentProcess().SessionId;
 static HashSet<int> Protected(){
   var ids=new HashSet<int>{self,Pid(GetForegroundWindow())};
   if(!EnumWindows(delegate(IntPtr w,IntPtr c){
     if(IsWindowVisible(w)&&!IsIconic(w)&&(GetWindowLongW(w,-20)&128)==0)ids.Add(Pid(w));
     return true;
   },IntPtr.Zero))throw new InvalidOperationException();
   return ids;
 }
 static string FocusName(){
   try{using(var p=Process.GetProcessById(Pid(GetForegroundWindow())))return p.ProcessName;}
   catch(Exception){return "";}
 }
 static readonly HashSet<string> skip=new HashSet<string>(StringComparer.OrdinalIgnoreCase){
   "audiodg","dwm","explorer","MsMpEng","nvcontainer","SecurityHealthSystray","ctfmon","SearchHost","ShellExperienceHost","StartMenuExperienceHost","TextInputHost","GameBar","ApplicationFrameHost","SystemSettings","conhost","SearchApp","RuntimeBroker","Memory Compression"
 };
 internal static string Clean(){
   var blocked = Protected();
   var focus = FocusName();
   int count = 0, errors = 0;
   var before = Ler().livre;
   foreach (var p in Process.GetProcesses()) using (p) {
     try {
       int id = p.Id;
       if (blocked.Contains(id) || p.SessionId != session || p.WorkingSet64 < 24L * 1048576) continue;
       if (skip.Contains(p.ProcessName) || p.ProcessName == focus) continue;
       if (p.MainModule.FileName.StartsWith(win, StringComparison.OrdinalIgnoreCase)) continue;
       IntPtr handle=OpenProcess(0x1100,false,id);
         if(handle==IntPtr.Zero){errors++;continue;}
         try{
           if(!SameUser(handle)||p.HasExited||Pid(GetForegroundWindow())==id)continue;
           if(!EmptyWorkingSet(handle)){errors++;continue;}
           count++;
         }finally{CloseHandle(handle);}
     }catch(System.ComponentModel.Win32Exception){errors++;}
      catch(InvalidOperationException){}catch(ArgumentException){}
   }
   string denied=errors>0?"  ·  "+errors+" sem acesso":"";
   if (count == 0) return "Nenhum processo elegível" + denied;
   System.Threading.Thread.Sleep(1400);
   double change=((long)Ler().livre-(long)before)/1048576.0;
   return count+(count==1?" processo":" processos")+"  ·  RAM disponível "+change.ToString("+0.0;-0.0;0.0")+" MB"+denied;
 }
}
