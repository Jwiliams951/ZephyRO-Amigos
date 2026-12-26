using Steamworks;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;

Console.OutputEncoding = Encoding.UTF8;
int[] ports = [6900,6121,5121,8888];
const int channel = 24109;
var listeners = new Dictionary<int,TcpListener>();
var pipes = new Dictionary<(ulong id,int stream),TcpClient>();
var buffer = new byte[16389];
bool ready=false;
try {
 Console.Title=Install.Name;
 if(args.Length==3 && args[0]=="--locale-test"){Language.Prepare(args[1],args[2]=="pt-BR");return;}
 if(args.Length==3 && args[0]=="--sync-test"){Updates.Test(args[1],args[2]);return;}
 if(args.Length==2 && args[0]=="--vdf-test"){
  var v=Install.Edit(File.ReadAllBytes(args[1]),Install.Exe,Path.GetFullPath("local/ZephyRO Client/!!Start Game.exe"));
  if(!v.SequenceEqual(Install.Edit(v,Install.Exe,"")))throw new Exception("Duplicado");
  Console.WriteLine("VDF OK");return;
 }
 if(args.Length==2 && args[0]=="--setup-host"){Install.Run(Path.GetFullPath(args[1]));return;}
 if(args.Length==0&&!Install.Installed){Install.Run();return;}
 if(args.Contains("--install")){
  System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("steam://install/480"){UseShellExecute=true});
  return;
 }
 if(args.Contains("--test")){
  foreach(int port in ports){
   var l=new TcpListener(IPAddress.Loopback,port); l.Start();
   using var a=new TcpClient(); a.Connect(IPAddress.Loopback,port);
   using var b=l.AcceptTcpClient(); a.GetStream().WriteByte(42);
   if(b.GetStream().ReadByte()!=42) throw new IOException();
   l.Stop(); Console.WriteLine($"TCP local {port} OK");
  }
  return;
 }
 Environment.CurrentDirectory=AppContext.BaseDirectory;
 Environment.SetEnvironmentVariable("SteamAppId","480");
 string hostFile=Path.Combine(AppContext.BaseDirectory,"host.txt");
 bool owner=File.Exists(hostFile);
 string game=owner?File.ReadAllText(hostFile).Trim():Install.Game;
 void ConfigureVideo(){
  string options=Path.Combine(game,"savedata","OptionInfo.lua");
  if(File.Exists(options))return;
  string setup=Path.Combine(game,"Setup.exe");
  using var check=File.OpenRead(setup);
  if(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(check))!="05C67B70EA48DC43E086C11AE5B09A428C6E5E6330F1B77D1A0D78AF7D235FEF")
   throw new IOException("O configurador não confere com a versão da Gravity.");
  Console.WriteLine("Primeiro acesso: abra o Ragnarok Setup, escolha a resolução e salve em OK. Verifique GRAVITY Co., Ltd. no aviso do Windows.");
  Console.Write("Abrir agora? [S/N] ");
  if(!string.Equals(Console.ReadLine()?.Trim(),"S",StringComparison.OrdinalIgnoreCase))throw new IOException("Configuração adiada.");
  Directory.CreateDirectory(Path.GetDirectoryName(options));
  using var cfg=Process.Start(new ProcessStartInfo(setup){WorkingDirectory=game,UseShellExecute=true});
  cfg.WaitForExit();
  if(!File.Exists(options))throw new IOException("O Setup não salvou as opções. Abra novamente e confirme em OK.");
 }
 void Play(){
  var exe=Path.Combine(game,"!!Start Game.exe");
  if(!File.Exists(exe))throw new IOException("Cliente incompleto.");
  if(Process.GetProcessesByName("!!Start Game").Length>0||Process.GetProcessesByName("!!Start Game HD").Length>0)throw new IOException("O cliente já está aberto. Aguarde ou feche-o.");
    Console.WriteLine("Abrindo Ragnarok IDV. Aguarde sem clicar novamente...");
  Language.Prepare(game,Language.Portuguese);
  var proc=Process.Start(new ProcessStartInfo(exe){WorkingDirectory=game,UseShellExecute=false});
  Language.Watch(proc);
  if(owner){
   for(int i=0; i<180; i++){
    if(proc.WaitForExit(1000))throw new IOException("O processo terminou antes de mostrar a janela. Código "+proc.ExitCode+". Para ajustar a resolução, use Setup.exe na pasta do cliente.");
    proc.Refresh();if(proc.MainWindowHandle!=IntPtr.Zero){proc.WaitForExit();return;}
    if(i%15==14)Console.WriteLine($"Carregando... {i+1}s (PID {proc.Id})");
   }
   Console.WriteLine("O jogo ainda não exibiu uma janela. Não inicie outra cópia.");
  }
 }
 if(owner&&args.Length==0){Environment.SetEnvironmentVariable("SteamAppId",null);

  if(Account.Show().GetAwaiter().GetResult()){ConfigureVideo();Play();}return;
 }
 const string native="steam_api64.dll";
 const string sha="1ADD7F151FA644870A735AE86E68D1F019F296130D8E7C0A7ED3ECC7482DCCBC";
 bool Valid(byte[] bytes)=>Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes))==sha;
 if(!File.Exists(native)){
  Console.Write("Baixar a DLL da Valve do GitHub Steamworks.NET 2024.8.0 e conferir SHA-256? [S/N] ");
  if(!string.Equals(Console.ReadLine(),"s",StringComparison.OrdinalIgnoreCase))return;
  using var http=new HttpClient();
  var bytes=http.GetByteArrayAsync("https://raw.githubusercontent.com/rlabrecque/Steamworks.NET/2024.8.0/com.rlabrecque.steamworks.net/Plugins/steam_api64.dll").GetAwaiter().GetResult();
  if(!Valid(bytes))throw new Exception("Hash inesperado. Download cancelado.");
  using var file=File.Open(native,FileMode.CreateNew);file.Write(bytes);
 }
 if(!Valid(File.ReadAllBytes(native))) throw new Exception("DLL incompatível. Use uma pasta vazia.");
 if(!File.Exists("steam_appid.txt")) File.WriteAllText("steam_appid.txt","480",Encoding.ASCII);
 ready=SteamAPI.Init();
 if(!ready || SteamUtils.GetAppID().m_AppId!=480 || !SteamUser.BLoggedOn()) throw new Exception("Abra a Steam online com o AppID de teste 480.");
 if(args.Contains("--check")){Console.WriteLine("Steam online, AppID 480 OK");return;}
 Console.WriteLine("Seu SteamID64: "+SteamUser.GetSteamID());
 bool host=owner;
 if(!host && (Process.GetProcessesByName("!!Start Game").Length>0||Process.GetProcessesByName("!!Start Game HD").Length>0))throw new IOException("Feche o cliente antes de atualizar.");
 Console.Write(host?"SteamIDs autorizados, separados por espaço: ":"SteamID do anfitrião de confiança que fornecerá os arquivos: ");
 var peers=Console.ReadLine().Split(' ',StringSplitOptions.RemoveEmptyEntries).Select(ulong.Parse).ToHashSet();
 bool Allowed(ulong id)=>peers.Contains(id) && SteamFriends.HasFriend(new CSteamID(id),EFriendFlags.k_EFriendFlagImmediate);
 if(peers.Count==0 || (!host && peers.Count!=1) || !peers.All(Allowed)) throw new Exception("Confira os IDs e a amizade na Steam.");
 using var request=Callback<P2PSessionRequest_t>.Create(r=>{
  if(Allowed(r.m_steamIDRemote.m_SteamID)) SteamNetworking.AcceptP2PSessionWithUser(r.m_steamIDRemote);
 });
 using var failure=Callback<P2PSessionConnectFail_t>.Create(r=>{
  Console.WriteLine("Falha P2P "+r.m_eP2PSessionError);
  foreach(var k in pipes.Keys.Where(k=>k.id==r.m_steamIDRemote.m_SteamID).ToArray()) Drop(k);
 });
 void Drop((ulong,int) k){if(pipes.Remove(k,out var c)) c.Dispose();}
 bool Send((ulong id,int stream) k,byte op,int size=0){
  buffer[0]=op; BitConverter.TryWriteBytes(buffer.AsSpan(1),k.stream);
  return SteamNetworking.SendP2PPacket(new CSteamID(k.id),buffer,(uint)(size+5),EP2PSend.k_EP2PSendReliable,channel);
 }
 if(!host) foreach(var port in ports){
  var l=new TcpListener(IPAddress.Loopback,port); l.Start(); listeners.Add(port,l);
 }
 Console.WriteLine(host?"Ragnarok IDV | Hospedando. Deixe esta janela aberta.":"Verificando arquivos com o anfitrião...");
 int serial=Random.Shared.Next(1,100000000);
 Task sync=null,video=null; Task<bool> account=null;
 if(!host){
  var k=(peers.Single(),++serial);
  pipes.Add(k,Updates.Pair(game,false,out sync));
  if(!Send(k,14))throw new IOException("Falha de conexão.");
 }
 while(true){
  if(sync?.IsCompleted==true){sync.GetAwaiter().GetResult();sync=null;account=Account.Show();}
  if(account?.IsCompleted==true){if(!account.GetAwaiter().GetResult())return;account=null;video=Task.Run(ConfigureVideo);}
  if(video?.IsCompleted==true){video.GetAwaiter().GetResult();video=null;Play();Console.WriteLine("Mantenha esta janela aberta enquanto joga.");}
  SteamAPI.RunCallbacks();
  foreach(var (port,l) in listeners) if(l.Pending() && pipes.Count<64){
   var k=(peers.Single(),++serial);
   pipes.Add(k,l.AcceptTcpClient()); pipes[k].SendTimeout=1500;
   if(!Send(k,(byte)(10+Array.IndexOf(ports,port)))) Drop(k);
  }
  for(int i=0;i<128 && SteamNetworking.IsP2PPacketAvailable(out uint length,channel);i++){
   var data=length>buffer.Length?new byte[length]:buffer;
   if(!SteamNetworking.ReadP2PPacket(data,length,out uint n,out CSteamID user,channel)) break;
   if(n<5 || n>buffer.Length || !Allowed(user.m_SteamID)) continue;
   var k=(user.m_SteamID,BitConverter.ToInt32(data,1));
   int op=data[0];
   try {
    if(host && op==14 && !pipes.ContainsKey(k) && pipes.Count<64 && pipes.Keys.Count(x=>x.id==k.Item1)<8){pipes.Add(k,Updates.Pair(game,true,out var upload)); _=upload.ContinueWith(t=>Console.Error.WriteLine(t.Exception.GetBaseException().Message),TaskContinuationOptions.OnlyOnFaulted);} else if(host && op>=10 && op<14 && !pipes.ContainsKey(k)){
     if(pipes.Count>=64){Send(k,2);continue;}
     var c=new TcpClient(){SendTimeout=1500}; pipes.Add(k,c);
     c.Connect(IPAddress.Loopback,ports[op-10]);
    } else if(op==2) Drop(k);
    else if(op==1 && pipes.TryGetValue(k,out var c)) c.GetStream().Write(data,5,(int)n-5);
   } catch(Exception e){Console.WriteLine(e.Message);Drop(k);Send(k,2);}
  }
  foreach(var (k,c) in pipes.ToArray()){
   try{
    if(!Allowed(k.id)) {Drop(k);continue;}
    if(!c.Client.Poll(0,SelectMode.SelectRead)) continue;
    int count=c.GetStream().Read(buffer,5,buffer.Length-5);
    if(count>0 && Send(k,1,count)) continue;
   }catch(IOException){}
   Drop(k);Send(k,2);
  }
  Thread.Sleep(4);
 }
} catch(Exception e){
 Console.Error.WriteLine(e.Message);Environment.ExitCode=1;
 if(args.Length==0 || args.Contains("--setup-host")){Console.WriteLine("Pressione Enter para sair.");Console.ReadLine();}
} finally {
 foreach(var c in pipes.Values)c.Dispose();
 foreach(var l in listeners.Values)l.Stop();
 if(ready) SteamAPI.Shutdown();
}


