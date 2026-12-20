using System.Diagnostics;
using System.Management;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace NexBoost;

public sealed class MainForm : Form
{
    private readonly Color bg = Color.FromArgb(12, 15, 22);
    private readonly Color sidebarColor = Color.FromArgb(9, 12, 18);
    private readonly Color card = Color.FromArgb(22, 27, 37);
    private readonly Color card2 = Color.FromArgb(27, 33, 44);
    private readonly Color green = Color.FromArgb(35, 226, 139);
    private readonly Color gold = Color.FromArgb(242, 184, 67);
    private readonly Color muted = Color.FromArgb(151, 162, 180);
    private readonly Label cpu = new(), ram = new(), gpu = new(), disk = new(), state = new();
    private readonly TextBox log = new();
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 2000 };
    private readonly List<float> cpuHistory = new();
    private readonly List<float> ramHistory = new();
    private PerformanceCounter? cpuCounter;
    private string cpuName = "Detectando processador...";
    private string gpuName = "Detectando placa de vídeo...";
    private TabControl pages = new();
    private Label cpuSub = new(), ramSub = new(), gpuSub = new(), diskSub = new();
    private Panel cpuChart = new(), ramChart = new();

    public MainForm()
    {
        Text = "NEXBOOST — Ultimate PC Optimizer";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1440, 900);
        MinimumSize = new Size(1050, 720);
        BackColor = bg;
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 9.5f);
        DoubleBuffered = true;
        BuildUi();
        DetectHardware();
        timer.Tick += (_, _) => RefreshStats();
        timer.Start();
        RefreshStats();
    }

    private Label MakeLabel(string text, int size, bool bold = false, Color? color = null) =>
        new() { Text = text, AutoSize = false, ForeColor = color ?? Color.White,
            Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
            TextAlign = ContentAlignment.MiddleLeft, UseCompatibleTextRendering = true };

    private Button MakeButton(string text, bool primary = false)
    {
        var b = new Button { Text = text, Height = 43, Dock = DockStyle.Top, FlatStyle = FlatStyle.Flat,
            BackColor = primary ? green : sidebarColor, ForeColor = primary ? Color.FromArgb(8,18,18) : Color.FromArgb(211,220,232),
            Font = new Font("Segoe UI Semibold", 9.5f), TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(15,0,4,0), Margin = new Padding(0,4,0,4), Cursor = Cursors.Hand };
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(65,240,160) : card2;
        return b;
    }

    private void BuildUi()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = bg, Margin = Padding.Empty };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 218));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(root);

        var sidebar = new Panel { Dock = DockStyle.Fill, BackColor = sidebarColor, Padding = new Padding(16,20,16,14) };
        root.Controls.Add(sidebar,0,0);
        var logo = MakeLabel("NEXBOOST", 24, true, green); logo.Dock = DockStyle.Top; logo.Height = 42; sidebar.Controls.Add(logo);
        var tagline = MakeLabel("ULTIMATE PC OPTIMIZER", 8, true, muted); tagline.Dock = DockStyle.Top; tagline.Height = 22; sidebar.Controls.Add(tagline);
        var nav = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 280, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(0,25,0,0), BackColor = sidebarColor };
        sidebar.Controls.Add(nav);
        var navItems = new[] { ("▦   Visão geral",0), ("✦   Otimizações",1), ("⌁   Diagnóstico",2), ("▤   Relatórios",3) };
        foreach (var (label,index) in navItems)
        {
            var b = MakeButton(label,index==0); b.Width=184; b.Height=46;
            b.Click += (_,_) => { pages.SelectedIndex=index; foreach(Control c in nav.Controls) if(c is Button bt) bt.BackColor=sidebarColor; b.BackColor=card2; };
            nav.Controls.Add(b);
        }
        var sideBottom = new Panel { Dock = DockStyle.Bottom, Height = 76, BackColor = Color.FromArgb(17,30,38), Padding = new Padding(10) };
        var local = MakeLabel("●  FERRAMENTAS LOCAIS\n   Executadas no seu PC", 9, true, green); local.Dock=DockStyle.Fill; sideBottom.Controls.Add(local); sidebar.Controls.Add(sideBottom);

        var main = new TableLayoutPanel { Dock=DockStyle.Fill, BackColor=bg, Padding=new Padding(20,16,20,16), ColumnCount=1, RowCount=2 };
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100)); main.RowStyles.Add(new RowStyle(SizeType.Absolute,88)); main.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        root.Controls.Add(main,1,0);
        var header = new TableLayoutPanel { Dock=DockStyle.Top, Height=88, ColumnCount=2, BackColor=bg };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        main.Controls.Add(header,0,0);
        var heading = new Panel { Dock=DockStyle.Fill };
        var title=MakeLabel("Seu PC, sob controle.",25,true); title.Dock=DockStyle.Top; title.Height=42; heading.Controls.Add(title);
        state.Text="●  INICIANDO MONITORAMENTO"; state.ForeColor=green; state.Font=new Font("Segoe UI", 9, FontStyle.Bold); state.Dock=DockStyle.Top; state.Height=27; heading.Controls.Add(state);
        header.Controls.Add(heading,0,0);
        var actions = new FlowLayoutPanel { Dock=DockStyle.Fill, FlowDirection=FlowDirection.LeftToRight, WrapContents=false, Padding=new Padding(0,12,0,0), AutoSize=true };
        var refresh=new Button { Text="↻  Atualizar", Width=112, Height=40, BackColor=card2, ForeColor=Color.White, FlatStyle=FlatStyle.Flat, Margin=new Padding(5) };
        refresh.FlatAppearance.BorderColor=Color.FromArgb(52,65,82); refresh.Click+=(_,_)=>RefreshStats();
        var boost=new Button { Text="⚡  BOOST SEGURO", Width=155, Height=40, BackColor=green, ForeColor=Color.FromArgb(7,20,16), FlatStyle=FlatStyle.Flat, Font=new Font("Segoe UI", 9, FontStyle.Bold), Margin=new Padding(5) };
        boost.Click+=(_,_)=>SafeBoost(); actions.Controls.Add(refresh); actions.Controls.Add(boost); header.Controls.Add(actions,1,0);

        pages = new TabControl { Dock=DockStyle.Fill, Appearance=TabAppearance.FlatButtons, ItemSize=new Size(0,1), SizeMode=TabSizeMode.Fixed, Padding=new Point(0,0) };
        pages.Multiline=true; main.Controls.Add(pages,0,1);
        var dashboard=new TabPage("Dashboard") { BackColor=bg, Padding=new Padding(0) };
        var tweaks=new TabPage("Otimizações") { BackColor=bg, Padding=new Padding(0) };
        var diagnostics=new TabPage("Diagnóstico") { BackColor=bg, Padding=new Padding(0) };
        var reports=new TabPage("Relatórios") { BackColor=bg, Padding=new Padding(0) };
        pages.TabPages.AddRange(new[]{dashboard,tweaks,diagnostics,reports});

        var dash = new TableLayoutPanel { Dock=DockStyle.Fill, ColumnCount=4, RowCount=3, BackColor=bg, Padding=new Padding(0,10,0,0) };
        for(int i=0;i<4;i++) dash.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,25));
        dash.RowStyles.Add(new RowStyle(SizeType.Absolute,145));
        dash.RowStyles.Add(new RowStyle(SizeType.Percent,58));
        dash.RowStyles.Add(new RowStyle(SizeType.Percent,42));
        dashboard.Controls.Add(dash);
        dash.Controls.Add(MetricCard("PROCESSADOR  /  CPU",cpu,cpuSub,green,"Uso atual do processador"),0,0);
        dash.Controls.Add(MetricCard("MEMÓRIA  /  RAM",ram,ramSub,gold,"Memória física em uso"),1,0);
        dash.Controls.Add(MetricCard("PLACA DE VÍDEO  /  GPU",gpu,gpuSub,Color.FromArgb(100,170,255),"Dispositivo detectado"),2,0);
        dash.Controls.Add(MetricCard("ARMAZENAMENTO",disk,diskSub,Color.FromArgb(183,135,255),"Unidades conectadas"),3,0);

        var charts = new TableLayoutPanel { Dock=DockStyle.Fill, ColumnCount=2, RowCount=1, BackColor=bg };
        charts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50)); charts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
        cpuChart=ChartCard("ATIVIDADE DA CPU","Uso do processador ao longo do tempo",cpuHistory,green);
        ramChart=ChartCard("USO DA MEMÓRIA","Consumo de RAM ao longo do tempo",ramHistory,gold);
        charts.Controls.Add(cpuChart,0,0); charts.Controls.Add(ramChart,1,0); dash.Controls.Add(charts,0,1); dash.SetColumnSpan(charts,4);

        var overview=InfoCard("RESUMO DO SISTEMA");
        var info=MakeLabel("Hardware identificado pelo Windows\n\nCPU  •  "+cpuName+"\n\nGPU  •  "+gpuName+"\n\nDiscos  •  Aguardando leitura",10,false,muted);
        info.Dock=DockStyle.Fill; info.Padding=new Padding(15,5,10,10); overview.Controls.Add(info); dash.Controls.Add(overview,0,2); dash.SetColumnSpan(overview,2);
        var alerts=InfoCard("RECOMENDAÇÕES E ALERTAS");
        var alertText=MakeLabel("•  Leituras de sensores dependem do hardware e dos drivers.\n•  Saúde SMART será exibida somente quando houver dados confiáveis.\n•  Evite desativar serviços essenciais do Windows.",9,false,muted);
        alertText.Dock=DockStyle.Fill; alertText.Padding=new Padding(15,5,10,10); alerts.Controls.Add(alertText); dash.Controls.Add(alerts,2,2); dash.SetColumnSpan(alerts,2);

        var toolsFlow=new FlowLayoutPanel { Dock=DockStyle.Fill, AutoScroll=true, BackColor=bg, Padding=new Padding(8) };
        tweaks.Controls.Add(toolsFlow);
        foreach(var item in Tools())
        {
            var btn=new Button { Text=item.Name, Width=230, Height=48, Margin=new Padding(7), BackColor=card, ForeColor=Color.White, FlatStyle=FlatStyle.Flat, Font=new Font("Segoe UI",9), Cursor=Cursors.Hand };
            btn.FlatAppearance.BorderColor=Color.FromArgb(45,55,70); btn.Click+=(_,_)=>RunTool(item.Name,item.Action); toolsFlow.Controls.Add(btn);
        }

        var diagLayout=new TableLayoutPanel { Dock=DockStyle.Fill, RowCount=2, ColumnCount=1, BackColor=bg, Padding=new Padding(4,12,4,4) };
        diagLayout.RowStyles.Add(new RowStyle(SizeType.Absolute,55)); diagLayout.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        var diagButton=new Button { Text="▶  EXECUTAR DIAGNÓSTICO COMPLETO", Dock=DockStyle.Fill, BackColor=green, ForeColor=Color.Black, FlatStyle=FlatStyle.Flat, Font=new Font("Segoe UI", 10, FontStyle.Bold) };
        diagButton.Click+=(_,_)=>RunDiagnostics(); diagLayout.Controls.Add(diagButton,0,0);
        log.Dock=DockStyle.Fill; log.Multiline=true; log.ReadOnly=true; log.ScrollBars=ScrollBars.Vertical; log.BackColor=card; log.ForeColor=Color.FromArgb(220,230,240); log.BorderStyle=BorderStyle.FixedSingle; log.Font=new Font("Consolas",10); diagLayout.Controls.Add(log,0,1); diagnostics.Controls.Add(diagLayout);

        var report=new TextBox { Dock=DockStyle.Fill, Multiline=true, ReadOnly=true, ScrollBars=ScrollBars.Both, BackColor=card, ForeColor=Color.White, BorderStyle=BorderStyle.FixedSingle, Font=new Font("Consolas",10), Text="Execute o diagnóstico para gerar um relatório." };
        var save=new Button { Text="SALVAR RELATÓRIO", Dock=DockStyle.Bottom, Height=46, BackColor=green, ForeColor=Color.Black, FlatStyle=FlatStyle.Flat };
        save.Click+=(_,_)=>{using var d=new SaveFileDialog{Filter="TXT|*.txt",FileName="NexBoost-relatorio.txt"};if(d.ShowDialog()==DialogResult.OK)File.WriteAllText(d.FileName,report.Text);};
        reports.Controls.Add(report); reports.Controls.Add(save);
    }

    private Panel MetricCard(string heading,Label value,Label sub,Color accent,string hint)
    {
        var p=new Panel{Dock=DockStyle.Fill,BackColor=card,Margin=new Padding(6),Padding=new Padding(15)};
        var h=MakeLabel(heading,8,true,muted); h.Dock=DockStyle.Top; h.Height=24; p.Controls.Add(h);
        value.Dock=DockStyle.Top; value.Height=43; value.Font=new Font("Segoe UI", 20, FontStyle.Bold); value.ForeColor=accent; value.AutoEllipsis=true; p.Controls.Add(value);
        sub.Dock=DockStyle.Fill; sub.Font=new Font("Segoe UI",8.5f); sub.ForeColor=muted; sub.AutoEllipsis=true; p.Controls.Add(sub);
        sub.Text=hint; return p;
    }

    private Panel InfoCard(string heading)
    {
        var p=new Panel{Dock=DockStyle.Fill,BackColor=card,Margin=new Padding(6),Padding=new Padding(15)};
        var h=MakeLabel(heading,9,true,Color.White); h.Dock=DockStyle.Top; h.Height=30; p.Controls.Add(h); return p;
    }

    private Panel ChartCard(string heading,string subtitle,List<float> values,Color accent)
    {
        var p=InfoCard(heading);
        var sub=MakeLabel(subtitle,8,false,muted); sub.Dock=DockStyle.Top; sub.Height=23; p.Controls.Add(sub);
        var chart=new Panel{Dock=DockStyle.Fill,BackColor=card}; chart.Paint+=(_,e)=>DrawChart(e.Graphics,chart.ClientRectangle,values,accent);
        p.Controls.Add(chart); return p;
    }

    private void DrawChart(Graphics g,Rectangle bounds,List<float> values,Color accent)
    {
        if(bounds.Width<20||bounds.Height<20)return;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using var gridPen=new Pen(Color.FromArgb(43,52,66),1);
        for(int i=1;i<=3;i++){float y=i*bounds.Height/4f;g.DrawLine(gridPen,8,y,bounds.Width-8,y);}
        if(values.Count<2)return;
        var pts=new PointF[values.Count];
        for(int i=0;i<values.Count;i++)pts[i]=new PointF(8+i*(bounds.Width-16f)/(values.Count-1),bounds.Height-8-Math.Clamp(values[i],0,100)*(bounds.Height-16f)/100f);
        using var pen=new Pen(accent,2.4f); g.DrawLines(pen,pts);
    }

    private void DetectHardware()
    {
        try{cpuName=Wmi("Win32_Processor","Name").FirstOrDefault()??cpuName;}catch{}
        try{gpuName=Wmi("Win32_VideoController","Name").FirstOrDefault()??gpuName;}catch{}
        try{cpuCounter=new PerformanceCounter("Processor","% Processor Time","_Total");cpuCounter.NextValue();}catch{}
    }

    private static List<string> Wmi(string cls,string prop)
    {
        var values=new List<string>(); using var search=new ManagementObjectSearcher($"SELECT {prop} FROM {cls}");
        foreach(ManagementObject item in search.Get())if(item[prop]!=null)values.Add(item[prop]!.ToString()!); return values;
    }

    private void RefreshStats()
    {
        try
        {
            float c=cpuCounter?.NextValue()??0;
            using var search=new ManagementObjectSearcher("SELECT TotalVisibleMemorySize,FreePhysicalMemory FROM Win32_OperatingSystem");
            var os=search.Get().Cast<ManagementObject>().First();
            double total=Convert.ToDouble(os["TotalVisibleMemorySize"])/1024/1024;
            double free=Convert.ToDouble(os["FreePhysicalMemory"])/1024/1024;
            double used=total-free; double pct=total>0?used/total*100:0;
            cpu.Text=$"{c:0}%"; cpuSub.Text=cpuName;
            ram.Text=$"{used:0.0} GB"; ramSub.Text=$"de {total:0.0} GB  •  {pct:0}% em uso";
            gpu.Text=ShortName(gpuName,25); gpuSub.Text=gpuName;
            var drives=Wmi("Win32_DiskDrive","Model");
            disk.Text=$"{drives.Count} unidade(s)"; diskSub.Text=drives.Count>0?string.Join(" • ",drives.Take(2).Select(x=>ShortName(x,28))):"Nenhuma unidade identificada";
            cpuHistory.Add(Math.Clamp(c,0,100)); ramHistory.Add((float)Math.Clamp(pct,0,100));
            if(cpuHistory.Count>40)cpuHistory.RemoveAt(0); if(ramHistory.Count>40)ramHistory.RemoveAt(0);
            cpuChart.Invalidate(); ramChart.Invalidate();
            state.Text="●  MONITORAMENTO ATIVO     "+DateTime.Now.ToString("HH:mm:ss"); state.ForeColor=green;
        }
        catch(Exception ex){state.Text="●  LEITURA PARCIAL: "+ShortName(ex.Message,65);state.ForeColor=gold;}
    }

    private static string ShortName(string s,int max)=>string.IsNullOrWhiteSpace(s)? "Indisponível":s.Length<=max?s:s[..(max-1)]+"…";

    private sealed record ToolItem(string Name,Action Action);
    private List<ToolItem> Tools()
    {
        var list=new List<ToolItem>(); void Add(string n,Action a)=>list.Add(new ToolItem(n,a));
        void Open(string file,string args="")=>Add("Abrir "+file,()=>Process.Start(new ProcessStartInfo(file,args){UseShellExecute=true}));
        Add("Limpar temporários antigos",CleanTemp);
        Add("Limpar cache DNS",()=>Elevated("ipconfig","/flushdns"));
        Add("Reset Winsock",()=>Elevated("netsh","winsock reset"));
        Add("Reset TCP/IP",()=>Elevated("netsh","int ip reset"));
        Add("Verificar disco C:",()=>Elevated("chkdsk","C: /scan"));
        Add("Verificar arquivos Windows (SFC)",()=>Elevated("sfc","/scannow"));
        Add("DISM ScanHealth",()=>Elevated("DISM","/Online /Cleanup-Image /ScanHealth"));
        Add("DISM RestoreHealth",()=>Elevated("DISM","/Online /Cleanup-Image /RestoreHealth"));
        Add("Otimizar unidade C:",()=>Elevated("powershell","-NoProfile -Command \"Optimize-Volume -DriveLetter C -Verbose\""));
        Add("Plano equilibrado",()=>Elevated("powercfg","/setactive SCHEME_BALANCED"));
        Add("Alto desempenho",()=>Elevated("powercfg","/setactive SCHEME_MIN"));
        Add("Relatório de bateria",()=>Elevated("powercfg","/batteryreport"));
        Add("Relatório de energia",()=>Elevated("powercfg","/energy"));
        Add("Contar desligamentos inesperados",CountUnexpected);
        string[] apps={"taskmgr.exe","resmon.exe","perfmon.exe","eventvwr.msc","devmgmt.msc","dxdiag.exe","msinfo32.exe","mdsched.exe","cleanmgr.exe","dfrgui.exe","optionalfeatures.exe","appwiz.cpl","ncpa.cpl","mmsys.cpl","sysdm.cpl","wf.msc","services.msc","diskmgmt.msc","compmgmt.msc","tpm.msc","certmgr.msc","gpedit.msc","secpol.msc","lusrmgr.msc","regedit.exe","SystemPropertiesProtection.exe","SystemPropertiesPerformance.exe"};
        foreach(var app in apps)Open(app);
        string[] settings={"ms-settings:gaming-gamemode","ms-settings:startupapps","ms-settings:storage","ms-settings:windowsupdate","ms-settings:display","ms-settings:sound","ms-settings:network","ms-settings:appsfeatures","ms-settings:privacy","ms-settings:notifications","ms-settings:display-advancedgraphics","ms-settings:power"};
        foreach(var uri in settings)Add("Configurações: "+uri.Replace("ms-settings:",""),()=>Process.Start(new ProcessStartInfo(uri){UseShellExecute=true}));
        Add("Abrir Segurança do Windows",()=>Process.Start(new ProcessStartInfo("windowsdefender:"){UseShellExecute=true}));
        Add("Exportar inventário do PC",()=>{var txt=$"CPU: {cpuName}\nGPU: {gpuName}\nDiscos: {string.Join(", ",Wmi("Win32_DiskDrive","Model"))}";File.WriteAllText(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop),"NexBoost-inventario.txt"),txt);MessageBox.Show("Inventário salvo na Área de Trabalho.");});
        Add("Ver gargalo estimado",()=>MessageBox.Show("Para identificar gargalo com precisão, monitore durante o jogo: uso por núcleo da CPU, GPU, VRAM, RAM, temperaturas, FPS e frame-time. Uma leitura isolada não permite recomendar upgrade confiável."));
        Add("Teste de memória do Windows",()=>Process.Start("mdsched.exe"));
        Add("Abrir histórico de confiabilidade",()=>Process.Start(new ProcessStartInfo("perfmon.exe","/rel"){UseShellExecute=true}));
        Add("Abrir visualizador de eventos",()=>Process.Start("eventvwr.msc"));
        return list;
    }

    private static void CleanTemp()
    {
        int removed=0;
        foreach(var path in new[]{Path.GetTempPath(),Environment.GetEnvironmentVariable("TEMP")??""}.Distinct())
        {
            if(!Directory.Exists(path))continue;
            foreach(var file in Directory.EnumerateFiles(path))try{var info=new FileInfo(file);if(info.LastWriteTime<DateTime.Now.AddDays(-2)){info.Delete();removed++;}}catch{}
        }
        MessageBox.Show($"Arquivos temporários antigos removidos: {removed}");
    }

    private static void Elevated(string file,string args)=>Process.Start(new ProcessStartInfo(file,args){UseShellExecute=true,Verb="runas"});

    private void SafeBoost()
    {
        if(MessageBox.Show("Executar limpeza conservadora de temporários antigos e limpeza de cache DNS?\nNenhum antivírus, firewall, atualização ou serviço essencial será desativado.","NEXBOOST Boost Seguro",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
        CleanTemp(); try{Elevated("ipconfig","/flushdns");}catch(Exception ex){MessageBox.Show(ex.Message);}
    }

    private void RunTool(string name,Action action)
    {
        try{action();}catch(Exception ex){MessageBox.Show($"Não foi possível executar: {name}\n\n{ex.Message}\n\nO Windows pode exigir permissão de administrador ou não oferecer essa ferramenta nesta edição.","NEXBOOST — Erro explicado",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
    }

    private void RunDiagnostics()
    {
        var lines=new List<string>{"NEXBOOST — DIAGNÓSTICO",DateTime.Now.ToString(),"CPU: "+cpuName,"GPU: "+gpuName,"Discos:"};
        try{using var s=new ManagementObjectSearcher("SELECT Model,Status,Size FROM Win32_DiskDrive");foreach(ManagementObject d in s.Get())lines.Add($"{d["Model"]} | Estado WMI: {d["Status"]} | {Convert.ToDouble(d["Size"]??0)/1e9:0.0} GB");}
        catch(Exception ex){lines.Add("Erro ao ler discos: "+ex.Message);}
        lines.Add("SMART: percentual de saúde só é exibido se o controlador/fabricante disponibilizar atributo confiável.");
        lines.Add("Temperatura/uso da GPU: depende do driver e dos sensores expostos.");
        lines.Add("Desligamentos inesperados: "+UnexpectedCount()); log.Text=string.Join(Environment.NewLine,lines); pages.SelectedIndex=2;
    }

    private string UnexpectedCount()
    {
        try{using var events=new EventLog("System");var since=DateTime.Now.AddDays(-365);int count=events.Entries.Cast<EventLogEntry>().Count(e=>e.TimeGenerated>=since&&((e.Source=="Microsoft-Windows-Kernel-Power"&&e.InstanceId==41)||(e.Source=="EventLog"&&e.InstanceId==6008)));return count+" evento(s) 41/6008 nos últimos 365 dias. Isso indica desligamento inesperado, não prova que o botão foi segurado.";}
        catch(Exception ex){return "Não foi possível ler eventos: "+ex.Message;}
    }
    private void CountUnexpected()=>MessageBox.Show(UnexpectedCount(),"NEXBOOST — Histórico de desligamentos");
}
