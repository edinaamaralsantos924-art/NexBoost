using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Management;
using System.Security.Principal;

namespace NexBoost;

public sealed partial class MainForm : Form
{
    private static readonly Color Bg = Color.FromArgb(13, 18, 30);
    private static readonly Color Side = Color.FromArgb(17, 23, 37);
    private static readonly Color Card = Color.FromArgb(24, 33, 50);
    private static readonly Color Border = Color.FromArgb(42, 55, 77);
    private static readonly Color Ink = Color.FromArgb(233, 241, 253);
    private static readonly Color Muted = Color.FromArgb(151, 168, 193);
    private static readonly Color Accent = Color.FromArgb(50, 224, 177);
    private static readonly Color Amber = Color.FromArgb(255, 185, 91);
    private static readonly Color Blue = Color.FromArgb(109, 167, 255);
    private static readonly Color Purple = Color.FromArgb(186, 155, 255);

    private readonly Dictionary<string, Panel> pages = new();
    private readonly Dictionary<string, Button> nav = new();
    private readonly Panel pageHost = new() { Dock = DockStyle.Fill, BackColor = Bg };
    private readonly Label pageTitle = new(), pageSubtitle = new(), adminLabel = new();
    private readonly Label cpu = new(), ram = new(), gpu = new(), disk = new();
    private readonly Label cpuSub = new(), ramSub = new(), gpuSub = new(), diskSub = new();
    private readonly Label scanHeadline = new(), scanDetail = new(), scanSummary = new();
    private readonly Label driverStatus = new(), toolsCount = new(), liveStatus = new();
    private readonly ProgressRing ring = new();
    private readonly Button scanButton = new(), driverScanButton = new(), installButton = new(), boostButton = new();
    private readonly TextBox diagnosticLog = new(), report = new(), search = new();
    private readonly ListBox deviceIssues = new();
    private readonly CheckedListBox updates = new();
    private readonly FlowLayoutPanel toolGrid = new();
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 3000 };
    private readonly List<float> cpuHistory = new(), ramHistory = new();
    private readonly List<ToolItem> allTools;
    private Panel cpuChart = new(), ramChart = new();
    private PerformanceCounter? cpuCounter;
    private bool busy, sampling, closing;
    private string cpuName = "Indisponível", gpuName = "Indisponível";
    private string diskName = "Indisponível";
    private int diskCount;
    private bool diskKnown;
    private bool IsAdmin => new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);

    public MainForm()
    {
        Text = "NexBoost | Central de desempenho";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1240, 780);
        MinimumSize = new Size(980, 660);
        BackColor = Bg; ForeColor = Ink;
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;
        DoubleBuffered = true;
        allTools = Tools();
        BuildUi();
        SwitchPage("Visão geral");
        Shown += async (_, _) =>
        {
            try { await Task.Run(DetectHardware); } catch { }
            if (!closing) { timer.Start(); await RefreshStatsAsync(); }
            else cpuCounter?.Dispose();
        };
        timer.Tick += async (_, _) => await RefreshStatsAsync();
        FormClosing += (_, e) => {
            if (busy || hunterLoading || hunterInstalling) { e.Cancel = true; MessageBox.Show(this, "Aguarde a operação terminar antes de fechar o NexBoost."); }
            else { closing = true; timer.Stop(); }
        };
        FormClosed += (_, _) => { timer.Dispose(); if (!sampling) cpuCounter?.Dispose(); };
    }

    private static Label Label(string text, float size = 10, bool bold = false, Color? color = null) =>
        new() { Text = text, ForeColor = color ?? Ink, BackColor = Color.Transparent, Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, Dock = DockStyle.Fill };
    private static void StyleLabel(Label target, float size, bool bold, Color color, string text = "")
    {
        target.Text = text; target.ForeColor = color; target.Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular); target.Dock = DockStyle.Fill; target.TextAlign = ContentAlignment.MiddleLeft; target.AutoEllipsis = true;
    }
    private static void StyleButton(Button b, string text, bool primary = false)
    {
        b.Text = text; b.Dock = DockStyle.Fill; b.FlatStyle = FlatStyle.Flat;
        b.BackColor = primary ? Accent : Card; b.ForeColor = primary ? Bg : Ink;
        b.FlatAppearance.BorderColor = primary ? Accent : Border; b.FlatAppearance.BorderSize = 1;
        b.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(103, 242, 204) : Border;
        b.Font = new Font("Segoe UI Semibold", 10); b.Cursor = Cursors.Hand;
        b.Margin = new Padding(0, 4, 8, 4); b.UseVisualStyleBackColor = false;
    }
    private static Button ActionButton(string text, EventHandler action, bool primary = false)
    {
        var b = new Button(); StyleButton(b, text, primary); b.Click += action; return b;
    }
    private static TableLayoutPanel Grid(int columns, int rows, Color background, Padding? padding = null) =>
        new() { Dock = DockStyle.Fill, ColumnCount = columns, RowCount = rows, BackColor = background, Margin = Padding.Empty, Padding = padding ?? Padding.Empty, GrowStyle = TableLayoutPanelGrowStyle.FixedSize };
    private static void Row(TableLayoutPanel p, int h) => p.RowStyles.Add(new RowStyle(SizeType.Absolute, h));
    private static void FillRow(TableLayoutPanel p) => p.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
    private static void Col(TableLayoutPanel p, float percent) => p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, percent));
    private static void FixedCol(TableLayoutPanel p, int width) => p.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, width));
    private static TableLayoutPanel Surface(int columns, int rows) { var p = Grid(columns, rows, Card, new Padding(16)); p.Margin = new Padding(0, 0, 12, 12); return p; }

    private void BuildUi()
    {
        var root = Grid(2, 1, Bg); FixedCol(root, 222); Col(root, 100); FillRow(root); Controls.Add(root);
        var side = Grid(1, 11, Side, new Padding(16, 24, 16, 16)); Col(side, 100);
        Row(side, 40); Row(side, 34); Row(side, 28); for (int i = 0; i < 6; i++) Row(side, 48); FillRow(side); Row(side, 66);
        root.Controls.Add(side, 0, 0);
        side.Controls.Add(Label("NEXBOOST", 24, true, Accent), 0, 0);
        side.Controls.Add(Label("CENTRAL DE DESEMPENHO", 8, true, Muted), 0, 1);
        side.Controls.Add(Label("NAVEGAÇÃO", 9, true, Muted), 0, 2);
        var items = new[] { ("Visão geral", "▦"), ("Caçador de drivers", "⇩"), ("Windows Update", "↻"), ("Ferramentas", "⚙"), ("Diagnóstico", "◉"), ("Relatórios", "▤") };
        for (int i = 0; i < items.Length; i++)
        {
            var item = items[i];
            var b = ActionButton(item.Item2 + "    " + item.Item1, (_, _) => SwitchPage(item.Item1));
            b.TextAlign = ContentAlignment.MiddleLeft; b.Padding = new Padding(12, 0, 0, 0); b.Margin = new Padding(0, 3, 0, 3);
            nav[item.Item1] = b; side.Controls.Add(b, 0, i + 3);
        }
        var footer = Grid(1, 2, Side); Col(footer, 100); Row(footer, 25); FillRow(footer);
        StyleLabel(adminLabel, 9, true, Accent, IsAdmin ? "●  Administrador" : "●  Modo padrão");
        footer.Controls.Add(adminLabel, 0, 0); footer.Controls.Add(Label("Windows • NexBoost 2.1", 9, false, Muted), 0, 1); side.Controls.Add(footer, 0, 10);

        var main = Grid(1, 2, Bg, new Padding(22, 16, 10, 10)); Col(main, 100); Row(main, 78); FillRow(main); root.Controls.Add(main, 1, 0);
        var header = Grid(2, 2, Bg); Col(header, 100); FixedCol(header, 175); Row(header, 42); Row(header, 25);
        StyleLabel(pageTitle, 25, true, Ink); StyleLabel(pageSubtitle, 10, false, Muted);
        header.Controls.Add(pageTitle, 0, 0); header.Controls.Add(pageSubtitle, 0, 1);
        StyleLabel(liveStatus, 9, true, Accent, "●  Inicializando");
        liveStatus.TextAlign = ContentAlignment.MiddleRight; liveStatus.Margin = new Padding(0, 0, 13, 0);
        header.Controls.Add(liveStatus, 1, 0); header.SetRowSpan(liveStatus, 2); main.Controls.Add(header, 0, 0);
        main.Controls.Add(pageHost, 0, 1);
        AddPage("Visão geral", BuildDashboard());
        AddPage("Caçador de drivers", BuildDriverHunter());
        AddPage("Windows Update", BuildDrivers());
        AddPage("Ferramentas", BuildTools());
        AddPage("Diagnóstico", BuildDiagnostics());
        AddPage("Relatórios", BuildReports());
    }
    private void AddPage(string name, Control content)
    {
        var p = new Panel { Dock = DockStyle.Fill, BackColor = Bg, Visible = false, Padding = new Padding(0) };
        content.Dock = DockStyle.Fill; p.Controls.Add(content); pages[name] = p; pageHost.Controls.Add(p);
    }
    private void SwitchPage(string name)
    {
        foreach (var p in pages) p.Value.Visible = p.Key == name;
        pages[name].BringToFront();
        foreach (var n in nav) { bool selected = n.Key == name; n.Value.BackColor = selected ? Color.FromArgb(31, 60, 66) : Side; n.Value.ForeColor = selected ? Accent : Ink; n.Value.FlatAppearance.BorderColor = selected ? Accent : Side; }
        pageTitle.Text = name;
        pageSubtitle.Text = name switch {
            "Visão geral" => "Monitore e verifique seu PC em um só lugar.",
            "Caçador de drivers" => "Identifique hardware, pesquise fontes na internet e instale pacotes INF.",
            "Windows Update" => "Busca e instalação pelo serviço do Windows, uma das fontes de drivers.",
            "Ferramentas" => "Atalhos, manutenção e recursos do Windows.",
            "Diagnóstico" => "Resultado detalhado das verificações.",
            _ => "Consulte e exporte o último diagnóstico."
        };
        if (name == "Caçador de drivers" && !hunterLoaded && !hunterLoading) _ = LoadHunterAsync();
    }
    private static Panel ScrollPage(TableLayoutPanel content, int height)
    {
        var s = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Bg };
        content.Dock = DockStyle.Top; content.Height = height; s.Controls.Add(content); return s;
    }
    private Control BuildDashboard()
    {
        var grid = Grid(4, 3, Bg); for (int i = 0; i < 4; i++) Col(grid, 25);
        Row(grid, 248); Row(grid, 126); Row(grid, 205);
        var hero = Surface(2, 1); FixedCol(hero, 205); Col(hero, 100); FillRow(hero);
        ring.Dock = DockStyle.Fill; hero.Controls.Add(ring, 0, 0);
        var detail = Grid(1, 5, Card, new Padding(12, 0, 0, 0)); Col(detail, 100);
        Row(detail, 30); Row(detail, 45); Row(detail, 44); FillRow(detail); Row(detail, 48);
        detail.Controls.Add(Label("VERIFICAÇÃO DO COMPUTADOR", 9, true, Accent), 0, 0);
        StyleLabel(scanHeadline, 22, true, Ink, "Pronto para verificar"); detail.Controls.Add(scanHeadline, 0, 1);
        StyleLabel(scanDetail, 10, false, Muted, "Analise dispositivos, armazenamento, eventos e drivers."); detail.Controls.Add(scanDetail, 0, 2);
        StyleLabel(scanSummary, 10, true, Blue, "Nenhuma análise executada"); detail.Controls.Add(scanSummary, 0, 3);
        var actions = Grid(3, 1, Card); Col(actions, 38); Col(actions, 35); Col(actions, 27); FillRow(actions);
        StyleButton(scanButton, "Iniciar verificação", true); scanButton.Click += async (_, _) => await RunScanAsync();
        StyleButton(boostButton, "Boost seguro"); boostButton.Click += (_, _) => RunTool("Boost seguro", SafeBoost);
        actions.Controls.Add(scanButton, 0, 0); actions.Controls.Add(ActionButton("Caçar drivers", (_, _) => SwitchPage("Caçador de drivers")), 1, 0); actions.Controls.Add(boostButton, 2, 0);
        detail.Controls.Add(actions, 0, 4); hero.Controls.Add(detail, 1, 0);
        grid.Controls.Add(hero, 0, 0); grid.SetColumnSpan(hero, 4);
        grid.Controls.Add(Metric("PROCESSADOR", cpu, cpuSub, Accent), 0, 1);
        grid.Controls.Add(Metric("MEMÓRIA RAM", ram, ramSub, Blue), 1, 1);
        grid.Controls.Add(Metric("PLACA DE VÍDEO", gpu, gpuSub, Purple), 2, 1);
        grid.Controls.Add(Metric("ARMAZENAMENTO", disk, diskSub, Amber), 3, 1);
        cpuChart = ChartCard("Atividade da CPU", cpuHistory, Accent); ramChart = ChartCard("Uso da memória", ramHistory, Blue);
        grid.Controls.Add(cpuChart, 0, 2); grid.SetColumnSpan(cpuChart, 2); grid.Controls.Add(ramChart, 2, 2); grid.SetColumnSpan(ramChart, 2);
        return ScrollPage(grid, 579);
    }
    private static Control Metric(string title, Label value, Label sub, Color accent)
    {
        var p = Surface(1, 3); Col(p, 100); Row(p, 22); Row(p, 40); FillRow(p);
        p.Controls.Add(Label(title, 9, true, Muted), 0, 0);
        StyleLabel(value, 19, true, accent, "—"); p.Controls.Add(value, 0, 1);
        StyleLabel(sub, 9, false, Muted, "Aguardando leitura"); p.Controls.Add(sub, 0, 2); return p;
    }
    private static Panel ChartCard(string heading, List<float> history, Color accent)
    {
        var outer = new Panel { Dock = DockStyle.Fill, BackColor = Card, Margin = new Padding(0, 0, 12, 12) };
        var p = Grid(1, 2, Card, new Padding(16)); Col(p, 100); Row(p, 30); FillRow(p); outer.Controls.Add(p);
        p.Controls.Add(Label(heading + "   (%)", 11, true), 0, 0);
        var chart = new BufferedPanel { Dock = DockStyle.Fill, BackColor = Card };
        chart.Paint += (_, e) => DrawChart(e.Graphics, chart.ClientRectangle, history, accent);
        p.Controls.Add(chart, 0, 1); return outer;
    }
    private static void DrawChart(Graphics g, Rectangle r, List<float> values, Color accent)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (r.Width < 65 || r.Height < 40) return;
        var plot = new RectangleF(34, 10, r.Width - 40, r.Height - 28);
        using var grid = new Pen(Border); using var brush = new SolidBrush(Muted); using var font = new Font("Segoe UI", 8);
        for (int i = 0; i <= 4; i++) { float y = plot.Top + i * plot.Height / 4; g.DrawLine(grid, plot.Left, y, plot.Right, y); g.DrawString((100 - i * 25).ToString(), font, brush, 0, y - 6); }
        if (values.Count < 2) { g.DrawString("Aguardando amostras", font, brush, plot.Left + 8, plot.Top + 8); return; }
        var pts = values.Select((v, i) => new PointF(plot.Right - (values.Count - 1 - i) * plot.Width / 39, plot.Bottom - Math.Clamp(v, 0, 100) * plot.Height / 100)).ToArray();
        using var pen = new Pen(accent, 2.3f) { LineJoin = LineJoin.Round }; g.DrawLines(pen, pts);
    }
    private static void InvalidateTree(Control c) { c.Invalidate(); foreach (Control child in c.Controls) InvalidateTree(child); }
    private sealed class BufferedPanel : Panel { public BufferedPanel() { DoubleBuffered = true; } }
    private sealed class ProgressRing : Control
    {
        private int value;
        public int Value { get => value; set { this.value = Math.Clamp(value, 0, 100); Invalidate(); } }
        public ProgressRing() { DoubleBuffered = true; BackColor = Card; AccessibleName = "Progresso da verificação"; }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e); var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            float d = Math.Min(Width, Height) - 30; if (d < 20) return;
            var r = new RectangleF((Width - d) / 2, (Height - d) / 2, d, d);
            using var basePen = new Pen(Border, 12); using var arc = new Pen(Accent, 12) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawEllipse(basePen, r); if (value == 100) g.DrawEllipse(arc, r); else if (value > 0) g.DrawArc(arc, r, -90, value * 3.6f);
            using var big = new Font("Segoe UI", 35, FontStyle.Bold); using var small = new Font("Segoe UI", 9, FontStyle.Bold);
            using var ink = new SolidBrush(Ink); using var muted = new SolidBrush(Muted); using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(value + "%", big, ink, new RectangleF(0, Height / 2f - 43, Width, 65), center);
            g.DrawString("ANÁLISE", small, muted, new RectangleF(0, Height / 2f + 18, Width, 28), center);
        }
    }

    private Control BuildDrivers()
    {
        var p = Grid(1, 3, Bg); Col(p, 100); Row(p, 62); Row(p, 62); FillRow(p);
        var actions = Grid(3, 1, Bg); Col(actions, 34); Col(actions, 39); Col(actions, 27); FillRow(actions);
        StyleButton(driverScanButton, "Verificar drivers", true); driverScanButton.Click += async (_, _) => await RunScanAsync();
        StyleButton(installButton, "Instalar selecionados"); installButton.Enabled = false; installButton.Click += async (_, _) => await InstallSelectedAsync();
        actions.Controls.Add(driverScanButton, 0, 0); actions.Controls.Add(installButton, 1, 0);
        actions.Controls.Add(ActionButton("Windows Update", (_, _) => RunTool("Windows Update", () => Open("ms-settings:windowsupdate"))), 2, 0);
        p.Controls.Add(actions, 0, 0);
        StyleLabel(driverStatus, 10, false, Muted, "Execute uma análise. Nenhuma atualização será instalada sem sua confirmação.");
        p.Controls.Add(driverStatus, 0, 1);
        var columns = Grid(2, 1, Bg); Col(columns, 45); Col(columns, 55); FillRow(columns);
        var left = Surface(1, 3); Col(left, 100); Row(left, 35); Row(left, 46); FillRow(left);
        left.Controls.Add(Label("Erros de dispositivos", 15, true), 0, 0);
        left.Controls.Add(Label("Problemas detectados pelo Gerenciador de Dispositivos.", 9, false, Muted), 0, 1);
        StyleList(deviceIssues); deviceIssues.HorizontalScrollbar = true; left.Controls.Add(deviceIssues, 0, 2);
        var right = Surface(1, 3); Col(right, 100); Row(right, 35); Row(right, 46); FillRow(right);
        right.Controls.Add(Label("Drivers disponíveis", 15, true), 0, 0);
        right.Controls.Add(Label("Selecione somente os drivers que deseja atualizar.", 9, false, Muted), 0, 1);
        StyleList(updates); updates.CheckOnClick = true; updates.HorizontalScrollbar = true;
        updates.ItemCheck += (_, _) => { if (IsHandleCreated) BeginInvoke(new Action(UpdateInstallButton)); };
        right.Controls.Add(updates, 0, 2); columns.Controls.Add(left, 0, 0); columns.Controls.Add(right, 1, 0);
        p.Controls.Add(columns, 0, 2); return p;
    }
    private static void StyleList(ListBox list)
    {
        list.Dock = DockStyle.Fill; list.BackColor = Bg; list.ForeColor = Ink; list.BorderStyle = BorderStyle.FixedSingle;
        list.Font = new Font("Segoe UI", 10); list.IntegralHeight = false;
    }
    private Control BuildTools()
    {
        var p = Grid(1, 3, Bg); Col(p, 100); Row(p, 56); Row(p, 34); FillRow(p);
        search.Dock = DockStyle.Fill; search.PlaceholderText = "Pesquisar ferramentas por nome…"; search.BackColor = Card; search.ForeColor = Ink; search.BorderStyle = BorderStyle.FixedSingle; search.Font = new Font("Segoe UI", 13);
        search.Margin = new Padding(0, 8, 12, 8); search.TextChanged += (_, _) => FilterTools(); p.Controls.Add(search, 0, 0);
        StyleLabel(toolsCount, 10, false, Muted); p.Controls.Add(toolsCount, 0, 1);
        toolGrid.Dock = DockStyle.Fill; toolGrid.AutoScroll = true; toolGrid.WrapContents = true; toolGrid.Padding = new Padding(0, 4, 0, 6); toolGrid.BackColor = Bg;
        p.Controls.Add(toolGrid, 0, 2); FilterTools(); return p;
    }
    private void FilterTools()
    {
        toolGrid.SuspendLayout();
        foreach (Control c in toolGrid.Controls.Cast<Control>().ToArray()) c.Dispose();
        var results = allTools.Where(t => t.Name.Contains(search.Text.Trim(), StringComparison.CurrentCultureIgnoreCase)).ToList();
        toolsCount.Text = $"{results.Count} ferramenta(s)  •  Clique para abrir ou executar";
        foreach (var t in results)
        {
            var b = ActionButton(t.Name, (_, _) => RunTool(t.Name, t.Action)); b.Dock = DockStyle.None; b.Size = new Size(260, 52); b.TextAlign = ContentAlignment.MiddleLeft; b.Padding = new Padding(12, 0, 6, 0); b.Margin = new Padding(0, 0, 10, 10);
            toolGrid.Controls.Add(b);
        }
        toolGrid.ResumeLayout();
    }
    private static void StyleLog(TextBox box)
    {
        box.Dock = DockStyle.Fill; box.Multiline = true; box.ReadOnly = true; box.ScrollBars = ScrollBars.Both; box.WordWrap = false; box.BackColor = Card; box.ForeColor = Ink;
        box.BorderStyle = BorderStyle.FixedSingle; box.Font = new Font("Consolas", 10); box.Margin = new Padding(0, 6, 12, 12);
    }
    private Control BuildDiagnostics()
    {
        var p = Grid(1, 2, Bg); Col(p, 100); Row(p, 52); FillRow(p);
        p.Controls.Add(ActionButton("Executar diagnóstico completo", async (_, _) => await RunScanAsync(), true), 0, 0);
        StyleLog(diagnosticLog); diagnosticLog.Text = "Execute uma verificação para gerar o diagnóstico."; p.Controls.Add(diagnosticLog, 0, 1); return p;
    }
    private Control BuildReports()
    {
        var p = Grid(1, 2, Bg); Col(p, 100); Row(p, 52); FillRow(p);
        p.Controls.Add(ActionButton("Salvar relatório TXT", (_, _) => RunTool("Salvar relatório", () => {
            using var d = new SaveFileDialog { Filter = "Texto (*.txt)|*.txt", FileName = "NexBoost-relatorio.txt" }; if (d.ShowDialog(this) == DialogResult.OK) File.WriteAllText(d.FileName, report.Text);
        }), true), 0, 0);
        StyleLog(report); report.Text = "Nenhum relatório disponível."; p.Controls.Add(report, 0, 1); return p;
    }
    private void SetBusy(bool working)
    {
        busy = working; scanButton.Enabled = !working; driverScanButton.Enabled = !working; boostButton.Enabled = !working; UpdateInstallButton();
    }
    private void UpdateInstallButton() => installButton.Enabled = !busy && updates.CheckedItems.Count > 0;
    private void SetProgress(int percent, string title, string description)
    {
        ring.Value = percent; scanHeadline.Text = title; scanDetail.Text = description; driverStatus.Text = description;
    }
    private async Task RunScanAsync()
    {
        if (busy || hunterInstalling) return;
        SetBusy(true); deviceIssues.Items.Clear(); updates.Items.Clear();
        scanSummary.Text = "Análise em execução…"; scanSummary.ForeColor = Blue;
        SetProgress(0, "Iniciando análise", "Verificando o computador…");
        var progress = new Progress<ScanProgress>(p => SetProgress(p.Percent, p.Title, p.Detail));
        try
        {
            var result = await Task.Run(() => SystemScanner.Scan(progress));
            foreach (var issue in result.DeviceIssues) deviceIssues.Items.Add(issue);
            if (result.DeviceIssues.Count == 0) deviceIssues.Items.Add(result.DeviceScanOk ? "Nenhum erro PnP identificado." : "Não foi possível verificar os dispositivos.");
            foreach (var update in result.Offers) updates.Items.Add(update, false);
            string summary = $"{result.DeviceIssues.Count} erro(s) de dispositivo • {result.Offers.Count} driver(s) oferecido(s)";
            diagnosticLog.Text = report.Text = result.Report;
            scanSummary.Text = summary; scanSummary.ForeColor = result.Warnings > 0 || result.DeviceIssues.Count > 0 ? Amber : Accent;
            SetProgress(100, result.Warnings > 0 ? "Análise parcial concluída" : "Análise concluída", result.Warnings > 0 ? "Algumas verificações tiveram limitações. Consulte Diagnóstico." : "Consulte Caçador de drivers, Windows Update e Diagnóstico.");
            driverStatus.Text = summary + (result.UpdateScanOk ? "" : " • Windows Update indisponível ou parcial.");
        }
        catch (Exception ex)
        {
            scanSummary.Text = "Não foi possível concluir a análise."; scanSummary.ForeColor = Amber;
            SetProgress(ring.Value, "Análise interrompida", ex.Message); diagnosticLog.Text = report.Text = ex.ToString();
        }
        finally { SetBusy(false); }
    }
    private async Task InstallSelectedAsync()
    {
        if (busy || hunterInstalling) return;
        var selected = updates.CheckedItems.Cast<DriverOffer>().ToArray(); if (selected.Length == 0) return;
        if (!IsAdmin)
        {
            if (MessageBox.Show(this, "A instalação exige administrador. Reabrir o NexBoost com permissão elevada? Será necessário verificar e selecionar os drivers novamente.", "Permissão necessária", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                try { Process.Start(new ProcessStartInfo(Application.ExecutablePath) { UseShellExecute = true, Verb = "runas" }); Close(); } catch (Exception ex) { MessageBox.Show(this, ex.Message); }
            }
            return;
        }
        string list = string.Join(Environment.NewLine, selected.Select(x => "• " + x.Title));
        if (MessageBox.Show(this, "Instalar os drivers abaixo pelo Windows Update e aceitar os respectivos termos de licença? Salve seus arquivos antes de continuar. O Windows pode solicitar reinicialização.\n\n" + list, "Confirmar instalação", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        SetBusy(true); SetProgress(0, "Preparando instalação", "Consultando novamente o Windows Update…");
        scanSummary.Text = "Instalação de drivers"; scanSummary.ForeColor = Blue;
        var progress = new Progress<ScanProgress>(p => SetProgress(p.Percent, p.Title, p.Detail));
        try
        {
            var result = await Task.Run(() => SystemScanner.Install(selected, progress));
            diagnosticLog.AppendText(Environment.NewLine + Environment.NewLine + result.Report); report.Text = diagnosticLog.Text;
            updates.Items.Clear(); hunterLoaded = false; scanSummary.Text = result.Headline; scanSummary.ForeColor = result.Errors > 0 ? Amber : Accent;
            SetProgress(100, result.Headline, result.Reboot ? "Reinicialização necessária. Salve seu trabalho e reinicie manualmente." : "Faça uma nova verificação para atualizar os resultados.");
            driverStatus.Text = result.Headline + (result.Reboot ? " • Reinicialização necessária." : " • Verifique novamente.");
        }
        catch (Exception ex) { scanSummary.Text = "Instalação interrompida"; scanSummary.ForeColor = Amber; SetProgress(ring.Value, "Instalação interrompida", ex.Message); diagnosticLog.AppendText(Environment.NewLine + ex.Message); report.Text = diagnosticLog.Text; }
        finally { SetBusy(false); }
    }
    private void DetectHardware()
    {
        try { cpuName = Wmi("Win32_Processor", "Name").FirstOrDefault() ?? cpuName; } catch { }
        try { gpuName = Wmi("Win32_VideoController", "Name").FirstOrDefault() ?? gpuName; } catch { }
        try { var drives = Wmi("Win32_DiskDrive", "Model"); diskCount = drives.Count; diskName = string.Join(" • ", drives); diskKnown = true; } catch { }
        try { cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total"); cpuCounter.NextValue(); } catch { cpuCounter?.Dispose(); cpuCounter = null; }
    }
    private static List<string> Wmi(string cls, string prop)
    {
        var result = new List<string>(); using var s = new ManagementObjectSearcher($"SELECT {prop} FROM {cls}"); using var collection = s.Get();
        foreach (ManagementObject item in collection) { using (item) { if (item[prop] is not null) result.Add(item[prop]!.ToString()!); } } return result;
    }
    private async Task RefreshStatsAsync()
    {
        if (sampling || closing) return; sampling = true;
        try
        {
            var stats = await Task.Run(() =>
            {
                float? c = null; try { if (cpuCounter != null) c = cpuCounter.NextValue(); } catch { }
                double? total = null, used = null;
                try { using var s = new ManagementObjectSearcher("SELECT TotalVisibleMemorySize, FreePhysicalMemory FROM Win32_OperatingSystem"); using var result = s.Get(); using var os = result.Cast<ManagementObject>().First(); total = Convert.ToDouble(os["TotalVisibleMemorySize"]) / 1048576; used = total - Convert.ToDouble(os["FreePhysicalMemory"]) / 1048576; } catch { }
                return (c, total, used);
            });
            if (closing) return;
            cpu.Text = stats.c.HasValue ? $"{stats.c:0}%" : "—"; cpuSub.Text = cpuName;
            ram.Text = stats.used.HasValue ? $"{stats.used:0.0} GB" : "—"; ramSub.Text = stats.total.HasValue ? $"de {stats.total:0.0} GB" : "Indisponível";
            gpu.Text = gpuName == "Indisponível" ? "—" : "Detectada"; gpuSub.Text = gpuName;
            disk.Text = diskKnown ? $"{diskCount} unidade(s)" : "—"; diskSub.Text = diskName;
            if (stats.c.HasValue) AddSample(cpuHistory, stats.c.Value);
            if (stats.total is > 0 && stats.used.HasValue) AddSample(ramHistory, (float)(stats.used.Value / stats.total.Value * 100));
            InvalidateTree(cpuChart); InvalidateTree(ramChart);
            bool complete = stats.c.HasValue && stats.used.HasValue;
            liveStatus.Text = complete ? "●  Monitoramento ativo" : "●  Monitoramento parcial"; liveStatus.ForeColor = complete ? Accent : Amber;
        }
        catch { if (!closing) { liveStatus.Text = "●  Leitura indisponível"; liveStatus.ForeColor = Amber; } }
        finally { sampling = false; if (closing) cpuCounter?.Dispose(); }
    }
    private static void AddSample(List<float> history, float v) { history.Add(Math.Clamp(v, 0, 100)); if (history.Count > 40) history.RemoveAt(0); }
    private static void Open(string file, string args = "") => Process.Start(new ProcessStartInfo(file, args) { UseShellExecute = true });
    private static void Elevated(string file, string args) => Process.Start(new ProcessStartInfo(file, args) { UseShellExecute = true, Verb = "runas" });
    private sealed record ToolItem(string Name, Action Action);
    private List<ToolItem> Tools()
    {
        var list = new List<ToolItem>();
        void Add(string n, Action a) => list.Add(new(n, a));
        void Link(string n, string file, string args = "") => Add(n, () => Open(file, args));
        void Admin(string n, string file, string args) => Add(n, () => Elevated(file, args));
        Add("Limpar temporários antigos", CleanTemp);
        Admin("Limpar cache DNS", "ipconfig", "/flushdns");
        Admin("Verificar disco do Windows", "chkdsk", $"{Path.GetPathRoot(Environment.SystemDirectory)!.TrimEnd('\\')} /scan");
        Admin("Verificar arquivos do Windows (SFC)", "sfc", "/verifyonly");
        Admin("Reparar arquivos do Windows (SFC)", "sfc", "/scannow");
        Admin("DISM: verificar integridade", "DISM", "/Online /Cleanup-Image /ScanHealth");
        Admin("DISM: reparar imagem", "DISM", "/Online /Cleanup-Image /RestoreHealth");
        Admin("Plano de energia equilibrado", "powercfg", "/setactive SCHEME_BALANCED");
        Admin("Plano de alto desempenho", "powercfg", "/setactive SCHEME_MIN");
        Admin("Relatório de bateria", "powercfg", "/batteryreport");
        Admin("Relatório de energia", "powercfg", "/energy");
        Add("Reset Winsock (reinício)", () => ConfirmRepair("Redefinir Winsock? Pode exigir reinicialização.", "netsh", "winsock reset"));
        Add("Reset TCP/IP (reinício)", () => ConfirmRepair("Redefinir TCP/IP? Configurações de rede personalizadas podem ser afetadas.", "netsh", "int ip reset"));
        foreach (var (name, file) in new (string, string)[] {
            ("Gerenciador de tarefas","taskmgr.exe"), ("Monitor de recursos","resmon.exe"), ("Monitor de desempenho","perfmon.exe"),
            ("Visualizador de eventos","eventvwr.msc"), ("Gerenciador de dispositivos","devmgmt.msc"), ("Diagnóstico DirectX","dxdiag.exe"),
            ("Informações do sistema","msinfo32.exe"), ("Diagnóstico de memória","mdsched.exe"), ("Limpeza de disco","cleanmgr.exe"), ("Otimizar unidades","dfrgui.exe"),
            ("Recursos opcionais","optionalfeatures.exe"), ("Programas instalados","appwiz.cpl"), ("Conexões de rede","ncpa.cpl"), ("Som","mmsys.cpl"),
            ("Propriedades do sistema","sysdm.cpl"), ("Firewall do Windows","wf.msc"), ("Serviços do Windows","services.msc"), ("Gerenciamento de disco","diskmgmt.msc"),
            ("Gerenciamento do computador","compmgmt.msc"), ("TPM","tpm.msc"), ("Certificados","certmgr.msc"), ("Política de grupo","gpedit.msc"),
            ("Política de segurança","secpol.msc"), ("Usuários e grupos","lusrmgr.msc"), ("Editor do registro","regedit.exe"),
            ("Proteção do sistema","SystemPropertiesProtection.exe"), ("Opções de desempenho","SystemPropertiesPerformance.exe")
        }) Link(name, file);
        foreach (var (name, uri) in new (string, string)[] {
            ("Modo de jogo","gaming-gamemode"), ("Aplicativos de inicialização","startupapps"), ("Configurações de armazenamento","storage"),
            ("Windows Update","windowsupdate"), ("Configurações de tela","display"), ("Configurações de áudio","sound"), ("Configurações de rede","network"),
            ("Configurações de aplicativos","appsfeatures"), ("Configurações de privacidade","privacy"), ("Notificações","notifications"),
            ("Configurações gráficas","display-advancedgraphics"), ("Configurações de energia","power")
        }) Link(name, "ms-settings:" + uri);
        Link("Segurança do Windows", "windowsdefender:"); Link("Histórico de confiabilidade", "perfmon.exe", "/rel");
        Add("Exportar inventário do PC", () => { using var d = new SaveFileDialog { Filter = "Texto (*.txt)|*.txt", FileName = "NexBoost-inventario.txt" }; if (d.ShowDialog(this) == DialogResult.OK) File.WriteAllText(d.FileName, $"CPU: {cpuName}\nGPU: {gpuName}\nDiscos: {diskName}"); });
        Add("Como identificar gargalos", () => MessageBox.Show(this, "Monitore CPU por núcleo, GPU, VRAM, RAM, temperaturas e frame-time durante o jogo. Uma leitura isolada não determina gargalo."));
        return list;
    }
    private void ConfirmRepair(string question, string file, string args)
    { if (MessageBox.Show(this, question, "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes) Elevated(file, args); }
    private void CleanTemp()
    {
        if (MessageBox.Show(this, "Remover arquivos comuns do diretório temporário do usuário que não foram modificados nos últimos dois dias? Arquivos em uso não serão removidos.", "Limpeza de temporários", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        int removed = 0, skipped = 0;
        foreach (var file in Directory.EnumerateFiles(Path.GetTempPath()))
        {
            try { var f = new FileInfo(file); if (f.LastWriteTime < DateTime.Now.AddDays(-2) && (f.Attributes & FileAttributes.ReparsePoint) == 0) { f.Delete(); removed++; } }
            catch { skipped++; }
        }
        MessageBox.Show(this, $"Removidos: {removed}\nIgnorados por erro ou bloqueio: {skipped}", "Limpeza concluída");
    }
    private void SafeBoost()
    {
        CleanTemp();
        if (MessageBox.Show(this, "Também limpar o cache DNS? Isso não aumenta FPS diretamente.", "Boost seguro", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes) Elevated("ipconfig", "/flushdns");
    }
    private void RunTool(string name, Action action)
    {
        if (busy || hunterInstalling) { MessageBox.Show(this, "Aguarde a verificação ou instalação terminar."); return; }
        try { action(); } catch (Exception ex) { MessageBox.Show(this, $"Não foi possível executar {name}.\n{ex.Message}", "NexBoost", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }
}
