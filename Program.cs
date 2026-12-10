using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Net.Http;
using System.Text;

namespace ZapretGUI;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}

sealed class MainForm : Form
{
    readonly Color bg = Color.FromArgb(13, 15, 20), panel = Color.FromArgb(20, 23, 30), panel2 = Color.FromArgb(25, 29, 38), muted = Color.FromArgb(137, 145, 161), accent = Color.FromArgb(111, 104, 246);
    readonly ListBox strategies = new();
    readonly TextBox search = new();
    readonly RichTextBox log = new();
    Label selectedLabel = new(), statusLabel = new(), countLabel = new();
    readonly Label[] checkValues = new Label[4];
    readonly string[] checkNames = ["YouTube", "Discord", "Discord CDN", "Google"];
    readonly string[] checkUrls = ["https://www.youtube.com/generate_204", "https://discord.com/api/v10/gateway", "https://cdn.discordapp.com/", "https://www.google.com/generate_204"];
    readonly string root = AppContext.BaseDirectory;
    string flowsealRoot = AppContext.BaseDirectory;
    string? selectedFile;
    Process? running;

    public MainForm()
    {
        Text = "ZAPRET GUI"; StartPosition = FormStartPosition.CenterScreen; MinimumSize = new Size(950, 650); Size = new Size(1180, 760);
        BackColor = bg; ForeColor = Color.Gainsboro; Font = new Font("Segoe UI", 9F); FormBorderStyle = FormBorderStyle.Sizable;
        BuildUi(); DetectFlowsealRoot(); ScanStrategies(); AddLog("Zapret GUI 2.0 — универсальная оболочка");
    }

