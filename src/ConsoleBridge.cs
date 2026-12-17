using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using System.Drawing;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Collections.Generic;

internal static partial class IsaacLanLauncher{
 static void InstallConsole(string stage,int player){
    foreach(string folderName in new[]{"lan_commands","lan_inbox"}){
        bool inbox=folderName=="lan_inbox";
        string path=Path.Combine(stage,folderName);
        Directory.CreateDirectory(path);
        string name=inbox?"LAN Command Inbox":"LAN Command Status";
        File.WriteAllText(Path.Combine(path,"metadata.xml"),"<metadata><name>"+name+"</name><directory>"+folderName+"</directory><version>2.0</version></metadata>");
        string lua="LAN20Inbox=RegisterMod(\"LAN Command Inbox\",1)";
        if(!inbox)using(var reader=new StreamReader(typeof(IsaacLanLauncher).Assembly.GetManifestResourceStream("Commands.lua")))
            lua=reader.ReadToEnd().Replace("HOST_MODE",player==1?"true":"false").Replace("CONSOLE_MODE",consoleOn?"true":"false");
        File.WriteAllText(Path.Combine(path,"main.lua"),lua,Encoding.ASCII);
    }
 }
 sealed class Bridge{
    readonly string bus,local,inbox,token=Guid.NewGuid().ToString("N");
    readonly int player;
    volatile bool stopped;
    volatile string queued;
    Form dialog;
    string lastAsk="0",lastWrite="",lastState="",lastRequest="",message="";
    int ticks,unchanged;
    static string Read(string path){
        try{using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
            if(f.Length>512)return "";
            using(var r=new StreamReader(f,Encoding.ASCII))return r.ReadToEnd().Trim();
        }}catch(IOException){return "";}
    }
    static void Write(string path,string text){
        string temp=path+".new";
        File.WriteAllText(temp,text,Encoding.ASCII);
        if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
    }
    public Bridge(int n):this(n,GameDir){}
    Bridge(int n,string game){
        player=n;
        bus=Path.Combine(share==""?Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData):share,"IsaacLAN-Console20");
        local=Path.Combine(game,"data","lan_commands","save1.dat");
        inbox=Path.Combine(game,"data","lan_inbox","save1.dat");
    }
    public void Start(){
        var t=new Thread(Loop);t.IsBackground=true;t.Start();
    }
    public void Stop(){stopped=true;Ui(delegate{if(dialog!=null)dialog.Close();});}
    void Report(string s){
        if(message==s)return;
        message=s;Ui(delegate{if(!stopped)status.Text=s;});
    }
    void Prompt(){
        if(stopped)return;
        if(dialog!=null){dialog.Activate();return;}
        dialog=new Form{Text="IsaacLAN  •  Консоль P1",StartPosition=FormStartPosition.CenterScreen,ClientSize=new Size(500,194),FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,TopMost=true,BackColor=ink,ForeColor=paper,Font=Face(15)};
        var box=new TextBox{Left=18,Top=94,Width=462,Text="ping",Font=Face(18)};
        var help=new Label{Left=16,Top=12,Width=472,Height=78,Text="ping / god / restart / stage 3a / damage 2.5 1\ngive i 105 2   •   i предмет / k ключ / b бомба / m монета\ngive h_r 2 1   •   h_r красные / h_b синие / h_d чёрные (½)"};
        var send=new Button();ButtonLook(send,303,139,177,39,"Отправить",true);
        var hint=new Label{Left=16,Top=145,Width=280,Height=40,Text="h 1 = половина сердца"};
        dialog.Controls.AddRange(new Control[]{help,box,hint,send});
        dialog.AcceptButton=send;dialog.KeyPreview=true;
        dialog.KeyDown+=delegate(object sender,KeyEventArgs e){if(e.KeyCode==Keys.Escape)dialog.Close();};
        send.Click+=delegate{
            string s=Regex.Replace(box.Text.Trim().ToLowerInvariant(),@"\s+"," ");
            s=ParseCommand(s);
            if(!ValidCommand(s)){hint.Text="Проверь команду, число и игрока";return;}
            queued=s;dialog.Close();
        };
        dialog.FormClosed+=delegate{dialog=null;};
        dialog.Show(window);dialog.Activate();box.Focus();box.SelectAll();
    }
    static string ParseCommand(string s){
        if(s=="restart")return "restart 0 1";
        if(s=="ping")return "ping 0 1";
        var match=Regex.Match(s,@"^stage ([1-9]|1[0-3])([abcd]?)$");
        if(match.Success)return "stage"+match.Groups[2].Value+" "+match.Groups[1].Value+" 1";
        if(s=="god")return "god 0 1";
        match=Regex.Match(s,@"^damage ([0-9]{1,3})(?:[.,]([0-9]{1,2}))? ([1-4])$");
        if(match.Success)return "damage "+(int.Parse(match.Groups[1].Value)*100+int.Parse(match.Groups[2].Value.PadRight(2,'0')))+" "+match.Groups[3].Value;
        match=Regex.Match(s,@"^give ([ikbhm]|h_[rbd]) ([1-9][0-9]{0,2}) ([1-4])$");
        if(!match.Success)return "";
        string key=match.Groups[1].Value;
        string type=key=="h_r"?"heal":key=="h_b"?"soul":key=="h_d"?"black":new[]{"give","keys","bombs","heal","coins"}["ikbhm".IndexOf(match.Groups[1].Value)];
        return type+" "+match.Groups[2].Value+" "+match.Groups[3].Value;
    }
    static bool ValidCommand(string s){
        if(Regex.IsMatch(s,@"^stage(?: [1-9]| 1[0-3]|a [1-8]|a 1[01]|b [1-8]|[cd] [1-6]) 1$"))return true;
        return s=="god 0 1"||Regex.IsMatch(s,@"^damage [1-9][0-9]{0,4} [1-4]$")||s=="restart 0 1"||s=="ping 0 1"||Regex.IsMatch(s,@"^(coins|keys|bombs|heal|black|soul) [1-9][0-9]? [1-4]$")||
          (Regex.IsMatch(s,@"^give [1-9][0-9]{0,2} [1-4]$")&&int.Parse(s.Split(' ')[1])<=732);
    }
    string Peer(int i){return Path.Combine(bus,"p"+i+".txt");}
    string Request{get{return Path.Combine(bus,"command.txt");}}
    string[] Current(){
        string s=Read(local);
        if(!Regex.IsMatch(s,@"^-?\d+ \d{1,8} [1-4] \d+ (?:-|[a-f0-9]{32}) (?:-|[a-f0-9]{32}) \d+$"))return null;
        return s.Split(' ');
    }
    void Tick(){
        var a=Current();if(a==null)return;
        string state=string.Join(" ",a);
        if(player==1&&lastAsk!=a[3]){
            lastAsk=a[3];if(lastAsk!="0")Ui(Prompt);
        }
        if(state==lastState){if(++unchanged>15)return;}else unchanged=0;
        lastState=state;
        // The returning guest is still in the lobby and cannot acknowledge a game frame.
        if(player==1 && a[2]=="1" && queued=="restart 0 1"){
            queued=null;
            Directory.CreateDirectory(Path.GetDirectoryName(inbox));
            Write(inbox,"LOCAL "+Guid.NewGuid().ToString("N")+" "+a[0]+" "+(int.Parse(a[1])+30)+" 1 restart 0 1 "+a[6]);
            lastRequest="";
            Report("Перезапуск текущего этажа.");
            return;
        }
        Directory.CreateDirectory(bus);
        if(++ticks%3==1)Write(Peer(player),token+" "+state);
        string s=Read(Request);
        if(s!=lastWrite&&s.Length>0){
            string[] q=s.Split(' ');
            if(q.Length==12&&q[8+player-1]==token&&q[2]==a[0]&&ValidCommand(q[5]+" "+q[6]+" "+q[7])
               &&Regex.IsMatch(s,@"^(ARM|GO|CANCEL) [a-f0-9]{32} -?\d+ \d{1,8} [1-4] ")){
                Directory.CreateDirectory(Path.GetDirectoryName(inbox));
                Write(inbox,string.Join(" ",q,0,8)+" "+a[6]);
                lastWrite=s;
            }
        }
        if(player!=1)return;
        int n=int.Parse(a[2]),frame=int.Parse(a[1]);
        if(queued==null&&lastRequest=="")return;
        if(n<2){queued=null;lastRequest="";Report("Консоль LAN работает в общем забеге. В одиночке используй Ё.");return;}
        var ids=new string[]{"-","-","-","-"};
        int count=0;bool armed=true,done=true;
        var prev=lastRequest.Split(' ');
        for(int i=1;i<=4;i++){
            string[] p=Read(Peer(i)).Split(' ');
            int pf;
            if(p.Length!=8||p[1]!=a[0]||p[3]!=a[2]||!int.TryParse(p[2],out pf)||Math.Abs(pf-frame)>25||!Regex.IsMatch(p[0],"^[a-f0-9]{32}$"))continue;
            count++;ids[i-1]=p[0];
            if(prev.Length==12){
                armed&=p[5]==prev[1]&&prev[7+i]==p[0];done&=p[6]==prev[1]&&prev[7+i]==p[0];
            }
        }
        if(prev.Length==12){
            queued=null;
            int target=int.Parse(prev[3]);
            if(count==n&&done){Report("Все игроки подтвердили команду на кадре "+target);lastRequest="";return;}
            if(frame>target+90||prev[2]!=a[0]||frame+310<target){Report("Нет полного подтверждения. Проверьте состояние забега.");lastRequest="";return;}
            if(prev[0]=="ARM"){
                if(target-frame<32){Write(Request,"CANCEL"+lastRequest.Substring(3));lastRequest="";Report("Команда отменена. Не все готовы.");}
                else if(count==n&&armed){string go="GO"+lastRequest.Substring(3);Write(Request,go);lastRequest=go;}
            }
            return;
        }
        string cmd=queued;queued=null;
        if(count!=n||ids[0]!=token){Report("Нет связи со всеми участниками. Проверьте общую папку, моды и консоль у всех.");return;}
        if(int.Parse(cmd.Split(' ')[2])>n){Report("В забеге нет такого персонажа.");return;}
        string req="ARM "+Guid.NewGuid().ToString("N")+" "+a[0]+" "+(frame+105)+" "+n+" "+cmd+" "+string.Join(" ",ids);
        Write(Request,req);lastRequest=req;Report("Согласование команды "+cmd);
    }
