using System.Text.Json;
using System.Security.Cryptography;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.IO.Compression;
using System.Reflection;

static class Updates {
 record Entry(string Path,long Size,string Hash);
 static readonly Dictionary<string,string> Pins=JsonSerializer.Deserialize<Dictionary<string,string>>(Assembly.GetExecutingAssembly().GetManifestResourceStream(Assembly.GetExecutingAssembly().GetManifestResourceNames().Single(n=>n.EndsWith(".pins.json"))));
 static readonly HashSet<string> dirs=new("AI AutoPlay BGM data Encyclopedia NavigationData PatchClient PowerSaver Skin System SystemEN".Split(' '),StringComparer.OrdinalIgnoreCase);
 static readonly HashSet<string> ext=new(".png .jpg .bmp .mp3 .wav .lua .lub .ttf .otf .eot .ani .ico .xml .txt .grf .spr .act .str .rsw .gnd .gat .rsm .tga .pal .json".Split(' '),StringComparer.OrdinalIgnoreCase);
 static readonly HashSet<string> root=new("DATA.INI GuildTip.txt RagnarokKR.ini Setup_English.ini dgVoodoo.conf ragnarok.ico tipOfTheDay.txt Uninstall.ico patch2.txt patch_allow.txt RagHash.dat".Split(' '),StringComparer.OrdinalIgnoreCase);
 static bool Safe(string path){
  if(path.Length>220 || path.Split('/').Any(x=>x.Length==0||x.StartsWith('.')||x.Trim()!=x||x.EndsWith('.')||x.IndexOfAny(Path.GetInvalidFileNameChars())>=0||System.Text.RegularExpressions.Regex.IsMatch(x,@"^(con|prn|aux|nul|com\d|lpt\d)(\.|$)",System.Text.RegularExpressions.RegexOptions.IgnoreCase)))return false;
  if(Pins.ContainsKey(path))return true;
  if(!path.Contains('/'))return root.Contains(path)||Path.GetExtension(path).Equals(".grf",StringComparison.OrdinalIgnoreCase);
  return dirs.Contains(path.Split('/')[0])&&ext.Contains(Path.GetExtension(path));
 }
 static string Local(string dir,string path){
  if(!Safe(path))throw new IOException("Caminho não permitido: "+path);
  foreach(var part in path.Split('/').Prepend("")){
   dir=Path.Combine(dir,part);
   if((Directory.Exists(dir)||File.Exists(dir)) && File.GetAttributes(dir).HasFlag(FileAttributes.ReparsePoint))throw new IOException("Link recusado.");
  }
  return dir;
 }
 static string Hash(string p){using var f=File.OpenRead(p);return Convert.ToHexString(SHA256.HashData(f));}
 static Entry[] Index(string dir){
  var files=Directory.EnumerateFiles(dir,"*",new EnumerationOptions{RecurseSubdirectories=true,AttributesToSkip=FileAttributes.ReparsePoint|FileAttributes.Hidden|FileAttributes.System,IgnoreInaccessible=false});
  var list=new List<Entry>();
  foreach(var f in files){
   var path=Path.GetRelativePath(dir,f).Replace('\\','/');
   if(!Safe(path))continue;
   string h=Hash(f);
   if(Pins.TryGetValue(path,out var pin)&&pin!=h)throw new IOException("Arquivo protegido diferente: "+path);
   list.Add(new(path,new FileInfo(f).Length,h));
  }
  return list.ToArray();
 }
 static void Transfer(Stream s,Stream f,long size,bool send){
  byte[] buf=new byte[262144];
  while(size>0){
   int n=(int)Math.Min(size,buf.Length);
   (send?f:s).ReadExactly(buf.AsSpan(0,n));(send?s:f).Write(buf,0,n);
   if(send){if(s.ReadByte()!=42)throw new IOException("Transferência interrompida.");}else s.WriteByte(42);
   size-=n;
  }
 }
 static void Serve(Stream s,string dir){
  Console.WriteLine("Preparando arquivos do cliente...");var index=Index(dir);
  using var mem=new MemoryStream();
  using(var gzip=new GZipStream(mem,CompressionLevel.Fastest,true))JsonSerializer.Serialize(gzip,index);
  var w=new BinaryWriter(s);w.Write((int)mem.Length);mem.Position=0;Transfer(s,mem,mem.Length,true);
  var r=new BinaryReader(s);
  int count=r.ReadInt32();if(count<0||count>index.Length)throw new InvalidDataException();
  var requested=new int[count];
  for(int i=0;i<count;i++)requested[i]=r.ReadInt32();
  using var bulk=new UploadStream(s);
  foreach(int j in requested){
   var entry=index[j];using var f=File.OpenRead(Local(dir,entry.Path));
   if(f.Length!=entry.Size)throw new IOException("Conteúdo mudou durante a atualização.");
   f.CopyTo(bulk);
  }
 }
 sealed class UploadStream(Stream socket):Stream {
  readonly byte[] block=new byte[262144]; int used;
  public override void Write(byte[] b,int o,int n){
   while(n>0){int take=Math.Min(block.Length-used,n);Array.Copy(b,o,block,used,take);used+=take;o+=take;n-=take;if(used==block.Length)Flush();}
  }
  protected override void Dispose(bool disposing){if(disposing)Flush();base.Dispose(disposing);}
  public override bool CanRead=>false;public override bool CanWrite=>true;public override bool CanSeek=>false;
  public override void Flush(){if(used==0)return;int n=used;used=0;using var m=new MemoryStream(block,0,n);Transfer(socket,m,n,true);} public override int Read(byte[] b,int i,int n)=>throw new NotSupportedException();
  public override long Length=>throw new NotSupportedException();public override long Position{get=>0;set=>throw new NotSupportedException();}
  public override long Seek(long l,SeekOrigin so)=>throw new NotSupportedException();public override void SetLength(long l)=>throw new NotSupportedException();
 }
 static void Pull(Stream s,string dir){
  Directory.CreateDirectory(dir);
  int len=new BinaryReader(s).ReadInt32();if(len<1||len>24000000)throw new InvalidDataException();
  using var mem=new MemoryStream();Transfer(s,mem,len,false);mem.Position=0;
  using var gzip=new GZipStream(mem,CompressionMode.Decompress);
  var index=JsonSerializer.Deserialize<Entry[]>(gzip);
  if(index.Length>100000||index.Sum(e=>e.Size)>20000000000L)throw new InvalidDataException();
  var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  var needed=new List<int>();
  for(int j=0;j<index.Length;j++){
   var e=index[j];var f=Local(dir,e.Path);
   if(e.Size<0||!seen.Add(e.Path)||Pins.TryGetValue(e.Path,out var pin)&&pin!=e.Hash)throw new InvalidDataException();
   if(j%5000==0)Console.WriteLine($"Conferindo arquivos {j}/{index.Length}");
   if(!File.Exists(f)||new FileInfo(f).Length!=e.Size||Hash(f)!=e.Hash)needed.Add(j);
  }
  var writer=new BinaryWriter(s);writer.Write(needed.Count);foreach(int j in needed)writer.Write(j);
  long total=needed.Sum(j=>index[j].Size),remaining=total;
  Console.WriteLine($"Atualizando {needed.Count} arquivos ({total/1048576} MB)...");
  var buf=new byte[262144];int at=0,valid=0,last=-1;
  foreach(int j in needed){
   var e=index[j];var dst=Local(dir,e.Path);
   Directory.CreateDirectory(Path.GetDirectoryName(dst));string tmp=dst+".idv-"+Guid.NewGuid();
   try{
    using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write)){
     long left=e.Size;
     while(left>0){
      if(at==valid){
       valid=(int)Math.Min(buf.Length,remaining);at=0;
       s.ReadExactly(buf.AsSpan(0,valid));s.WriteByte(42);remaining-=valid;
       int percent=(int)((total-remaining)*100/total);if(last!=percent){Console.WriteLine(percent+"%");last=percent;}
      }
      int n=(int)Math.Min(left,valid-at);f.Write(buf,at,n);at+=n;left-=n;
     }
    }
    if(Hash(tmp)!=e.Hash)throw new IOException("Falha de integridade: "+e.Path);
    File.Move(tmp,dst,true);
   }finally{if(File.Exists(tmp))File.Delete(tmp);}
  }
  string state=Path.Combine(dir,".idv-index");
  if(File.Exists(state))foreach(var old in JsonSerializer.Deserialize<Entry[]>(File.ReadAllBytes(state))){
   if(seen.Contains(old.Path))continue;
   var file=Local(dir,old.Path);
   if(File.Exists(file)&&Hash(file)==old.Hash)File.Move(file,file+".retirado-"+Guid.NewGuid());
  }
  File.WriteAllBytes(state,JsonSerializer.SerializeToUtf8Bytes(index));
  Console.WriteLine("Atualização concluída.");
 }
 public static TcpClient Pair(string dir,bool serve,out Task task){
  using var l=new TcpListener(IPAddress.Loopback,0);l.Start();
  var a=new TcpClient(AddressFamily.InterNetwork);a.Connect((IPEndPoint)l.LocalEndpoint);var b=l.AcceptTcpClient();
  if(!b.Client.RemoteEndPoint.Equals(a.Client.LocalEndPoint))throw new IOException();
  a.NoDelay=b.NoDelay=true;b.ReceiveTimeout=b.SendTimeout=300000;
  task=Task.Run(()=>{using(b){if(serve)Serve(b.GetStream(),dir);else Pull(b.GetStream(),dir);}});
  return a;
 }
 public static void Test(string src,string dst){
  using var a=Pair(src,true,out var task);
  try{Pull(a.GetStream(),dst);}finally{if(task.IsFaulted)Console.WriteLine(task.Exception);}task.GetAwaiter().GetResult();
 }
}



