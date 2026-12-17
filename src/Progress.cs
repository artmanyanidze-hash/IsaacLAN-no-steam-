using System;
using System.IO;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Drawing;
internal static partial class IsaacLanLauncher {
 static readonly string GameDir=Path.Combine(Root,"Game");
 static int Word(byte[] b,int at){
    if(at<0||at>b.Length-4)throw new InvalidDataException("Сейв обрезан.");
    return BitConverter.ToInt32(b,at);
 }
 // J374 stores half the byte length for the bestiary and its four tables.
 static Dictionary<int,int>[] ReadBeasts(byte[] b,int p){
    var maps=new Dictionary<int,int>[5];
    if(Word(b,p)!=11||Word(b,p+8)!=4||Word(b,p+4)!=(b.Length-p-52)/2)
        throw new InvalidDataException("Неизвестный формат бестиария J374.");
    p+=12;
    for(int k=0;k<4;k++){
        int id=Word(b,p),len=Word(b,p+4);p+=8;
        if(id<1||id>4||maps[id]!=null||len<0||len%4!=0||len>(b.Length-p-8)/2)
            throw new InvalidDataException("Ошибка раздела бестиария.");
        var map=maps[id]=new Dictionary<int,int>();
        for(int i=0;i<len/4;i++,p+=8)map.Add(Word(b,p),Word(b,p+4));
    }
    if(p!=b.Length-8)throw new InvalidDataException("Неверная длина бестиария.");
    return maps;
 }
 static byte[] MergeBeasts(byte[] a,int p,Dictionary<int,int>[] dst,Dictionary<int,int>[] src){
    bool changed=false;
    for(int i=1;i<=4;i++)foreach(var pair in src[i]){
        int old;
        if(!dst[i].TryGetValue(pair.Key,out old)||old<pair.Value){dst[i][pair.Key]=pair.Value;changed=true;}
    }
    if(!changed)return a;
    using(var ms=new MemoryStream())using(var w=new BinaryWriter(ms)){
        w.Write(a,0,p+12);
        foreach(int i in new[]{4,2,3,1}){
            w.Write(i);w.Write(dst[i].Count*4);
            foreach(var pair in new SortedDictionary<int,int>(dst[i])){w.Write(pair.Key);w.Write(pair.Value);}
        }
        w.Write(a,a.Length-8,8);
        var b=ms.ToArray();Put(b,p+4,(b.Length-p-52)/2);ReadBeasts(b,p);return b;
    }
 }
 static string Slot(int n){return Path.Combine(PeerRoot(n),"profile","Documents","My Games","Binding of Isaac Repentance+","persistentgamedata1.dat");}
 static string Store(int n){return Path.Combine(PeerRoot(n),"Backups");}
 static void Snapshot(int n,string reason){
    if(!File.Exists(Slot(n)))return;
    byte[] b=Combine(File.ReadAllBytes(Slot(n)),null);
    string dir=Store(n);Directory.CreateDirectory(dir);
    var list=new DirectoryInfo(dir).GetFiles("*.dat");
    Array.Sort(list,(x,y)=>string.CompareOrdinal(y.Name,x.Name));
    if(list.Length>0&&Equal(File.ReadAllBytes(list[0].FullName),b))return;
    string file=Path.Combine(dir,DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fffffff")+"_"+reason+".dat");
    using(var f=new FileStream(file,FileMode.CreateNew,FileAccess.Write)){f.Write(b,0,b.Length);f.Flush(true);}
    for(int i=29;i<list.Length;i++)if(System.Text.RegularExpressions.Regex.IsMatch(list[i].Name,@"^\d{4}-\d\d-\d\d_\d\d-\d\d-\d\d-\d{7}_(start|end|sync|restore)\.dat$"))list[i].Delete();
 }
 static void Restore(int n,string file){
    EnsureClosed(GameDir);
    byte[] b=Combine(File.ReadAllBytes(file),null);
    string target=Slot(n);
    if(File.Exists(target)){
        byte[] current=File.ReadAllBytes(target);
        try{Snapshot(n,"restore");}
        catch(InvalidDataException){File.Copy(target,target+"."+Guid.NewGuid().ToString("N")+".damaged");}
        Commit(target,current,b);
    }else{
        Directory.CreateDirectory(Path.GetDirectoryName(target));
        File.Copy(file,target,false);
    }
    File.WriteAllText(Path.Combine(Root,"shared-folder.txt"),"");
    share="";
 }
 static void ChooseBackup(){
    if(!launch.Enabled)return;
    int n=playerBox.SelectedIndex+1;
    try{
        if(!Directory.Exists(Store(n))||Directory.GetFiles(Store(n),"*.dat").Length==0){status.Text="Для P"+n+" ещё нет копий. Они создаются при запуске и изменении прогресса.";return;}
        using(var dlg=new OpenFileDialog{InitialDirectory=Store(n),Title="P"+n+"   •   Восстановление слота 1",Filter="Резервные копии|*.dat"}){
            if(dlg.ShowDialog(window)!=DialogResult.OK)return;
            if(MessageBox.Show(window,"Заменить слот 1 игрока P"+n+" этой копией? Текущий сейв сохраним. Общую папку отключим, чтобы синхронизация не вернула открытия.","Восстановление",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
            Restore(n,dlg.FileName);folder.Clear();status.Text="Слот 1 восстановлен. Для синхронизации снова укажи общую папку.";
        }
    }catch(Exception e){status.Text=e.Message;}
 }
}

