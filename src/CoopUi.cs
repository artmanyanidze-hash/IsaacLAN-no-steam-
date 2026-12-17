using System;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Windows.Forms;
using System.Threading;
internal static partial class IsaacLanLauncher {
    static string host="", delay="1", share="";
    static TextBox address, folder;
    static NumericUpDown lag;
    static Button sync;
    static string ReadSetting(string file,string fallback) {
        string p=Path.Combine(Root,file);
        return File.Exists(p)?File.ReadAllText(p).Trim():fallback;
    }
    static void SetupCoop(){
        address=new TextBox{Left=80,Top=207,Width=135,Text=ReadSetting("host.txt","")};
        var test=new Button{Left=223,Top=204,Width=100,Height=27,Text="Пинг"};
        lag=new NumericUpDown{Left=540,Top=207,Width=60,Minimum=1,Maximum=5};
        int n;
        if(int.TryParse(ReadSetting("delay.txt","1"),out n)&&n>=1&&n<=5) lag.Value=n;
        modsBox.Checked=ReadSetting("treasure.txt","1")=="1";
        folder=new TextBox{Left=18,Top=410,Width=395,Text=ReadSetting("shared-folder.txt","")};
        sync=new Button{Left=420,Top=407,Width=180,Height=28,Text="Объединить открытия"};
        window.Controls.AddRange(new Control[]{address,test,lag,folder,sync,
            new Label{Left=18,Top=210,Width=62,Text="IP хоста"},
            new Label{Left=340,Top=210,Width=195,Text="Задержка ввода (1–5)"},
            new Label{Left=18,Top=386,Width=580,Text=@"Общая папка кампании, необязательно (например \\192.168.1.1\Isaac)"},
            new Label{Left=18,Top=442,Width=580,Height=38,Text="После выхода из игры нажмите «Объединить открытия» у каждого игрока.\nПустой IP включает автоматический поиск. Слот 1, от 2 до 4 участников."}});
        test.Click+=delegate{
            IPAddress ip;
            if(!Valid(address.Text.Trim(),out ip)){status.Text="Укажи IPv4 хоста.";return;}
            test.Enabled=false;
            ThreadPool.QueueUserWorkItem(delegate{
                string result;
                try{using(var ping=new Ping()){var r=ping.Send(ip,1200);result=r.Status==IPStatus.Success?"Ответ от "+ip+" за "+r.RoundtripTime+" мс":"Нет ответа на пинг. Проверь сеть или блокировку ICMP.";}}
                catch(Exception e){result=e.Message;}
                Ui(delegate{test.Enabled=true;status.Text=result;});
            });
        };
        sync.Click+=delegate{
            if(!launch.Enabled || !SaveSettings())return;
            if(share==""){status.Text="Укажи существующую общую папку кампании.";return;}
            int player=playerBox.SelectedIndex+1;
            launch.Enabled=sync.Enabled=false;
            ThreadPool.QueueUserWorkItem(delegate{
                string result;
                try{Merge(player);result="Прогресс слота 1 обновлён для P"+player+".";}
                catch(Exception e){result=e.Message;}
                Ui(delegate{status.Text=result;launch.Enabled=sync.Enabled=true;});
            });
        };
    }
    static bool Valid(string s,out IPAddress ip){
        return IPAddress.TryParse(s,out ip)&&ip.AddressFamily==System.Net.Sockets.AddressFamily.InterNetwork
            &&ip.ToString()==s&&ip.GetAddressBytes()[0]>0&&ip.GetAddressBytes()[0]<224&&!IPAddress.IsLoopback(ip);
    }
    static bool SaveSettings(){
        try{
            IPAddress ip;
            SaveExtra();
            host=address.Text.Trim();delay=lag.Value.ToString();share=folder.Text.Trim();
            if(host!=""&&!Valid(host,out ip))throw new IOException("Нужен IPv4 хоста или пустое поле.");
            if(share!=""&&!Path.IsPathRooted(share))throw new IOException("Нужен полный путь к общей папке.");
            File.WriteAllText(Path.Combine(Root,"host.txt"),host);
            File.WriteAllText(Path.Combine(Root,"delay.txt"),delay);
            File.WriteAllText(Path.Combine(Root,"shared-folder.txt"),share);
            File.WriteAllText(Path.Combine(Root,"treasure.txt"),modsBox.Checked?"1":"0");
            return true;
        }catch(Exception e){status.Text=e.Message;return false;}
    }
    static string AutoMerge(int player){
        if(share.Length==0)return "";
        try {
            Merge(player);
            return "Слот 1 · Прогресс объединён.";
        } catch(Exception e) {
            return "Играем локально. Синхронизация отложена. " + e.Message;
        }
    }
    static FileStream LockCampaign(string path){
        for(int i=0;;i++){
            try{return new FileStream(path,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);}
            catch(IOException){if(i>=25)throw; Thread.Sleep(100);}
        }
    }
    static void Merge(int player){
        string peer=PeerRoot(player);
        EnsureClosed(GameDir);
        string local=Path.Combine(peer,"profile","Documents","My Games","Binding of Isaac Repentance+","persistentgamedata1.dat");
        if(!File.Exists(local))throw new IOException("Сначала создай слот 1 без общей папки.");
        if(!Directory.Exists(share))throw new IOException("Общая папка недоступна. Проверь путь или очисти поле.");
        string common=Path.Combine(share,"Isaac-J374-unlocks.dat");
        using(var mutex=LockCampaign(common+".lock")){
            EnsureClosed(GameDir);
            byte[] mine=File.ReadAllBytes(local);
            byte[] old;
            try { old=File.ReadAllBytes(common); }
            catch(FileNotFoundException){old=null;}
            byte[] merged=Combine(mine,old);
            if(!Equal(mine,merged)) Snapshot(player,"sync");
            if(old==null){
                string temp=common+"."+Guid.NewGuid().ToString("N");
                try{File.WriteAllBytes(temp,merged);File.Move(temp,common);}
                finally{if(File.Exists(temp))File.Delete(temp);}
            }else Commit(common,old,Combine(old,mine));
            EnsureClosed(GameDir);
            Commit(local,mine,merged);
        }
    }
}