    Control Card(int x, int y, int w, int h, Control parent, int radius = 16)
    {
        var p = new Panel { Location = new Point(x,y), Size = new Size(w,h), BackColor = panel };
        p.Paint += (_,e) => { using var pen = new Pen(Color.FromArgb(43,48,60)); using var path = RoundRect(new Rectangle(0,0,p.Width-1,p.Height-1), radius); e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; e.Graphics.DrawPath(pen,path); };
        parent.Controls.Add(p); return p;
    }
    static GraphicsPath RoundRect(Rectangle r, int d) { var p = new GraphicsPath(); int s=d*2; p.AddArc(r.X,r.Y,s,s,180,90); p.AddArc(r.Right-s,r.Y,s,s,270,90); p.AddArc(r.Right-s,r.Bottom-s,s,s,0,90); p.AddArc(r.X,r.Bottom-s,s,s,90,90); p.CloseFigure(); return p; }
    Label L(string text, int x, int y, int w, int h, Control parent, float size=9, Color? color=null, bool bold=false)
    { var l=new Label{Text=text,Location=new Point(x,y),Size=new Size(w,h),ForeColor=color??ForeColor,Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),AutoEllipsis=true}; parent.Controls.Add(l); return l; }
    Button B(string text, int x,int y,int w,int h,Control parent, Action action, bool primary=false)
    { var b=new Button{Text=text,Location=new Point(x,y),Size=new Size(w,h),FlatStyle=FlatStyle.Flat,BackColor=primary?accent:panel2,ForeColor=Color.White,Cursor=Cursors.Hand,Font=new Font("Segoe UI",9,FontStyle.Bold)}; b.FlatAppearance.BorderSize=0; b.Click+=(_,_)=>action(); parent.Controls.Add(b); return b; }

    void BuildUi()
    {
        var header=new Panel{Dock=DockStyle.Top,Height=46,BackColor=bg}; Controls.Add(header);
        L("⚡  ZAPRET",14,10,110,26,header,13,Color.FromArgb(130,145,255),true);
        B("Запрет",135,7,78,32,header,()=>{},true); B("Telegram",216,7,82,32,header,()=>MessageBox.Show("Раздел Telegram будет подключён отдельно.","Telegram"));
        L("Профиль: Основной",325,12,180,22,header,9,muted); B("＋",505,6,34,32,header,()=>MessageBox.Show("Управление профилями добавим в следующей итерации."));
        L("zapret 2.0",Width-170,12,90,20,header,8,muted);

        var left=Card(10,48,336,Height-112,this); left.Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left;
        L("СТРАТЕГИИ",18,15,180,20,left,8,muted,true); countLabel=L("0",290,14,24,20,left,8,muted);
        search.Location=new Point(14,47); search.Size=new Size(306,34); search.BackColor=panel2; search.ForeColor=Color.White; search.BorderStyle=BorderStyle.FixedSingle; search.PlaceholderText="⌕  Поиск по стратегиям"; search.TextChanged+=(_,_)=>FilterStrategies(); left.Controls.Add(search);
        strategies.Location=new Point(14,89); strategies.Size=new Size(306,Math.Max(200,left.Height-142)); strategies.Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right; strategies.BackColor=panel; strategies.ForeColor=Color.Gainsboro; strategies.BorderStyle=BorderStyle.None; strategies.Font=new Font("Segoe UI",9); strategies.SelectedIndexChanged+=(_,_)=>SelectStrategy(); left.Controls.Add(strategies);
        B("ϟ  Подобрать стратегию",55,left.Height-42,225,30,left,()=>{ if(strategies.Items.Count>0) strategies.SelectedIndex=0; else AddLog("Нет BAT-файлов в корне выбранного пакета Flowseal.",true); });

        var right=Card(362,48,Width-374,86,this); right.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;
        var dot=L("●",20,24,18,24,right,14,muted); statusLabel=L("Нет стратегий",43,20,430,28,right,15,Color.White,true); selectedLabel=L("Выберите стратегию из списка слева",44,50,500,20,right,9,muted);
        B("Запустить",right.Width-200,18,176,48,right,StartStrategy,true).Anchor=AnchorStyles.Top|AnchorStyles.Right;

        var access=Card(362,145,Width-374,128,this); access.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;
        L("ПРОВЕРКА ДОСТУПА",20,16,220,18,access,8,muted,true); L("Проверка соединения",access.Width-260,16,150,20,access,8,muted).Anchor=AnchorStyles.Top|AnchorStyles.Right;
        B("Проверить",access.Width-112,10,88,28,access,CheckAccess).Anchor=AnchorStyles.Top|AnchorStyles.Right;
        for(int i=0;i<4;i++){ int x=22+i*(access.Width-48)/4; L("●  "+checkNames[i],x,55,150,20,access,9,Color.Gainsboro,true); checkValues[i]=L("—",x+8,78,150,18,access,10,Color.White); L("не проверено",x+8,99,150,17,access,7,muted); }

        var journal=Card(362,286,Width-374,Height-352,this); journal.Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right;
        L("ЖУРНАЛ",20,13,120,20,journal,8,muted,true); B("Копировать",journal.Width-180,7,82,27,journal,()=>{if(!string.IsNullOrEmpty(log.Text))Clipboard.SetText(log.Text);}).Anchor=AnchorStyles.Top|AnchorStyles.Right; B("Очистить",journal.Width-94,7,72,27,journal,()=>log.Clear()).Anchor=AnchorStyles.Top|AnchorStyles.Right;
        var line=new Panel{Location=new Point(1,43),Size=new Size(journal.Width-2,1),BackColor=Color.FromArgb(39,44,55),Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right}; journal.Controls.Add(line);
        log.Location=new Point(16,54); log.Size=new Size(journal.Width-32,journal.Height-68); log.Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right; log.BackColor=Color.FromArgb(13,16,22); log.ForeColor=Color.FromArgb(220,225,235); log.BorderStyle=BorderStyle.None; log.Font=new Font("Consolas",9); log.ReadOnly=true; journal.Controls.Add(log);

        var footer=new Panel{Dock=DockStyle.Bottom,Height=42,BackColor=Color.FromArgb(16,18,24)}; Controls.Add(footer);
        L("⚠ Требуются права администратора для запуска стратегий",12,11,410,22,footer,8,Color.FromArgb(230,174,90)); L("Ядро: определяется по BAT",430,11,220,22,footer,8,muted);
        var tray=new CheckBox{Text="В трей",Checked=true,Location=new Point(Width-320,10),AutoSize=true,ForeColor=muted,BackColor=footer.BackColor,Anchor=AnchorStyles.Top|AnchorStyles.Right}; footer.Controls.Add(tray);
        var auto=new CheckBox{Text="Автозапуск",Location=new Point(Width-225,10),AutoSize=true,ForeColor=muted,BackColor=footer.BackColor,Anchor=AnchorStyles.Top|AnchorStyles.Right}; footer.Controls.Add(auto);
        B("Папка",Width-130,5,55,30,footer,ChooseFlowsealFolder).Anchor=AnchorStyles.Top|AnchorStyles.Right;
        B("О программе",Width-72,5,68,30,footer,()=>MessageBox.Show("ZapretGUI Universal\nWindows desktop shell", "О программе")).Anchor=AnchorStyles.Top|AnchorStyles.Right;
        Resize+=(_,_)=>{ if(left!=null){} };
    }

    void DetectFlowsealRoot()
    {
        // Проверяем папку приложения и несколько родительских каталогов:
        // EXE может лежать как внутри Flowseal, так и рядом с его папкой.
        var current = new DirectoryInfo(root);
        for (int i = 0; current != null && i < 5; i++, current = current.Parent)
        {
            if (File.Exists(Path.Combine(current.FullName, "service.bat")) &&
                File.Exists(Path.Combine(current.FullName, "bin", "winws2.exe")))
            {
                flowsealRoot = current.FullName;
                AddLog("Папка Flowseal найдена: " + flowsealRoot);
                return;
            }
        }

        flowsealRoot = root;
        AddLog("Папка Flowseal автоматически не найдена. Выберите её кнопкой «Папка».", true);
    }

    void ChooseFlowsealFolder()
    {
        using var dialog = new FolderBrowserDialog { Description = "Выберите корневую папку Flowseal 2.0.0" };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            flowsealRoot = dialog.SelectedPath;
            ScanStrategies();
            AddLog("Выбрана папка Flowseal: " + flowsealRoot);
        }
    }

    IEnumerable<string> StrategyFiles()
    {
        // В официальном Flowseal BAT-стратегии находятся в корне пакета.
        // Не сканируем подпапки: BAT из них получает другой %~dp0 и теряет
        // относительные пути к service.bat, bin, lua и lists.
        if (!Directory.Exists(flowsealRoot)) return Enumerable.Empty<string>();
        return Directory.GetFiles(flowsealRoot, "*.bat", SearchOption.TopDirectoryOnly)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase);
    }

    void ScanStrategies()
    {
        strategies.Items.Clear();
        foreach (var f in StrategyFiles()) strategies.Items.Add(f);
        countLabel.Text = strategies.Items.Count.ToString();
        if (strategies.Items.Count == 0) AddLog("BAT-файлы не найдены в корне Flowseal.", true);
        else AddLog($"Найдено стратегий: {strategies.Items.Count}");
    }
    void FilterStrategies()
    {
        string q = search.Text;
        strategies.Items.Clear();
        foreach (var f in StrategyFiles().Where(f => Path.GetFileName(f).Contains(q, StringComparison.OrdinalIgnoreCase)))
            strategies.Items.Add(f);
        countLabel.Text = strategies.Items.Count.ToString();
    }

    void SelectStrategy()
    {
        if (strategies.SelectedItem is string path)
        {
            selectedFile = path;
            statusLabel.Text = Path.GetFileName(path);
            selectedLabel.Text = "Стратегия выбрана и готова к запуску";
        }
    }

    void StartStrategy()
    {
        if (selectedFile == null || !File.Exists(selectedFile))
        {
            AddLog("Выберите существующий BAT-файл в списке.", true); return;
        }
        string strategyDir = Path.GetDirectoryName(selectedFile)!;
        string packageRoot = File.Exists(Path.Combine(strategyDir, "service.bat")) ? strategyDir : flowsealRoot;
        string[] required = {
            Path.Combine(packageRoot, "service.bat"),
            Path.Combine(packageRoot, "bin", "winws2.exe"),
            Path.Combine(packageRoot, "bin", "WinDivert.dll"),
            Path.Combine(packageRoot, "bin", "WinDivert64.sys")
        };
        var missing = required.Where(f => !File.Exists(f)).ToArray();
        if (missing.Length > 0)
        {
            AddLog("Не хватает компонентов Flowseal:", true);
            foreach (var f in missing) AddLog("  " + f, true);
            AddLog("Выберите корневую папку полного пакета Flowseal 2.0.0 (в ней должны быть service.bat и папка bin).", true);
            return;
        }
        try
        {
            var psi = new ProcessStartInfo("cmd.exe")
            {
                Arguments = "/c call \"" + selectedFile + "\"",
                WorkingDirectory = packageRoot,
                UseShellExecute = true,
                Verb = "runas"
            };
            Process.Start(psi);
            AddLog("Передан запуск стратегии: " + Path.GetFileName(selectedFile));
            AddLog("Рабочая папка: " + packageRoot);
        }
        catch (Exception ex) { AddLog("Не удалось запустить стратегию: " + ex.Message, true); }
    }
    static bool IsAdministrator(){using var id=System.Security.Principal.WindowsIdentity.GetCurrent(); return new System.Security.Principal.WindowsPrincipal(id).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);}
    async void CheckAccess()
    {
        for(int i=0;i<checkValues.Length;i++) checkValues[i].Text="проверка…";
        using var http=new HttpClient{Timeout=TimeSpan.FromSeconds(7)};
        for(int i=0;i<checkUrls.Length;i++){try{var sw=Stopwatch.StartNew(); using var r=await http.GetAsync(checkUrls[i],HttpCompletionOption.ResponseHeadersRead); sw.Stop(); checkValues[i].Text=$"доступно · {sw.ElapsedMilliseconds} мс"; checkValues[i].ForeColor=Color.LightGreen;}catch{checkValues[i].Text="нет соединения";checkValues[i].ForeColor=Color.Salmon;}}
        AddLog("Проверка доступа завершена.");
    }
    void AddLog(string message,bool error=false){ if(log.IsDisposed)return; log.AppendText($"{DateTime.Now:HH:mm:ss}  •  {message}{Environment.NewLine}"); log.SelectionStart=log.TextLength; log.ScrollToCaret(); }
}
