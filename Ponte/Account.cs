using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Buffers.Binary;
using System.Security.Cryptography;

static class Account {
 public static async Task Register(string name,string password,bool female){
  if(!Regex.IsMatch(name,@"\A[A-Za-z0-9]{4,20}\z"))throw new ArgumentException("Use de 4 a 20 letras sem acentos ou números.");
  if(!Regex.IsMatch(password,@"\A[!-~]{8,20}\z"))throw new ArgumentException("Use de 8 a 20 caracteres sem espaços ou acentos.");
  byte[] packet=new byte[55];
  try{
   packet[0]=0x64; packet[2]=55;
   Encoding.ASCII.GetBytes(name+(female?"_F":"_M"),packet.AsSpan(6,24));
   Encoding.ASCII.GetBytes(password,packet.AsSpan(30,24));
   using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(15));
   using var client=new TcpClient(AddressFamily.InterNetwork);
   await client.ConnectAsync(IPAddress.Loopback,6900,timeout.Token);
   var stream=client.GetStream();
   await stream.WriteAsync(packet,timeout.Token);
   byte[] head=new byte[4];
   await stream.ReadExactlyAsync(head,timeout.Token);
   var op=BinaryPrimitives.ReadUInt16LittleEndian(head);
   if(op==0x0ac4){
    int size=BinaryPrimitives.ReadUInt16LittleEndian(head.AsSpan(2));
    if(size<64||size>8192)throw new IOException();
    await stream.ReadExactlyAsync(new byte[size-4],timeout.Token);
    return;
   }
   if(op is 0x6a or 0x83e or 0x81)
    throw new InvalidOperationException("Cadastro recusado. Aguarde 10 segundos e confira se o nome já está em uso.");
   throw new IOException();
  }finally{CryptographicOperations.ZeroMemory(packet);}
 }

 public static Task<bool> Show(){
  var result=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
  var thread=new Thread(()=>{
   try{
    Application.EnableVisualStyles();
    Application.SetHighDpiMode(HighDpiMode.SystemAware);
    using var dialog=new Form{Text="Ragnarok IDV • Acesso",StartPosition=FormStartPosition.CenterScreen,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,ClientSize=new Size(510,542),BackColor=Color.FromArgb(15,28,49),Font=new Font("Segoe UI",10),AutoScaleMode=AutoScaleMode.Dpi};
    var gold=Color.FromArgb(255,212,139);var pale=Color.FromArgb(198,215,235);
    Label LabelAt(string text,int y,int h,Color color,float size=10,bool bold=false){
     var label=new Label{Text=text,Location=new Point(34,y),Size=new Size(442,h),ForeColor=color,Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular)};
     dialog.Controls.Add(label);return label;
    }
    Button Btn(string text,int y,Color bg){
     var b=new Button{Text=text,Location=new Point(34,y),Size=new Size(442,44),BackColor=bg,ForeColor=Color.FromArgb(15,28,49),FlatStyle=FlatStyle.Flat,Font=new Font("Segoe UI",11,FontStyle.Bold),Cursor=Cursors.Hand};
     b.FlatAppearance.BorderSize=0;dialog.Controls.Add(b);return b;
    }
    LabelAt("RAGNAROK   /   IDV",24,24,gold,10,true);
    var title=LabelAt("Primeira vez por aqui?",52,48,Color.White,21,true);
    var tip=LabelAt("Crie uma conta do servidor. Use uma senha exclusiva, diferente da sua senha da Steam.",105,52,pale,10.5f);
    var inputs=new List<Control>();
    TextBox Field(string caption,int y,bool secret){
     inputs.Add(LabelAt(caption,y,22,pale,10,true));
     var field=new TextBox{Location=new Point(34,y+24),Size=new Size(442,28),UseSystemPasswordChar=secret,Font=new Font("Segoe UI",12),MaxLength=40,AccessibleName=caption};
     inputs.Add(field);dialog.Controls.Add(field);return field;
    }
    var user=Field("Usuário   •   4 a 20 letras ou números",158,false);
    var pass=Field("Senha   •   8 a 20 caracteres",219,true);
    var confirm=Field("Confirme a senha",280,true);
    var male=new RadioButton{Text="Masculino",Checked=true,ForeColor=pale,Location=new Point(34,341),Width=170};
    var female=new RadioButton{Text="Feminino",ForeColor=pale,Location=new Point(230,341),Width=170};
    dialog.Controls.AddRange([male,female]);inputs.AddRange([male,female]);
    var status=LabelAt("",371,48,Color.LightSalmon);
    var register=Btn("Criar conta",420,gold);
    var play=Btn("Já tenho conta  •  Jogar",476,Color.FromArgb(146,229,222));
    bool busy=false;
    dialog.FormClosing+=(_,e)=>e.Cancel=busy;
    play.Click+=(_,_)=>dialog.DialogResult=DialogResult.OK;
    dialog.AcceptButton=register;
    register.Click+=async (_,_)=>{
     if(busy)return;
     if(pass.Text!=confirm.Text){status.Text="As senhas devem ser iguais.";return;}
     busy=true;register.Enabled=play.Enabled=false;inputs.ForEach(c=>c.Enabled=false);
     string name=user.Text.Trim();
     status.Text="Conectando ao servidor...";
     try{
      await Register(name,pass.Text,female.Checked);
      pass.Clear();confirm.Clear();inputs.ForEach(c=>c.Hide());register.Hide();
      title.Text="Conta criada!";
      tip.Text="Na tela do Ragnarok, deixe Integrated Account selecionado. Feche a lista para ver o campo de usuário.";
      LabelAt("Seu usuário",183,26,pale,11,true);
      LabelAt(name,212,57,gold,21,true);
      LabelAt("Digite esse nome e a senha que escolheu. Clique em Login. Não adicione _M ou _F.",281,84,pale,12);
      status.Text="";play.Text="Abrir Ragnarok IDV";dialog.AcceptButton=play;play.Top=420;
     }catch(Exception ex){
      status.Text=ex is ArgumentException or InvalidOperationException?ex.Message:"Sem confirmação do servidor. Confira a conexão e a ponte Steam antes de tentar de novo.";
     }finally{busy=false;register.Enabled=play.Enabled=true;inputs.ForEach(c=>c.Enabled=true);}
    };
    Language.AddTo(dialog);
    dialog.Shown+=(_,_)=>{dialog.Activate();user.Focus();};
    result.SetResult(dialog.ShowDialog()==DialogResult.OK);
   }catch(Exception ex){result.SetException(ex);}
  });
  thread.SetApartmentState(ApartmentState.STA);thread.Start();return result.Task;
 }
}

