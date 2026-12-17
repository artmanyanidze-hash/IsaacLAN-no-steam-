using System;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
internal static partial class IsaacLanLauncher{
 static TextBox nickname;
 static CheckBox consoleBox,eidBox;
 static string nick="";
 static bool consoleOn=false,useEid=true;
 static CheckBox Toggle(string title,int y,string key,bool initial){
    var box=new CheckBox{Text=title,BackColor=Color.Transparent,Checked=ReadSetting(key+".txt",initial?"1":"0")=="1"};
    Place(box,411,y,333,27);window.Controls.Add(box);return box;
 }
 static void SaveExtra(){
    nick=nickname.Text.Trim();
    if(Encoding.UTF8.GetByteCount(nick)>48||nick.IndexOfAny("\r\n\t;#=[]\0".ToCharArray())>=0)
        throw new IOException("Недопустимый ник. До 24 букв, без ; # = [ ]");
    consoleOn=consoleBox.Checked;useEid=eidBox.Checked;
    File.WriteAllText(Path.Combine(Root,"nick"+(playerBox.SelectedIndex+1)+".txt"),nick);
    File.WriteAllText(Path.Combine(Root,"console.txt"),consoleOn?"1":"0");

    File.WriteAllText(Path.Combine(Root,"eid.txt"),useEid?"1":"0");
 }
 sealed class Intro:Form{
    readonly Stopwatch clock=new Stopwatch();
    readonly Timer tick=new Timer{Interval=16};
    readonly Image art;
    readonly Stream voiceStream=typeof(Intro).Assembly.GetManifestResourceStream("Intro.wav");
    System.Media.SoundPlayer voice;
    public Intro(){
        DoubleBuffered=true;FormBorderStyle=FormBorderStyle.None;BackColor=Color.Black;
        ClientSize=new Size(650,386);StartPosition=FormStartPosition.CenterParent;
        ShowInTaskbar=false;KeyPreview=true;
        using(var stream=typeof(IsaacLanLauncher).Assembly.GetManifestResourceStream("Noir.png"))
        using(var image=Image.FromStream(stream))art=new Bitmap(image);
        KeyDown+=delegate{Close();};MouseDown+=delegate{Close();};
        tick.Tick+=delegate{if(clock.ElapsedMilliseconds>=2450)Close();else Invalidate();};
        Shown+=delegate{
            clock.Start();tick.Start();
            try{
                if(voiceStream==null)return;
                voice=new System.Media.SoundPlayer(voiceStream);
                voice.Load();voice.Play();
            }catch(Exception e){Trace.WriteLine(e.Message);}
        };
        FormClosed+=delegate{if(voice!=null)voice.Stop();};
    }
    protected override void Dispose(bool disposing){if(disposing){tick.Dispose();art.Dispose();if(voice!=null)voice.Dispose();if(voiceStream!=null)voiceStream.Dispose();}base.Dispose(disposing);}
    static float Ramp(float x){x=Math.Max(0,Math.Min(1,x));return x*x*(3-2*x);}
    protected override void OnPaint(PaintEventArgs e){
        float t=clock.ElapsedMilliseconds;
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
        float r=104*Ramp((t-170)/440)+7*Ramp((t-550)/110)*(1-Ramp((t-660)/200));
        using(var brush=new SolidBrush(Color.FromArgb(224,62,58)))if(r>0)g.FillEllipse(brush,325-r,125-r,2*r,2*r);
        using(var path=new GraphicsPath()){
            path.AddEllipse(221,21,208,208);var state=g.Save();g.SetClip(path);
            g.DrawImage(art,214,21+15*(1-Ramp(t/500)),240,235);g.Restore(state);
        }
        using(var f=new Font("Arial Black",44,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var small=Face(17))
        using(var center=new StringFormat{Alignment=StringAlignment.Center})
        using(var white=new SolidBrush(Color.FromArgb((int)(255*Ramp((t-450)/360)),paper)))
        using(var accent=new SolidBrush(Color.FromArgb((int)(255*Ramp((t-840)/340)),Color.Salmon)))
        using(var shade=new SolidBrush(Color.FromArgb((int)(255*Math.Max(1-Ramp(t/270),Ramp((t-2010)/440))),Color.Black))){
            g.DrawString("ISAAC LAN  2.0",f,white,325,233+14*(1-Ramp((t-450)/360)),center);
            g.DrawString("саютинский гей эдишон",small,accent,325,303,center);
            g.DrawString("Пробел  •  пропустить",small,Brushes.DimGray,325,352,center);
            g.FillRectangle(shade,ClientRectangle);
        }
    }
 }
 static void ShowIntro(){using(var form=new Intro())form.ShowDialog(window);}
}

