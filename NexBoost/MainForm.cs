using System.Diagnostics;
using System.Management;
using System.Drawing;

namespace NexBoost;

public sealed class MainForm : Form
{
    private readonly Color bg = Color.FromArgb(4, 14, 31);
    private readonly Color card = Color.FromArgb(7, 23, 45);
    private readonly Color green = Color.FromArgb(28, 231, 129);
    private readonly Label cpu = new(), ram = new(), gpu = new(), disk = new(), state = new();
    private readonly TextBox log = new();
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 2000 };
    private PerformanceCounter? cpuCounter;
    private string cpuName = "Detectando CPU...";
    private string gpuName = "Detectando GPU...";

    public MainForm()
    {
        Text = "NEXBOOST — Ultimate PC Optimizer";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1280, 820);
        MinimumSize = new Size(1000, 680);
        BackColor = bg;
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 10);
        BuildUi();
        DetectHardware();
        timer.Tick += (_, _) => RefreshStats();
        timer.Start();
        RefreshStats();
    }

    private Label MakeLabel(string text, int size, bool bold = false, Color? color = null) =>
        new() { Text = text, AutoSize = true, ForeColor = color ?? Color.White,
            Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular) };

    private void BuildUi()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, BackColor = bg };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 205));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(root);

        var sidebar = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(3, 17, 36), Padding = new Padding(16) };
        root.Controls.Add(sidebar, 0, 0);
        var logo = MakeLabel("NEXBOOST", 23, true, green); logo.Location = new Point(17, 28); sidebar.Controls.Add(logo);
        var sub = MakeLabel("ULTIMATE PC OPTIMIZER", 8, true, Color.Silver); sub.Location = new Point(18, 61); sidebar.Controls.Add(sub);
        var menu = new FlowLayoutPanel { Location = new Point(8, 120), Size = new Size(185, 600), FlowDirection = FlowDirection.TopDown, WrapContents = false };
        sidebar.Controls.Add(menu);
        foreach (var (name, tab) in new[] { ("Dashboard", 0), ("Otimizações", 1), ("Diagnóstico", 2), ("Relatórios", 3) })
        {
            var b = new Button { Text = "▣  " + name, Width = 178, Height = 43, FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(8, 35, 54), ForeColor = Color.White, TextAlign = ContentAlignment.MiddleLeft };
            b.Click += (_, _) => pages.SelectedIndex = tab;
            menu.Controls.Add(b);
        }

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(14), BackColor = bg };
        root.Controls.Add(body, 1, 0);
        var header = new Panel { Dock = DockStyle.Top, Height = 118, BackColor = card };
        body.Controls.Add(header);
        var title = MakeLabel("Seu PC em tempo real", 25, true); title.Location = new Point(22, 24); header.Controls.Add(title);
        state.Text = "● PRONTO"; state.AutoSize = true; state.ForeColor = green; state.Location = new Point(24, 72); header.Controls.Add(state);
        var refresh = new Button { Text = "Atualizar", Location = new Point(820, 38), Size = new Size(110, 38), BackColor = Color.FromArgb(18, 48, 83), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        refresh.Click += (_, _) => RefreshStats(); header.Controls.Add(refresh);
        var boost = new Button { Text = "BOOST SEGURO", Location = new Point(940, 38), Size = new Size(150, 38), BackColor = green, ForeColor = Color.Black, FlatStyle = FlatStyle.Flat, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        boost.Click += (_, _) => SafeBoost(); header.Controls.Add(boost);

        pages = new TabControl { Dock = DockStyle.Fill };
        body.Controls.Add(pages); pages.BringToFront();
        var dashboard = new TabPage("Dashboard") { BackColor = bg };
        var tweaks = new TabPage("50+ ferramentas") { BackColor = bg };
        var diagnostics = new TabPage("Diagnóstico") { BackColor = bg };
        var reports = new TabPage("Relatórios") { BackColor = bg };
        pages.TabPages.AddRange(new[] { dashboard, tweaks, diagnostics, reports });

        var grid = new TableLayoutPanel { Dock = DockStyle.Top, Height = 310, ColumnCount = 2, RowCount = 2, Padding = new Padding(5) };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50)); grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        grid.Controls.Add(Metric("CPU", cpu), 0, 0); grid.Controls.Add(Metric("RAM", ram), 1, 0);
        grid.Controls.Add(Metric("GPU", gpu), 0, 1); grid.Controls.Add(Metric("HD / SSD", disk), 1, 1);
        dashboard.Controls.Add(grid);
        var note = MakeLabel("Leituras reais disponíveis pelo Windows. Sensores ausentes são identificados como indisponíveis.", 9, false, Color.Silver);
        note.Location = new Point(20, 330); dashboard.Controls.Add(note);

        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(8) };
        tweaks.Controls.Add(flow);
        foreach (var item in Tools())
        {
            var btn = new Button { Text = item.Name, Width = 225, Height = 48, Margin = new Padding(6),
                BackColor = Color.FromArgb(9, 34, 55), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btn.Click += (_, _) => RunTool(item.Name, item.Action);
            flow.Controls.Add(btn);
        }

        var diagButton = new Button { Text = "Executar diagnóstico", Dock = DockStyle.Top, Height = 42, BackColor = green, ForeColor = Color.Black, FlatStyle = FlatStyle.Flat };
        diagButton.Click += (_, _) => RunDiagnostics();
        diagnostics.Controls.Add(log); log.Dock = DockStyle.Fill; log.Multiline = true; log.ReadOnly = true; log.ScrollBars = ScrollBars.Both;
        log.BackColor = card; log.ForeColor = Color.White; log.Font = new Font("Consolas", 10);
        diagnostics.Controls.Add(diagButton);

        var report = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both, BackColor = card, ForeColor = Color.White };
        reports.Controls.Add(report);
        var save = new Button { Text = "Salvar relatório", Dock = DockStyle.Bottom, Height = 42, BackColor = green, ForeColor = Color.Black, FlatStyle = FlatStyle.Flat };
        save.Click += (_, _) => { using var d = new SaveFileDialog { Filter = "TXT|*.txt", FileName = "NexBoost-relatorio.txt" }; if (d.ShowDialog() == DialogResult.OK) File.WriteAllText(d.FileName, report.Text); };
        reports.Controls.Add(save);
    }

    private TabControl pages = new();
    private Panel Metric(string name, Label value)
    {
        var p = new Panel { Dock = DockStyle.Fill, BackColor = card, Margin = new Padding(7) };
        var h = MakeLabel(name, 10, true, Color.Silver); h.Location = new Point(18, 15);
        value.Location = new Point(18, 52); value.Font = new Font("Segoe UI", 21, FontStyle.Bold); value.ForeColor = green;
        p.Controls.Add(h); p.Controls.Add(value); return p;
    }

    private void DetectHardware()
    {
        try { cpuName = Wmi("Win32_Processor", "Name").FirstOrDefault() ?? cpuName; } catch { }
        try { gpuName = Wmi("Win32_VideoController", "Name").FirstOrDefault() ?? gpuName; } catch { }
        try { cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total"); cpuCounter.NextValue(); } catch { }
    }

    private static List<string> Wmi(string cls, string prop)
    {
        var values = new List<string>();
        using var search = new ManagementObjectSearcher($"SELECT {prop} FROM {cls}");
        foreach (ManagementObject item in search.Get()) if (item[prop] != null) values.Add(item[prop]!.ToString()!);
        return values;
    }

    private void RefreshStats()
    {
        try
        {
            float c = cpuCounter?.NextValue() ?? 0;
            using var search = new ManagementObjectSearcher("SELECT TotalVisibleMemorySize,FreePhysicalMemory FROM Win32_OperatingSystem");
            var os = search.Get().Cast<ManagementObject>().First();
            double total = Convert.ToDouble(os["TotalVisibleMemorySize"]) / 1024 / 1024;
            double free = Convert.ToDouble(os["FreePhysicalMemory"]) / 1024 / 1024;
            double used = total - free;
            cpu.Text = $"{c:0}%\n{cpuName}";
            ram.Text = $"{used:0.0} / {total:0.0} GB ({used / total * 100:0}%)";
            gpu.Text = gpuName;
            disk.Text = $"{Wmi("Win32_DiskDrive", "Model").Count} unidade(s) detectada(s) — SMART detalhado depende do controlador";
            state.Text = "● MONITORAMENTO ATIVO  " + DateTime.Now.ToString("HH:mm:ss");
        }
        catch (Exception ex) { state.Text = "● Leitura parcial: " + ex.Message; state.ForeColor = Color.Orange; }
    }

    private sealed record ToolItem(string Name, Action Action);
    private static List<ToolItem> Tools()
    {
        var list = new List<ToolItem>();
        void Add(string n, Action a) => list.Add(new ToolItem(n, a));
        void Open(string file, string args = "") => Add("Abrir " + file, () => Process.Start(new ProcessStartInfo(file, args) { UseShellExecute = true }));
        Add("Limpar temporários antigos", CleanTemp);
        Add("Limpar cache DNS", () => Elevated("ipconfig", "/flushdns"));
        Add("Reset Winsock", () => Elevated("netsh", "winsock reset"));
        Add("Reset TCP/IP", () => Elevated("netsh", "int ip reset"));
        Add("Verificar disco C:", () => Elevated("chkdsk", "C: /scan"));
        Add("Verificar arquivos Windows (SFC)", () => Elevated("sfc", "/scannow"));
        Add("DISM ScanHealth", () => Elevated("DISM", "/Online /Cleanup-Image /ScanHealth"));
        Add("DISM RestoreHealth", () => Elevated("DISM", "/Online /Cleanup-Image /RestoreHealth"));
        Add("Otimizar unidade C:", () => Elevated("powershell", "-NoProfile -Command \"Optimize-Volume -DriveLetter C -Verbose\""));
        Add("Plano equilibrado", () => Elevated("powercfg", "/setactive SCHEME_BALANCED"));
        Add("Alto desempenho", () => Elevated("powercfg", "/setactive SCHEME_MIN"));
        Add("Relatório de bateria", () => Elevated("powercfg", "/batteryreport"));
        Add("Relatório de energia", () => Elevated("powercfg", "/energy"));
        Add("Contar desligamentos inesperados", CountUnexpected);
        string[] apps = { "taskmgr.exe", "resmon.exe", "perfmon.exe", "eventvwr.msc", "devmgmt.msc", "dxdiag.exe", "msinfo32.exe", "mdsched.exe", "cleanmgr.exe", "dfrgui.exe", "optionalfeatures.exe", "appwiz.cpl", "ncpa.cpl", "mmsys.cpl", "sysdm.cpl", "wf.msc", "services.msc", "diskmgmt.msc", "compmgmt.msc", "tpm.msc", "certmgr.msc", "gpedit.msc", "secpol.msc", "lusrmgr.msc", "regedit.exe", "SystemPropertiesProtection.exe", "SystemPropertiesPerformance.exe" };
        foreach (var app in apps) Open(app);
        string[] settings = { "ms-settings:gaming-gamemode", "ms-settings:startupapps", "ms-settings:storage", "ms-settings:windowsupdate", "ms-settings:display", "ms-settings:sound", "ms-settings:network", "ms-settings:appsfeatures", "ms-settings:privacy", "ms-settings:notifications", "ms-settings:display-advancedgraphics", "ms-settings:power" };
        foreach (var uri in settings) Add("Configurações: " + uri.Replace("ms-settings:", ""), () => Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true }));
        Add("Abrir Segurança do Windows", () => Process.Start(new ProcessStartInfo("windowsdefender:") { UseShellExecute = true }));
        Add("Exportar inventário do PC", () => { var txt = $"CPU: {cpuName}\nGPU: {gpuName}\nDiscos: {string.Join(", ", Wmi("Win32_DiskDrive", "Model"))}"; File.WriteAllText(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "NexBoost-inventario.txt"), txt); MessageBox.Show("Inventário salvo na Área de Trabalho."); });
        Add("Ver gargalo estimado", () => MessageBox.Show("Para identificar gargalo com precisão, monitore durante o jogo: uso por núcleo da CPU, GPU, VRAM, RAM, temperaturas, FPS e frame-time. Uma leitura isolada não permite recomendar upgrade confiável."));
        Add("Teste de memória do Windows", () => Process.Start("mdsched.exe"));
        Add("Abrir histórico de confiabilidade", () => Process.Start(new ProcessStartInfo("perfmon.exe", "/rel") { UseShellExecute = true }));
        Add("Abrir visualizador de eventos", () => Process.Start("eventvwr.msc"));
        return list;
    }

    private static void CleanTemp()
    {
        int removed = 0;
        foreach (var path in new[] { Path.GetTempPath(), Environment.GetEnvironmentVariable("TEMP") ?? "" }.Distinct())
        {
            if (!Directory.Exists(path)) continue;
            foreach (var file in Directory.EnumerateFiles(path))
                try { var info = new FileInfo(file); if (info.LastWriteTime < DateTime.Now.AddDays(-2)) { info.Delete(); removed++; } } catch { }
        }
        MessageBox.Show($"Arquivos temporários antigos removidos: {removed}");
    }

    private static void Elevated(string file, string args)
    {
        Process.Start(new ProcessStartInfo(file, args) { UseShellExecute = true, Verb = "runas" });
    }

    private void SafeBoost()
    {
        if (MessageBox.Show("Executar limpeza conservadora de temporários antigos e limpeza de cache DNS?\nNenhum antivírus, firewall, atualização ou serviço essencial será desativado.", "NEXBOOST Boost Seguro", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        CleanTemp();
        try { Elevated("ipconfig", "/flushdns"); } catch (Exception ex) { MessageBox.Show(ex.Message); }
    }

    private void RunTool(string name, Action action)
    {
        try { action(); }
        catch (Exception ex) { MessageBox.Show($"Não foi possível executar: {name}\n\n{ex.Message}\n\nO Windows pode exigir permissão de administrador ou não oferecer essa ferramenta nesta edição.", "NEXBOOST — Erro explicado", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private void RunDiagnostics()
    {
        var lines = new List<string> { "NEXBOOST — DIAGNÓSTICO", DateTime.Now.ToString(), "CPU: " + cpuName, "GPU: " + gpuName, "Discos:" };
        try
        {
            using var s = new ManagementObjectSearcher("SELECT Model,Status,Size FROM Win32_DiskDrive");
            foreach (ManagementObject d in s.Get()) lines.Add($"{d["Model"]} | Estado WMI: {d["Status"]} | {Convert.ToDouble(d["Size"] ?? 0) / 1e9:0.0} GB");
        }
        catch (Exception ex) { lines.Add("Erro ao ler discos: " + ex.Message); }
        lines.Add("SMART: percentual de saúde só é exibido se o controlador/fabricante disponibilizar atributo confiável.");
        lines.Add("Temperatura/uso da GPU: depende do driver e dos sensores expostos.");
        lines.Add("Desligamentos inesperados: " + UnexpectedCount());
        log.Text = string.Join(Environment.NewLine, lines);
        pages.SelectedIndex = 2;
    }

    private static string UnexpectedCount()
    {
        try
        {
            using var events = new EventLog("System");
            var since = DateTime.Now.AddDays(-365);
            int count = events.Entries.Cast<EventLogEntry>().Count(e => e.TimeGenerated >= since &&
                ((e.Source == "Microsoft-Windows-Kernel-Power" && e.InstanceId == 41) || (e.Source == "EventLog" && e.InstanceId == 6008)));
            return count + " evento(s) 41/6008 nos últimos 365 dias. Isso indica desligamento inesperado, não prova que o botão foi segurado.";
        }
        catch (Exception ex) { return "Não foi possível ler eventos: " + ex.Message; }
    }

    private void CountUnexpected() => MessageBox.Show(UnexpectedCount(), "NEXBOOST — Histórico de desligamentos");
}