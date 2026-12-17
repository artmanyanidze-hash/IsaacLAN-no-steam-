using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Text.RegularExpressions;
using System.Windows.Forms;

internal static partial class IsaacLanLauncher
{
    private const string GameHash = "fef87fc813ac4a6938bf61995af63226acebdebc2d5116f2b114ee3645275a87";
    private const string NetworkHash = "e7c7bb6b40083d98f8097c9e5f3d4c37be82eda28864ba24d79d9b41d2af1b22";
    private static readonly string Root = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
    private static readonly string Payload = Path.Combine(Root, "runtime");
    private static Form window;
    private static TextBox sourceBox;
    private static Label status;
    private static Button launch;
    private static ComboBox playerBox;
    private static CheckBox modsBox;

    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            if (args.Length == 1 && (args[0] == "--firewall" || args[0] == "--remove-firewall"))
            {
                ConfigureFirewall(args[0] == "--remove-firewall");
                return 0;
            }
            if (args.Length == 1 && args[0] == "--verify")
            {
                ValidateRuntime();
                Console.WriteLine("Runtime integrity PASS");
                return 0;
            }
            if (args.Length == 3 && (args[0] == "--prepare" || args[0] == "--prepare-mods"))
            {
                int player = int.Parse(args[2]);
                Prepare(args[1], player, args[0] == "--prepare-mods");
                return 0;
            }
#if QA
            if(args.Length==1 && args[0]=="--qa"){RunChecks();return 0;}
#endif
            Application.EnableVisualStyles();
            using(var guard=new FileStream(Path.Combine(Root,".session"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
            window = new Form { Text = "IsaacLAN v" + Release.Label + " — Repentance+ 1.9.7.15 J374", ClientSize = new Size(620, 510), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false };
            var title = new Label { Left = 18, Top = 18, Width = 580, Height = 40, Text = "Отдельная LAN-копия игры. Steam и интернет для запуска не нужны.\nНа двух компьютерах выбери разные номера игроков." };
            sourceBox = new TextBox { Left = 18, Top = 78, Width = 480 };
            string remembered = Path.Combine(Root, "source-path.txt");
            string bundled = Path.Combine(Root, "Game");
            if (File.Exists(Path.Combine(bundled, "isaac-ng.exe"))) sourceBox.Text = bundled;
            else if (File.Exists(remembered)) sourceBox.Text = File.ReadAllText(remembered).Trim();
            var browse = new Button { Left = 506, Top = 76, Width = 95, Text = "Папка игры" };
            browse.Click += delegate { using (var dialog = new FolderBrowserDialog { Description = "Выбери папку с isaac-ng.exe" }) { if (dialog.ShowDialog() == DialogResult.OK) sourceBox.Text = dialog.SelectedPath; } };
            playerBox = new ComboBox { Left = 18, Top = 120, Width = 300, DropDownStyle = ComboBoxStyle.DropDownList };
            for(int i=1;i<=4;i++) playerBox.Items.Add("Игрок "+i);
            int last;
            playerBox.SelectedIndex = int.TryParse(ReadSetting("player.txt","1"),out last) && last>=1 && last<=4 ? last-1 : 0;
            launch = new Button { Left = 335, Top = 118, Width = 266, Height = 32, Text = "Подготовить копию и запустить" };
            launch.Click += delegate { StartFromWindow(); };
            modsBox = new CheckBox { Left = 18, Top = 160, Width = 580, Height = 40, Text = "Личные предметы в сокровищнице (эксперимент, включить у всех)" };
            window.Controls.Add(modsBox);
            SetupCoop();
            status = new Label { Left = 18, Top = 247, Width = 580, Height = 80, Text = "Первый запуск копирует файлы игры (нужно около 1,6 ГБ).\nВ игре: Online → Public Match. Хост выбирает число мест.\nВыбор персонажа → Tab у всех игроков.\nСохранения LAN-копии находятся в Data\\PlayerN\\profile." };
            var network = new Button { Left = 18, Top = 335, Width = 260, Height = 26, Text = "Разрешить Ethernet в брандмауэре" };
            network.Click += delegate
            {
                try { Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--firewall") { UseShellExecute = true, Verb = "runas", WorkingDirectory = Root }); }
                catch (Exception ex) { MessageBox.Show(ex.Message, "Сетевое правило"); }
            };
            window.Controls.Add(network);
            window.Controls.AddRange(new Control[] { title, sourceBox, browse, playerBox, launch, status });
            StyleLauncher(title,browse,network);
            window.FormClosing+=delegate(object sender,FormClosingEventArgs e){
                if(!launch.Enabled && e.CloseReason==CloseReason.UserClosing){
                    e.Cancel=true;status.Text="Дождись завершения игры и синхронизации. Лаунчер можно свернуть.";
                }
            };
#if PREVIEW
            window.Show();
            Application.DoEvents();
            using(var bmp=new Bitmap(window.Width,window.Height)){window.DrawToBitmap(bmp,new Rectangle(0,0,window.Width,window.Height));bmp.Save(@"launcher.png");}
            window.Close();
#else
            Application.Run(window);
#endif
            }
            return 0;
        }
        catch (Exception ex)
        {
            File.AppendAllText(Path.Combine(Root, "launcher-errors.log"), DateTime.Now.ToString("s") + " " + ex + Environment.NewLine);
            if (args.Length == 0 || args[0] == "--firewall" || args[0] == "--remove-firewall") MessageBox.Show(ex.Message, "Isaac LAN", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }

    private static void StartFromWindow()
    {
        string source = sourceBox.Text.Trim();
        int player = playerBox.SelectedIndex + 1;
        bool experimental = modsBox.Checked;
        if (!SaveSettings()) return;
        launch.Enabled = false;
        playerBox.Enabled = false;
        sourceBox.Enabled = false;
        modsBox.Enabled = false;
        status.Text = "Проверяю игру и сохраняю копию прогресса…";
        ShowIntro();
        var thread = new Thread(delegate()
        {
            try
            {
                Prepare(source, player, experimental);
                Snapshot(player,"start");
                string before=AutoMerge(player);
                
                File.WriteAllText(Path.Combine(Root, "player.txt"), player.ToString());
                Launch(player, experimental);
                WatchGame(player,experimental,before);
            }
            catch (Exception ex)
            {
                File.AppendAllText(Path.Combine(Root, "launcher-errors.log"), DateTime.Now.ToString("s") + " " + ex + Environment.NewLine);
                Ui(delegate { status.Text = ex.Message; });
            }
            finally { Ui(delegate { launch.Enabled = true; playerBox.Enabled = true; sourceBox.Enabled = true; modsBox.Enabled = true; }); }
        });
        thread.IsBackground = true;
        thread.Start();
    }

    private static void Ui(MethodInvoker action)
    {
        if (window != null && !window.IsDisposed && window.IsHandleCreated) window.BeginInvoke(action);
    }

    private static string Hash(string path)
    {
        using (var stream = File.OpenRead(path))
        using (var hash = SHA256.Create())
            return BitConverter.ToString(hash.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
    }

    private static void ConfigureFirewall(bool remove)
    {
        string tag;
        using (var hash = SHA256.Create()) tag = BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(Root.ToLowerInvariant()))).Replace("-", "").Substring(0, 10);
        int found = 0;
        foreach (int player in new[] { 1 })
        {
            string executable = Path.Combine(GameDir, "isaac-ng.exe");
            string name = "IsaacLAN J374 " + tag + " Player" + player;
            if (!remove && !File.Exists(executable)) continue;
            string arguments = remove
                ? "advfirewall firewall delete rule name=\"" + name + "\""
                : "advfirewall firewall add rule name=\"" + name + "\" dir=in action=allow protocol=UDP program=\"" + executable + "\" remoteip=LocalSubnet profile=any enable=yes";
            using (var command = Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "netsh.exe"), arguments) { UseShellExecute = false, CreateNoWindow = true }))
            {
                command.WaitForExit();
                if (command.ExitCode != 0) throw new IOException("Не удалось изменить правило брандмауэра. Нужны права администратора.");
            }
            found++;
        }
        if (found == 0) throw new IOException("Сначала подготовь копию игры кнопкой запуска.");
        MessageBox.Show(remove ? "Правила удалены." : "Разрешён только входящий UDP этой LAN-копии из сети LocalSubnet.", "Isaac LAN");
    }

    private static void ValidateRuntime()
    {
        if (Hash(Path.Combine(Payload, "steam_api.dll")) != NetworkHash) throw new IOException("Повреждён сетевой модуль runtime\\steam_api.dll");
        foreach (string name in new[] { "winmm.dll", "LabLaunch.exe" })
        {
            string path = Path.Combine(Payload, name);
            if (!File.Exists(path) || !File.Exists(path + ".sha256") || Hash(path) != File.ReadAllText(path + ".sha256").Trim())
                throw new IOException("Повреждён файл runtime\\" + name);
        }
    }

    private static string PeerRoot(int player)
    {
        if (player < 1 || player > 4) throw new ArgumentException("Номер игрока должен быть от 1 до 4");
        return Path.Combine(Root, "Data", "Player" + player);
    }

    private static void CheckNotRunning(string game)
    {
        foreach (var process in Process.GetProcessesByName("isaac-ng"))
        {
            try
            {
                if (string.Equals(process.MainModule.FileName, Path.Combine(game, "isaac-ng.exe"), StringComparison.OrdinalIgnoreCase))
                    throw new IOException("Это тестовое окно уже запущено. Сначала выйди из него.");
            }
            catch (System.ComponentModel.Win32Exception) { }
            catch (InvalidOperationException) { }
            finally { process.Dispose(); }
        }
    }

    private static void SetOption(string path, string key, string value)
    {
        string text = File.ReadAllText(path);
        string pattern = "(?m)^" + Regex.Escape(key) + "=[^\\r\\n]*";
        if (Regex.IsMatch(text, pattern)) text = Regex.Replace(text, pattern, key + "=" + value);
        else text = text.TrimEnd() + "\r\n" + key + "=" + value + "\r\n";
        File.WriteAllText(path, text, Encoding.ASCII);
    }

    private static void Prepare(string source, int player, bool experimental = false)
    {
        ValidateRuntime();
        source = Path.GetFullPath(source).TrimEnd(Path.DirectorySeparatorChar);
        string peer = PeerRoot(player);
        string game = GameDir;
        if (Root.StartsWith(source + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || string.Equals(Root, source, StringComparison.OrdinalIgnoreCase))
            throw new IOException("Перенеси папку этого лаунчера за пределы папки исходной игры.");
        if (Hash(Path.Combine(source, "isaac-ng.exe")) != GameHash)
            throw new IOException("Нужна именно твоя проверенная сборка 1.9.7.15 J374. У выбранного exe другая контрольная сумма.");
        EnsureClosed(game);
        Directory.CreateDirectory(peer); File.WriteAllText(Path.Combine(peer,".isaac-lan-lab"),"IsaacLAN 2.0");
        if(!string.Equals(source,GameDir,StringComparison.OrdinalIgnoreCase) || (File.GetAttributes(game)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("Используй Game из комплекта 2.0.");
        File.Copy(Path.Combine(Payload, "steam_api.dll"), Path.Combine(game, "steam_api.dll"), true);
        File.Copy(Path.Combine(Payload, "winmm.dll"), Path.Combine(game, "winmm.dll"), true);
        if (experimental)
        {
            string module = Path.Combine(Payload, "winmm-mods.dll");
            if (Hash(module) != File.ReadAllText(module + ".sha256").Trim()) throw new IOException("Повреждён модуль экспериментальных модов");
            File.Copy(module, Path.Combine(game, "winmm.dll"), true);
            string library = Path.Combine(Root,"mods");
            Directory.CreateDirectory(library);
            string active = Path.Combine(game,"mods");
            string stage = Path.Combine(peer,"mods-new-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(stage);
            foreach(string dir in Directory.GetDirectories(library)) {
                if(!useEid && Path.GetFileName(dir)=="external item descriptions") continue;
                if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0 || File.Exists(Path.Combine(dir,"disable.it"))) continue;
                if(!File.Exists(Path.Combine(dir,"main.lua")) && !File.Exists(Path.Combine(dir,"metadata.xml")) && !Directory.Exists(Path.Combine(dir,"content")) && !Directory.Exists(Path.Combine(dir,"resources"))) continue;
                CopyTree(dir,Path.Combine(stage,Path.GetFileName(dir)),false);
            }
            WriteReturnMod(stage,player);
            InstallConsole(stage,player);
            File.WriteAllText(Path.Combine(stage,".managed20"),"2");
            if(Directory.Exists(active) && (File.GetAttributes(active)&FileAttributes.ReparsePoint)!=0)
                throw new IOException("Проверь папку mods профиля");
            if(Directory.Exists(active) && SameMods(stage,active)) {
                Directory.Delete(stage,true);
            } else {
                string previous=Path.Combine(peer,"mods-old-"+Guid.NewGuid().ToString("N"));
                if(Directory.Exists(active)) Directory.Move(active,previous);
                try { Directory.Move(stage,active); }
                catch { if(Directory.Exists(previous)) Directory.Move(previous,active); throw; }
                if(Directory.Exists(previous) && File.Exists(Path.Combine(previous,".managed20"))) Directory.Delete(previous,true);
            }
        }
        string config = "account_id=" + (1000 + player) + "\r\npersona_name=" + (nick.Length==0?"IsaacLAN"+player:nick) + "\r\napp_id=250900\r\nlog_level=info\r\nlog_file=steamemu.log\r\nsave_path=./lan_saves/P" + player + "\r\n[dlc]\r\n401920=Afterbirth\r\n570660=Afterbirth+\r\n1426300=Repentance\r\n3353470=Repentance+\r\n[net]\r\nlisten_port=0\r\ndiscovery_port=47854\r\n" + (host.Length==0 ? "" : "discovery_address="+host+"\r\n");
        File.WriteAllText(Path.Combine(game, "steamemu.ini"), config, new UTF8Encoding(false));
        string profile = Path.Combine(peer, "profile", "Documents", "My Games", "Binding of Isaac Repentance+");
        Directory.CreateDirectory(profile);
        string slot = Path.Combine(profile,"persistentgamedata1.dat");
        if (!File.Exists(slot) && !File.Exists(Path.Combine(profile,"persistentgamedata2.dat"))
            && !File.Exists(Path.Combine(profile,"persistentgamedata3.dat"))
            && !File.Exists(Path.Combine(peer,".starter-installed")))
        {
            using (var stream = typeof(IsaacLanLauncher).Assembly.GetManifestResourceStream("Starter.dat"))
            using (var buffer = new MemoryStream())
            {
                if (stream == null) throw new IOException("Missing LAN starter save");
                stream.CopyTo(buffer);
                byte[] bytes = Combine(buffer.ToArray(),null);
                string temp = slot+"."+Guid.NewGuid().ToString("N")+".tmp";
                try { File.WriteAllBytes(temp,bytes); File.Move(temp,slot); }
                finally { if(File.Exists(temp)) File.Delete(temp); }
            }
        }
        File.WriteAllText(Path.Combine(peer,".starter-installed"),"1");
        if (!File.Exists(Path.Combine(profile, "options.ini")))
        {
            File.WriteAllText(Path.Combine(profile, "options.ini"), "[Options]\r\nSteamCloud=0\r\nEnableMods=0\r\nEnableDebugConsole=0\r\nFullscreen=0\r\nWindowWidth=960\r\nWindowHeight=540\r\nPauseOnFocusLost=0\r\nAcceptedPublicBeta_v1.9.7.15=1\r\nAcceptedDataCollectionDisclaimer=0\r\n", Encoding.ASCII);
        }
        SetOption(Path.Combine(profile, "options.ini"), "EnableMods", experimental ? "1" : "0");
        SetOption(Path.Combine(profile, "options.ini"), "SteamCloud", "0");
        SetOption(Path.Combine(profile, "options.ini"), "EnableDebugConsole", consoleOn?"1":"0");
        SetOption(Path.Combine(profile, "options.ini"), "OnlineInputDelay", delay);
    }

    private static bool SameMods(string a,string b) {
        string[] files=Directory.GetFiles(a),dirs=Directory.GetDirectories(a);
        if(files.Length!=Directory.GetFiles(b).Length || dirs.Length!=Directory.GetDirectories(b).Length) return false;
        foreach(string f in files) {
            string target=Path.Combine(b,Path.GetFileName(f));
            if(!File.Exists(target) || Hash(f)!=Hash(target)) return false;
        }
        foreach(string d in dirs) {
            string target=Path.Combine(b,Path.GetFileName(d));
            if(!Directory.Exists(target) || (File.GetAttributes(target)&FileAttributes.ReparsePoint)!=0 || !SameMods(d,target)) return false;
        }
        return true;
    }
    private static void CopyTree(string source, string destination, bool top)
    {
        Directory.CreateDirectory(destination);
        foreach (string file in Directory.GetFiles(source))
        {
            string name = Path.GetFileName(file);
            if (name.StartsWith("steamemu.log", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".rne", StringComparison.OrdinalIgnoreCase)) continue;
            File.Copy(file, Path.Combine(destination, name), true);
        }
        foreach (string dir in Directory.GetDirectories(source))
        {
            string name = Path.GetFileName(dir);
            if ((File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0) continue;
            if (top && (name.Equals("mods", StringComparison.OrdinalIgnoreCase) || name.Equals("lan_saves", StringComparison.OrdinalIgnoreCase) || name.StartsWith("."))) continue;
            CopyTree(dir, Path.Combine(destination, name), false);
        }
    }

    private static void Launch(int player, bool experimental = false)
    {
        string peer = PeerRoot(player);
        string game = GameDir;
        CheckNotRunning(game);
        var info = new ProcessStartInfo(Path.Combine(Payload, "LabLaunch.exe"), "\"" + game + "\" \"" + Path.Combine(peer, "profile") + "\" --networktest");
        info.WorkingDirectory = peer;
        info.UseShellExecute = false;
        info.CreateNoWindow = true;
        if(experimental && consoleOn)foreach(string module in new[]{"lan_inbox","lan_commands"}){
            string dir=Path.Combine(game,"data",module);
            if(Directory.Exists(dir))foreach(int i in new[]{1,2,3}){
                string file=Path.Combine(dir,"save"+i+".dat");
                if(File.Exists(file)) File.WriteAllText(file,"off");
            }
        }
        info.EnvironmentVariables["ISAAC_LAN_EXPERIMENTAL_MODS"] = experimental ? "1" : "0";
        using (var helper = Process.Start(info))
        {
            helper.WaitForExit();
            if (helper.ExitCode != 0) throw new IOException("Игра не запущена. Проверь launcher-errors.log и Data\\Player" + player + "\\process-output.log");
        }
    }
}

















