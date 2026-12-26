using System.Diagnostics;
using System.Text;
using Microsoft.Win32;

static class Install {
 public const string Name="Ragnarok IDV";
 public static string Home=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RagnarokIDV");
 public static string Exe=>Path.Combine(Home,"RagnarokIDV.exe");
 public static string Game=>Path.Combine(Home,"Client");
 public static bool Installed=>string.Equals(Environment.ProcessPath,Exe,StringComparison.OrdinalIgnoreCase);
 static void Z(BinaryWriter w,string s){w.Write(Encoding.UTF8.GetBytes(s));w.Write((byte)0);}
 static string ReadZ(BinaryReader r){
  var start=r.BaseStream.Position;
  while(r.ReadByte()!=0){}
  int count=(int)(r.BaseStream.Position-start-1);
  r.BaseStream.Position=start;
  string s=Encoding.UTF8.GetString(r.ReadBytes(count));r.ReadByte();return s;
 }
 static void Parse(BinaryReader r,Dictionary<string,string> fields,int depth=0){
  if(depth>12)throw new InvalidDataException();
  while(true){
   int type=r.ReadByte();if(type==8)return;
   string key=ReadZ(r);
   switch(type){
    case 0:Parse(r,new(),depth+1);break;
    case 1:fields[key]=ReadZ(r);break;
    case 2:case 3:case 4:case 6:r.ReadInt32();break;
    case 7:r.ReadInt64();break;
    default:throw new InvalidDataException("Formato Steam desconhecido.");
   }
  }
 }
 public static byte[] Edit(byte[] data,string exe,string old){
  using var ms=new MemoryStream(data);
  using var r=new BinaryReader(ms);
  using var output=new MemoryStream();
  using var w=new BinaryWriter(output);
  if(r.ReadByte()!=0 || ReadZ(r)!="shortcuts")throw new InvalidDataException();
  w.Write((byte)0);Z(w,"shortcuts");int idx=0;
  while(r.ReadByte()==0){
   ReadZ(r);int start=(int)ms.Position;
   var f=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
   Parse(r,f);
   var target=f.GetValueOrDefault("exe","").Trim('"');
   if(target.Equals(exe,StringComparison.OrdinalIgnoreCase) ||
      (old.Length>0 && target.Equals(old,StringComparison.OrdinalIgnoreCase) && f.GetValueOrDefault("appname")=="ZephyRO"))continue;
   w.Write((byte)0);Z(w,(idx++).ToString());w.Write(data,start,(int)ms.Position-start);
  }
  if(data[ms.Position-1]!=8 || r.ReadByte()!=8 || ms.Position!=ms.Length)throw new InvalidDataException();
  w.Write((byte)0);Z(w,idx.ToString());
  void S(string k,string v){w.Write((byte)1);Z(w,k);Z(w,v);}
  void N(string k,uint v){w.Write((byte)2);Z(w,k);w.Write(v);}
  string quoted="\""+exe+"\"";uint crc=uint.MaxValue;
  foreach(byte b in Encoding.UTF8.GetBytes(quoted+Name)){
   crc^=b;for(int i=0;i<8;i++)crc=(crc>>1)^((crc&1)!=0?0xedb88320u:0u);
  }
  N("appid",~crc|0x80000000u);S("AppName",Name);S("Exe",quoted);S("StartDir",Path.GetDirectoryName(exe));
  S("icon","");S("ShortcutPath","");S("LaunchOptions","");N("IsHidden",0);N("AllowDesktopConfig",1);
  N("AllowOverlay",1);N("OpenVR",0);N("Devkit",0);S("DevkitGameID","");N("DevkitOverrideAppID",0);
  N("LastPlayTime",0);S("FlatpakAppID","");S("sortas","");w.Write((byte)0);Z(w,"tags");
  w.Write(new byte[]{8,8,8,8});return output.ToArray();
 }
 public static byte[] Empty=>Encoding.ASCII.GetBytes("\0shortcuts\0\b\b");
 public static void Run(string hostDir=""){
  string steam=(string)Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null)??throw new Exception("Instale a Steam primeiro.");
  var users=Directory.GetDirectories(Path.Combine(steam,"userdata")).Where(p=>uint.TryParse(Path.GetFileName(p),out var id)&&id>0 && Directory.Exists(Path.Combine(p,"config"))).ToArray();
  var active=unchecked((uint)(int)(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam\ActiveProcess","ActiveUser",0)??0));
  var user=users.FirstOrDefault(p=>Path.GetFileName(p)==active.ToString());
  if(user==null && users.Length==1)user=users[0];
  if(user==null)throw new Exception("Abra a Steam na conta desejada e tente novamente.");
  if(Process.GetProcessesByName("steam").Length>0){
   Console.WriteLine("Para registrar o atalho, escolha Steam > Sair. Aguardo o encerramento. Nenhum jogo será fechado pelo instalador.");
   while(Process.GetProcessesByName("steam").Length>0)Thread.Sleep(1000);
   Thread.Sleep(1500);
  }
  Directory.CreateDirectory(Home);
  if(!Installed) File.Copy(Environment.ProcessPath,Exe,true);
  if(hostDir!="")File.WriteAllText(Path.Combine(Home,"host.txt"),hostDir);
  var file=Path.Combine(user,"config","shortcuts.vdf");
  byte[] before=File.Exists(file)?File.ReadAllBytes(file):Empty;
  var after=Edit(before,Exe,hostDir==""?"":Path.Combine(hostDir,"!!Start Game.exe"));
  if(Process.GetProcessesByName("steam").Length>0)throw new Exception("A Steam reabriu. Tente novamente.");
  if(!before.SequenceEqual(after)){
   string temp=file+".idv-"+Guid.NewGuid();
   File.WriteAllBytes(temp,after);
   if(File.Exists(file))File.Replace(temp,file,file+"."+Guid.NewGuid()+".bak");else File.Move(temp,file);
  }
  dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
  dynamic link=shell.CreateShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),Name+".lnk"));
  link.TargetPath=Exe;link.WorkingDirectory=Home;link.Save();
  Console.WriteLine("Instalado. Abra Ragnarok IDV na biblioteca da Steam.");
  Process.Start(new ProcessStartInfo(Path.Combine(steam,"steam.exe")){UseShellExecute=true});
 }
}
