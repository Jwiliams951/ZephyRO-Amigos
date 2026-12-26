using System.Diagnostics;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;

static class Language {
 static string Pref=>Path.Combine(Install.Home,"language.txt");
 public static bool Portuguese=>!File.Exists(Pref)||File.ReadAllText(Pref).Trim()!="en";
 static void Save(bool pt){
  Directory.CreateDirectory(Install.Home);
  File.WriteAllText(Pref,pt?"pt-BR":"en");
 }
 public static ComboBox Picker(){
  var combo=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=178,AccessibleName="Idioma do jogo"};
  combo.Items.AddRange(["Português (Brasil)","English"]);
  combo.SelectedIndex=Portuguese?0:1;
  return combo;
 }
 public static void AddTo(Form dialog){
  var label=new Label{Text="Idioma",ForeColor=Color.White,Location=new Point(235,22),Size=new Size(61,24)};
  var combo=Picker();combo.Location=new Point(298,18);
  combo.SelectionChangeCommitted+=(_,_)=>Save(combo.SelectedIndex==0);
  dialog.Controls.AddRange([label,combo]);
 }
 static byte[] Compress(byte[] bytes){
  using var output=new MemoryStream();
  using(var zip=new ZLibStream(output,CompressionLevel.Optimal,true))zip.Write(bytes);
  return output.ToArray();
 }
 static void Atomic(string file,byte[] content){
  string tmp=file+"."+Guid.NewGuid()+".tmp";
  File.WriteAllBytes(tmp,content);
  File.Move(tmp,file,true);
 }
 // Preserve the original server connection archive and add a higher-priority message table.
 public static void Prepare(string game,bool pt){
  string path=Path.Combine(game,"data","IDV",pt?"pt-BR.txt":"en.txt");
  if(!File.Exists(path))throw new IOException("Pacote de idioma ausente. Atualize com o anfitrião.");
  byte[] messages=File.ReadAllBytes(path);
  if(messages.Length>500000||messages.Count(b=>b==35)!=4023)throw new InvalidDataException("Tabela de idioma inválida.");
  var original=File.ReadAllBytes(Path.Combine(game,"server-config.grf"));
  int pos=checked(46+BitConverter.ToInt32(original,30));
  if(pos<46||pos>original.Length-8||BitConverter.ToInt32(original,42)!=0x200)throw new InvalidDataException("GRF de conexão incompatível.");
  int size=BitConverter.ToInt32(original,pos+4);
  if(size<1||size>2000000)throw new InvalidDataException();
  byte[] table=new byte[size];
  using(var zip=new ZLibStream(new MemoryStream(original,pos+8,original.Length-pos-8),CompressionMode.Decompress))zip.ReadExactly(table);
  var compressed=Compress(messages);
  using var index=new MemoryStream();
  using var w=new BinaryWriter(index);
  w.Write(table);w.Write(Encoding.ASCII.GetBytes("data\\msgstringtable.txt\0"));
  w.Write(compressed.Length);w.Write(compressed.Length);w.Write(messages.Length);w.Write((byte)1);w.Write(pos-46);
  var end=Compress(index.ToArray());
  using var pack=new MemoryStream();
  using var writer=new BinaryWriter(pack);
  writer.Write(original,0,30);writer.Write(pos-46+compressed.Length);writer.Write(original,34,4);
  writer.Write(BitConverter.ToInt32(original,38)+1);writer.Write(original,42,pos-42);
  writer.Write(compressed);writer.Write(end.Length);writer.Write((int)index.Length);writer.Write(end);
  string ini=Path.Combine(game,"DATA.INI");
  var text=Encoding.Latin1.GetString(File.ReadAllBytes(ini));
  var updated=text.Replace("0=server-config.grf","0=idv-language.grf");
  if(!updated.StartsWith("[Data]",StringComparison.OrdinalIgnoreCase)||!updated.Split('\n').Any(l=>l.Trim()=="0=idv-language.grf"))throw new IOException("DATA.INI não reconhecido.");
  Atomic(Path.Combine(game,"idv-language.grf"),pack.ToArray());
  if(text!=updated)Atomic(ini,Encoding.Latin1.GetBytes(updated));
 }

 public static void Watch(Process process){
  var thread=new Thread(()=>{
   using var window=new LanguageWindow(process);
   Application.Run();
  }){IsBackground=true};
  thread.SetApartmentState(ApartmentState.STA);thread.Start();
 }
 sealed class LanguageWindow:NativeWindow,IDisposable {
  [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint modifiers,uint key);
  [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
  [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint id);
  readonly Process game;
  readonly System.Windows.Forms.Timer timer=new(){Interval=200};
  bool registered,showing;
  bool Active(){GetWindowThreadProcessId(GetForegroundWindow(),out var pid);return pid==game.Id;}
  public LanguageWindow(Process p){
   game=p;CreateHandle(new CreateParams{Parent=new IntPtr(-3)});
   timer.Tick+=(_,_)=>{
    if(game.HasExited){Application.ExitThread();return;}
    if(Active()&&!registered)registered=RegisterHotKey(Handle,41,0x4006,0x4c);
    else if(!Active()&&registered){UnregisterHotKey(Handle,41);registered=false;}
   };timer.Start();
  }
  protected override void WndProc(ref Message m){
   if(m.Msg!=0x312||m.WParam.ToInt32()!=41||showing||!Active()){base.WndProc(ref m);return;}
   showing=true;
   try{
    using var f=new Form{Text="Ragnarok IDV • Game Settings",StartPosition=FormStartPosition.CenterScreen,TopMost=true,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=Color.FromArgb(15,28,49),ClientSize=new Size(432,236),Font=new Font("Segoe UI",11)};
    var combo=Picker();combo.SetBounds(24,59,380,32);
    var save=new Button{Text="Salvar / Save",BackColor=Color.FromArgb(255,212,139),FlatStyle=FlatStyle.Flat,DialogResult=DialogResult.OK};
    save.SetBounds(24,171,380,42);
    f.Controls.AddRange([new Label{Text="Idioma do jogo   /   Language",ForeColor=Color.White,Bounds=new Rectangle(24,21,380,29)},combo,new Label{Text="A mudança vale quando reabrir o jogo.\nRestart the game to apply changes.",ForeColor=Color.LightBlue,Bounds=new Rectangle(24,105,380,60)},save]);
    f.AcceptButton=save;if(f.ShowDialog()==DialogResult.OK)Save(combo.SelectedIndex==0);
   }finally{showing=false;}
  }
  public void Dispose(){timer.Dispose();if(registered)UnregisterHotKey(Handle,41);DestroyHandle();}
 }
}
