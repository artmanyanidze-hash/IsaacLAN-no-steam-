using System;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Windows.Forms;
using System.Threading;
internal static partial class IsaacLanLauncher {
    static void WriteReturnMod(string stage,int player) {
        if(player>2)return;
        string dir=Path.Combine(stage,"isaaclan_return16");
        Directory.CreateDirectory(dir);
        using(var reader=new StreamReader(typeof(IsaacLanLauncher).Assembly.GetManifestResourceStream("Reconnect.lua"))){
            File.WriteAllText(Path.Combine(dir,"main.lua"),reader.ReadToEnd().Replace("HOST_MODE",player==1?"true":"false"),new UTF8Encoding(false));
        }
        File.WriteAllText(Path.Combine(dir,"metadata.xml"),"<metadata><name>IsaacLAN Return</name><directory>isaaclan_return16</directory><id>0</id><version>1.6</version></metadata>");
    }
    static void WatchGame(int player,bool experimental,string before){
        string peer=PeerRoot(player);
        string log=Path.Combine(peer,"profile","Documents","My Games","Binding of Isaac Repentance+","log.txt");
        while(true){
            int pid=int.Parse(File.ReadAllText(Path.Combine(peer,"process-id.txt")).Trim());
            Ui(delegate {status.Text=(!experimental || player>2 ? "Игра запущена." : player==1?"P1 · F6 — пауза, F8 — продолжить без P2.":"P2 · При вылете оставь лаунчер открытым.")+"\n"+before;});

            try {
                using(var child=Process.GetProcessById(pid)){
                    string exe=Path.Combine(GameDir,"isaac-ng.exe");
                    if(!string.Equals(child.MainModule.FileName,exe,StringComparison.OrdinalIgnoreCase))
                        throw new IOException("Проверь, что игра запущена из этого лаунчера.");
                    var bridge=experimental && consoleOn ? new Bridge(player) : null;
                    if(bridge!=null)bridge.Start();
                    try{child.WaitForExit();}finally{if(bridge!=null)bridge.Stop();}

                }
            }catch(ArgumentException){}
            Snapshot(player,"end");
            string after=AutoMerge(player);
            string details="";
            try {
                if(File.Exists(log)){
                    string archive=Path.Combine(peer,"Sessions");
                    Directory.CreateDirectory(archive);
                    File.Copy(log,Path.Combine(archive,DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+pid+".txt"),true);
                    details=File.ReadAllText(log);
                }
            }catch(IOException){}
            if(!experimental || player!=2 || details.Contains("Isaac has shut down successfully")){
                Ui(delegate{status.Text="Игра закрыта. "+after;});
                return;
            }
            bool retry=false;
            if(window.IsDisposed || !window.IsHandleCreated)return;
            window.Invoke((MethodInvoker)delegate{
                retry=MessageBox.Show(window,"Окно P2 закрылось. Запустить тот же профиль снова?\nЗатем выбери Online → Public Match и прежнее лобби.\nВосстановление персонажа зависит от игры.","IsaacLAN 2.0 · Возврат P2",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes;
            });
            if(!retry)return;
            CheckNotRunning(GameDir);
            Launch(player,experimental);
            before="Повторный вход через Online → Public Match.";
        }
    }
}





