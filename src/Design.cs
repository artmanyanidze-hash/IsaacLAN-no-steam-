using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
internal static partial class IsaacLanLauncher {
 static Color ink=Color.FromArgb(48,38,38), red=Color.FromArgb(164,43,48), paper=Color.FromArgb(248,237,209);
 static Font Face(float size){return new Font("Segoe UI",size,FontStyle.Bold,GraphicsUnit.Pixel);}
 static void Place(Control c,int x,int y,int w,int h){
    c.SetBounds(x,y,w,h); c.Font=Face(15); c.ForeColor=ink;
 }
 static void Caption(string t,int x,int y,int w,int size,Color color){
    var l=new Label{Text=t,BackColor=Color.Transparent,ForeColor=color,Font=Face(size),AutoSize=false};
    l.SetBounds(x,y,w,28);window.Controls.Add(l);
 }
 static void ButtonLook(Button b,int x,int y,int w,int h,string t,bool hot){
    Place(b,x,y,w,h);b.Text=t;b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderColor=ink;
    b.FlatAppearance.BorderSize=2;b.UseVisualStyleBackColor=false;
    b.BackColor=hot?red:Color.FromArgb(232,211,172);b.ForeColor=hot?Color.White:ink;
    b.FlatAppearance.MouseOverBackColor=hot?Color.FromArgb(198,53,56):Color.FromArgb(251,222,155);
 }
 static void StyleLauncher(Label title,Button browse,Button network){
    window.AutoScaleMode=AutoScaleMode.None;window.ClientSize=new Size(780,612);
    window.StartPosition=FormStartPosition.CenterScreen;
    window.BackColor=paper;
    Button ping=null;
    foreach(Control c in window.Controls){
        if(c is Label && c!=status)c.Visible=false;
        if(c is Button && c.Text=="Пинг")ping=(Button)c;
    }
    window.BackgroundImage=DrawPaper();
    playerBox.Visible=false;
    Caption("ТВОЙ ИГРОК",36,122,290,17,red);
    var slots=new Button[4];
    Action refresh=delegate{
        for(int i=0;i<4;i++){
            bool active=i==playerBox.SelectedIndex;
            slots[i].BackColor=active?ink:Color.FromArgb(240,222,188);
            slots[i].ForeColor=active?paper:ink;
            slots[i].FlatAppearance.MouseOverBackColor=active?ink:Color.FromArgb(253,215,146);
        }
    };
    for(int i=0;i<4;i++){
        int id=i;var b=slots[i]=new Button();
        ButtonLook(b,38+i*79,155,68,49,"P"+(i+1),false);b.Font=Face(21);
        b.AccessibleName="Игрок "+(i+1);
        b.Click+=delegate{playerBox.SelectedIndex=id;refresh();};
        window.Controls.Add(b);
    }
    playerBox.EnabledChanged+=delegate{foreach(var b in slots)b.Enabled=playerBox.Enabled;};
    refresh();
    sourceBox.Visible=browse.Visible=false;
    Caption("Ник в лобби",36,218,285,15,ink);
    nickname=new TextBox{MaxLength=24};
    Place(nickname,38,245,305,28);window.Controls.Add(nickname);
    Action loadNick=delegate{nickname.Text=ReadSetting("nick"+(playerBox.SelectedIndex+1)+".txt","IsaacLAN"+(playerBox.SelectedIndex+1));};
    loadNick();playerBox.SelectedIndexChanged+=delegate{loadNick();};
    Caption("IP хоста",36,284,165,15,ink);
    Place(address,38,312,202,30);ButtonLook(ping,249,308,94,34,"Пинг",false);
    Caption("Пустое поле — автопоиск по сети",36,344,330,14,ink);
    Caption("Задержка ввода",36,383,218,16,ink);Place(lag,262,380,81,30);
    ButtonLook(network,38,428,305,37,"Разрешить LAN в брандмауэре",false);
    Caption("НАСТРОЙКИ",409,122,198,17,red);
    Place(modsBox,411,155,325,27);modsBox.BackColor=Color.Transparent;modsBox.Text="Моды из папки mods";
    eidBox=Toggle("Описания предметов на русском",186,"eid",true);
    consoleBox=Toggle("Консоль   •   F10 LAN  /  Ё соло",217,"console",false);
    Caption("F6   Пауза     /     F8   Продолжить",411,248,330,14,ink);
    modsBox.CheckedChanged+=delegate{eidBox.Enabled=modsBox.Checked;};
    eidBox.Enabled=modsBox.Checked;
    Caption("ОБЩИЙ ПРОГРЕСС   /   СЛОТ 1",409,292,336,17,red);
    Place(folder,411,327,332,30);
    Caption("Путь к общей папке или пусто для игры локально",410,356,350,13,ink);
    ButtonLook(sync,411,384,332,37,"Синхронизировать прогресс",false);
    var restore=new Button();ButtonLook(restore,411,428,332,37,"Восстановить из копии",false);
    restore.Click+=delegate{ChooseBackup();};window.Controls.Add(restore);
    Place(status,37,506,394,102);status.BackColor=Color.Transparent;status.Font=Face(14);
    status.Text="У всех должны совпадать моды. Выберите разные номера игроков.\nOnline → Public Match\nГотовность в лобби — Tab.";
    ButtonLook(launch,449,510,293,66,"ИГРАТЬ   ▶",true);launch.Font=Face(24);
    launch.EnabledChanged+=delegate{nickname.Enabled=consoleBox.Enabled=restore.Enabled=folder.Enabled=address.Enabled=lag.Enabled=launch.Enabled;eidBox.Enabled=launch.Enabled&&modsBox.Checked;};
    window.AcceptButton=launch;
 }
 static Bitmap DrawPaper(){
    var bmp=new Bitmap(780,612);
    using(var g=Graphics.FromImage(bmp))
    using(var dark=new SolidBrush(ink))
    using(var cream=new SolidBrush(paper))
    using(var scarlet=new SolidBrush(Color.FromArgb(224,74,70)))
    using(var line=new Pen(Color.FromArgb(111,86,67),2))
    using(var chalk=new Pen(paper,3)){
        g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(paper);
        var rand=new Random(13);
        using(var speck=new SolidBrush(Color.FromArgb(19,111,71,35)))
        for(int i=0;i<20000;i++)g.FillRectangle(speck,rand.Next(780),rand.Next(612),rand.Next(1,4),1);
        g.FillRectangle(dark,0,0,780,93);
        for(int x=0;x<780;x+=9)g.FillPolygon(dark,new[]{new Point(x,92),new Point(x+10,92),new Point(x+4,rand.Next(95,102))});
        line.DashPattern=new float[]{4,4};g.DrawLine(line,378,126,378,464);g.DrawLine(line,34,485,744,485);
        using(var f=new Font("Arial Black",42,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var small=Face(15)){
            g.DrawString("ISAAC",f,cream,105,14);
            g.DrawString("LAN",f,scarlet,257,14);
            g.DrawString("саютинский гей эдишон",small,cream,114,65);
            g.DrawString("v"+Release.Label,Face(15),cream,535,36);
        }
        // Little skull with hand-drawn, asymmetric bat wings.
        g.TranslateTransform(59,46);g.RotateTransform(-9);
        for(int side=-1;side<=1;side+=2){
            g.FillPolygon(cream,new[]{new Point(side*16,-9),new Point(side*48,-23),new Point(side*39,-5),new Point(side*46,2),new Point(side*33,4),new Point(side*29,15),new Point(side*15,6)});
        }
        g.FillEllipse(dark,-28,-29,56,56);g.FillEllipse(cream,-24,-25,48,44);
        g.FillRectangle(cream,-13,10,26,17);
        g.FillEllipse(dark,-18,-9,14,17);g.FillEllipse(dark,4,-10,15,17);
        g.FillRectangle(dark,-6,19,3,9);g.FillRectangle(dark,4,19,3,9);
        g.ResetTransform();
        for(int i=0;i<4;i++){
            int x=377+i*38,y=34+(i%2)*3;
            g.FillPolygon(scarlet,new[]{new Point(x,y+5),new Point(x+6,y),new Point(x+13,y),new Point(x+16,y+5),new Point(x+21,y),new Point(x+28,y),new Point(x+32,y+6),new Point(x+32,y+13),new Point(x+16,y+29),new Point(x,y+13)});
            g.DrawLine(chalk,x+5,y+9,x+9,y+5);
        }
        g.FillEllipse(scarlet,630,9,130,130);
        using(var stream=typeof(IsaacLanLauncher).Assembly.GetManifestResourceStream("Noir.png"))
        using(var portrait=Image.FromStream(stream)){
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            using(var badge=new GraphicsPath()){
                badge.AddEllipse(630,9,130,130);
                var state=g.Save();
                g.SetClip(badge);
                g.DrawImage(portrait,626,10,150,147);
                g.Restore(state);
            }
        }
        g.FillRectangle(dark,453,515,293,66);
    }
    return bmp;
 }
}