#if QA
    public static void CheckBridge(){
      foreach(string test in new[]{"god","damage 2.5 1","damage 1,25 2","give h_r 2 1","give h_b 1 3","give h_d 3 2","restart","ping","give i 105 2","give k 1 1","give b 2 3","give h 4 4","give m 99 2","stage 3a","stage 11a","stage 13"})
          if(!ValidCommand(ParseCommand(test)))throw new Exception(test);
      foreach(string test in new[]{"coins 1 1","give 1 1","give i 999 2","stage 14","stage 1;","give k 0 1","god 1","damage 0 1","give h_b 100 1"})
          if(ValidCommand(ParseCommand(test)))throw new Exception(test);
      string dir=Path.Combine(Root,Guid.NewGuid().ToString("N"));
      share=dir;
      var h=new Bridge(1,Path.Combine(dir,"1"));var c=new Bridge(2,Path.Combine(dir,"2"));
      foreach(var p in new[]{h,c}){Directory.CreateDirectory(Path.GetDirectoryName(p.local));Write(p.local,"123 50 2 0 - - 1");}
      c.Tick();h.Tick();h.queued="ping 0 1";h.Tick();
      string id=Read(h.Request).Split(' ')[1];
      foreach(var p in new[]{h,c}){
        p.Tick();if(!Read(p.inbox).StartsWith("ARM "+id+" 123 155 "))throw new Exception("ARM");
        Write(p.local,"123 60 2 0 "+id+" - 1");
      }
      for(int i=0;i<6;i++){c.Tick();h.Tick();}
      foreach(var p in new[]{h,c}){
        if(!Read(p.inbox).StartsWith("GO "+id+" 123 155 "))throw new Exception("GO");
        Write(p.local,"123 155 2 0 - "+id+" 1");
      }
      for(int i=0;i<5;i++){c.Tick();h.Tick();}
      if(h.lastRequest!=""||!h.message.Contains("155"))throw new Exception("confirmation");
      h.queued="coins 1 1";h.Tick();
      Write(h.local,"123 240 2 0 - - 1");h.Tick();
      if(!Read(h.Request).StartsWith("CANCEL "))throw new Exception("cancel");
      share="";
    }
#endif
    void Loop(){
        while(!stopped){
            try{Tick();}
            catch(Exception e){Report("Консоль LAN • "+e.Message);Thread.Sleep(600);}
            Thread.Sleep(85);
        }
    }
 }
}


