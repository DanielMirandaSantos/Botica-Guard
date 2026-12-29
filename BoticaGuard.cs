using System;
using System.Net;
using System.Text;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Collections.Generic;
using Microsoft.Win32;

class BoticaGuard {
 static volatile bool stop;
 static string[] names={"AutoHotkey","AutoHotkey64","AutoHotkey32","AutoHotkeyU64","AutoHotkeyU32","AutoHotkeyA32","TinyTask","MacroRecorder","PuloversMacroCreator"};
 static HashSet<string> found=new HashSet<string>();
 static void Match(string name,string tag,bool partial){
   foreach(string n in names)
     if(partial ? name.IndexOf(n+".exe",StringComparison.OrdinalIgnoreCase)>=0 : String.Equals(n,name,StringComparison.OrdinalIgnoreCase))
        found.Add(tag+n);
 }
 static void Startup(){
   foreach(RegistryKey root in new RegistryKey[]{Registry.CurrentUser,Registry.LocalMachine})
    try{
      using(RegistryKey k=root.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run")){
        if(k!=null) foreach(string n in k.GetValueNames()) Match(Convert.ToString(k.GetValue(n)),"inicio-",true);
      }
    }catch{found.Add("inicio-incompleto");}
 }
 static string Post(Uri uri,string token,string state){
   using(WebClient w=new WebClient()){
     w.Headers["Authorization"]="Bearer "+token;
     w.Headers["Content-Type"]="text/plain";
     return w.UploadString(uri,state+"|"+String.Join(",",found));
   }
 }
 static void Main(){
   Console.OutputEncoding=Encoding.UTF8;
   Console.WriteLine("BOTICA GUARD | Sessão voluntária de PvP\nReiniciar antes é opcional. Para reiniciar por conta própria, feche agora.");
   Console.WriteLine("Lê os nomes dos processos a cada 10 s e as entradas Run ao iniciar. Envia só indicadores conhecidos, falhas e presença ao servidor da partida. Não grava tela, teclas, caminhos ou listas de programas. Feche com Q.");
   Console.WriteLine("Cole o link Guard privado recebido do bot. Use apenas o endereço oficial do servidor.");
   Uri link;
   if(!Uri.TryCreate(Console.ReadLine(),UriKind.Absolute,out link)||link.Scheme!="https"||link.Fragment.Length<32||link.UserInfo!="") return;
   Uri url=new Uri(link,"/guard");
   Console.WriteLine("Destino: "+url+" | Digite ACEITO para iniciar.");
   if(Console.ReadLine()!="ACEITO") return;
   ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
   Console.CancelKeyPress+=(s,e)=>{e.Cancel=true;stop=true;};
   string token=link.Fragment.Substring(1);
   try{
     if(Post(url,token,"inicio")!="ok")return;
     Startup();
     while(!stop){
       foreach(Process proc in Process.GetProcesses()){
         using(proc){try{Match(proc.ProcessName,"ativo-",false);}catch(InvalidOperationException){}catch{found.Add("leitura-incompleta");}}
       }
       if(Post(url,token,"ativo")!="ok")break;
       Console.WriteLine(DateTime.Now.ToShortTimeString()+" | Ativo. Q para sair.");
       for(int j=0;j<40&&!stop;j++){
         Thread.Sleep(250);
         if(Console.KeyAvailable&&Console.ReadKey(true).Key==ConsoleKey.Q)stop=true;
       }
     }
     if(stop) Post(url,token,"fim");
   }catch(WebException){Console.WriteLine("Sessão encerrada ou conexão indisponível.");}
 }
}
