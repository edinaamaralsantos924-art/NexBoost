using System.Diagnostics;

namespace NexBoost;

public sealed partial class MainForm
{
    private readonly TextBox hunterFilter = new(), hunterDetails = new();
    private readonly ListBox hunterList = new();
    private readonly ComboBox hunterSources = new();
    private readonly CheckBox hunterProblems = new();
    private readonly Label hunterStatus = new(), hunterCount = new(), preferredSource = new();
    private readonly Button hunterScan = new(), hunterSearch = new(), hunterMulti = new(), hunterCopy = new(), localInstall = new(), localRescan = new(), localExport = new();
    private DriverInventory? hunterInventory;
    private bool hunterLoaded, hunterLoading, hunterInstalling;

    private Control BuildDriverHunter()
    {
        var page = Grid(1, 3, Bg); Col(page, 100); Row(page, 58); Row(page, 50); FillRow(page);
        var header = Grid(3, 1, Bg); Col(header, 36); Col(header, 32); Col(header, 32); FillRow(header);
        StyleButton(hunterScan, "Detectar todo hardware", true); hunterScan.Click += async (_, _) => await LoadHunterAsync(); header.Controls.Add(hunterScan, 0, 0);
        StyleButton(localRescan, "Buscar no Windows"); localRescan.Click += async (_, _) => await RescanLocalAsync(); header.Controls.Add(localRescan, 1, 0);
        StyleButton(localInstall, "Instalar arquivo INF"); localInstall.Click += async (_, _) => await InstallInfAsync(); header.Controls.Add(localInstall, 2, 0);
        page.Controls.Add(header, 0, 0);
        StyleLabel(hunterStatus, 10, false, Muted, "Detecte os dispositivos; selecione um para localizar drivers em diversas fontes."); page.Controls.Add(hunterStatus, 0, 1);

        var columns = Grid(2, 1, Bg); Col(columns, 42); Col(columns, 58); FillRow(columns);
        var left = Surface(1, 5); Col(left, 100); Row(left, 34); Row(left, 38); Row(left, 34); Row(left, 28); FillRow(left);
        left.Controls.Add(Label("Dispositivos detectados", 14, true), 0, 0);
        hunterFilter.Dock = DockStyle.Fill; hunterFilter.PlaceholderText = "Pesquisar dispositivo ou ID…"; hunterFilter.BackColor = Bg; hunterFilter.ForeColor = Ink; hunterFilter.BorderStyle = BorderStyle.FixedSingle;
        hunterFilter.TextChanged += (_, _) => FilterInventory(); left.Controls.Add(hunterFilter, 0, 1);
        hunterProblems.Text = "Somente problemas"; hunterProblems.ForeColor = Ink; hunterProblems.Dock = DockStyle.Fill; hunterProblems.CheckedChanged += (_, _) => FilterInventory(); left.Controls.Add(hunterProblems, 0, 2);
        StyleLabel(hunterCount, 9, true, Muted, "Aguardando detecção"); left.Controls.Add(hunterCount, 0, 3);
        StyleList(hunterList); hunterList.HorizontalScrollbar = true; hunterList.SelectedIndexChanged += (_, _) => ShowSelectedDevice(); left.Controls.Add(hunterList, 0, 4);
        columns.Controls.Add(left, 0, 0);

        // A fixed-height right-hand surface inside a scrolling panel avoids clipped controls on smaller screens.
        var right = Surface(1, 10); Col(right, 100);
        Row(right, 32); Row(right, 118); Row(right, 40); Row(right, 32); Row(right, 34); Row(right, 46); Row(right, 46); Row(right, 48); Row(right, 46); Row(right, 40);
        right.Controls.Add(Label("Identificação e fontes", 14, true), 0, 0);
        StyleLog(hunterDetails); hunterDetails.WordWrap = true; hunterDetails.ScrollBars = ScrollBars.Vertical; hunterDetails.Margin = new Padding(0, 2, 0, 2); hunterDetails.Text = "Selecione um dispositivo na lista.";
        right.Controls.Add(hunterDetails, 0, 1);
        StyleLabel(preferredSource, 9, true, Accent, "Fonte sugerida: selecione um dispositivo"); right.Controls.Add(preferredSource, 0, 2);
        right.Controls.Add(Label("Fontes de pesquisa na internet", 10, true), 0, 3);
        hunterSources.DropDownStyle = ComboBoxStyle.DropDownList; hunterSources.Dock = DockStyle.Fill; hunterSources.BackColor = Bg; hunterSources.ForeColor = Ink; hunterSources.FlatStyle = FlatStyle.Flat;
        hunterSources.Items.AddRange(DriverHunter.Sources.Cast<object>().ToArray()); hunterSources.SelectedIndex = 0; right.Controls.Add(hunterSources, 0, 4);
        var row1 = Grid(2, 1, Card); Col(row1, 58); Col(row1, 42); FillRow(row1);
        StyleButton(hunterSearch, "Pesquisar pelo ID", true); hunterSearch.Click += (_, _) => SearchSelectedSource(); row1.Controls.Add(hunterSearch, 0, 0);
        row1.Controls.Add(ActionButton("Abrir site", (_, _) => OpenSelectedSource()), 1, 0); right.Controls.Add(row1, 0, 5);
        var row2 = Grid(2, 1, Card); Col(row2, 62); Col(row2, 38); FillRow(row2);
        StyleButton(hunterMulti, "Pesquisar 3 fontes"); hunterMulti.Click += (_, _) => SearchMultiple(); row2.Controls.Add(hunterMulti, 0, 0);
        StyleButton(hunterCopy, "Copiar ID"); hunterCopy.Click += (_, _) => CopySelectedId(); row2.Controls.Add(hunterCopy, 1, 0); right.Controls.Add(row2, 0, 6);
        right.Controls.Add(Label("Os sites abrem no navegador. Compare versão, fabricante e compatibilidade antes de instalar.", 9, false, Muted), 0, 7);
        var row3 = Grid(2, 1, Card); Col(row3, 50); Col(row3, 50); FillRow(row3);
        row3.Controls.Add(ActionButton("Gerenciador de dispositivos", (_, _) => RunTool("Gerenciador de dispositivos", () => Open("devmgmt.msc"))), 0, 0);
        row3.Controls.Add(ActionButton("Windows Update", (_, _) => SwitchPage("Windows Update")), 1, 0); right.Controls.Add(row3, 0, 8);
        StyleButton(localExport, "Backup de drivers instalados"); localExport.Click += async (_, _) => await BackupDriversAsync(); right.Controls.Add(localExport, 0, 9);
        columns.Controls.Add(ScrollPage(right, 518), 1, 0);
        page.Controls.Add(columns, 0, 2); UpdateHunterActions(); return page;
    }
    private async Task LoadHunterAsync()
    {
        if (hunterLoading || hunterInstalling) return;
        hunterLoading = true; hunterStatus.Text = "Detectando dispositivos e versões dos drivers instalados…"; hunterStatus.ForeColor = Blue; UpdateHunterActions();
        try
        {
            hunterInventory = await Task.Run(DriverHunter.Read);
            hunterLoaded = true;
            var count = hunterInventory.Devices.Count(d => d.ErrorCode > 0);
            hunterStatus.ForeColor = count > 0 || hunterInventory.Partial ? Amber : Accent;
            hunterStatus.Text = $"{hunterInventory.Devices.Count} dispositivo(s) • {count} com códigos de erro • {DriverHunter.Sources.Length} fontes online" + (hunterInventory.Partial ? " • leitura parcial" : "");
            FilterInventory();
        }
        catch (Exception ex)
        {
            hunterLoaded = false; hunterStatus.Text = "Falha ao detectar hardware: " + ex.Message; hunterStatus.ForeColor = Amber;
            hunterInventory = null; FilterInventory();
        }
        finally { hunterLoading = false; UpdateHunterActions(); }
    }
    private void FilterInventory()
    {
        var prior = hunterList.SelectedItem as HardwareDriver;
        hunterList.BeginUpdate();
        hunterList.Items.Clear();
        string q = hunterFilter.Text.Trim();
        var devices = hunterInventory?.Devices ?? new();
        foreach (var d in devices)
        {
            if (hunterProblems.Checked && d.ErrorCode <= 0) continue;
            if (q.Length > 0 && !(d.Name + " " + d.HardwareId + " " + d.Vendor + " " + d.DeviceClass).Contains(q, StringComparison.CurrentCultureIgnoreCase)) continue;
            hunterList.Items.Add(d);
        }
        hunterList.EndUpdate();
        hunterCount.Text = $"{hunterList.Items.Count} de {devices.Count} dispositivo(s)";
        if (prior != null && hunterList.Items.Contains(prior)) hunterList.SelectedItem = prior;
        else if (hunterList.Items.Count > 0) hunterList.SelectedIndex = 0;
        else ShowSelectedDevice();
    }
    private void ShowSelectedDevice()
    {
        if (hunterList.SelectedItem is not HardwareDriver d || hunterInventory is null)
        {
            hunterDetails.Text = "Selecione um dispositivo na lista."; preferredSource.Text = "Fonte sugerida: —"; UpdateHunterActions(); return;
        }
        string Display(string text) => string.IsNullOrWhiteSpace(text) ? "Não informado" : text;
        hunterDetails.Text = $"{d.Name}\r\nEstado: {d.State}\r\nFabricante: {Display(d.Vendor)}\r\nID de hardware: {Display(d.HardwareId)}\r\nVersão atual: {Display(d.Version)}\r\nFornecedor: {Display(d.Provider)}\r\nINF: {Display(d.Inf)}\r\nAssinatura informada: {(d.Signed is true ? "Sim" : d.Signed is false ? "Não" : "Indisponível")}";
        var vendor = DriverHunter.Preferred(d, hunterInventory);
        var oem = DriverHunter.Oem(hunterInventory);
        preferredSource.Text = vendor == null ? "Fonte sugerida: Microsoft Update Catalog" : "Fonte sugerida: " + vendor.Name;
        if (oem != null && oem != vendor) preferredSource.Text += " • OEM: " + oem.Name;
        if (vendor != null) hunterSources.SelectedItem = vendor;
        else hunterSources.SelectedIndex = 0;
        UpdateHunterActions();
    }
    private void UpdateHunterActions()
    {
        bool ready = !hunterLoading && !hunterInstalling;
        var device = hunterList.SelectedItem as HardwareDriver;
        hunterScan.Enabled = ready; localRescan.Enabled = ready && !busy; localInstall.Enabled = ready && !busy; localExport.Enabled = ready && !busy;
        hunterSearch.Enabled = ready && device != null; hunterMulti.Enabled = ready && device != null; hunterCopy.Enabled = ready && !string.IsNullOrEmpty(device?.HardwareId);
    }
    private void OpenSelectedSource()
    {
        if (hunterSources.SelectedItem is not DriverSource source) return;
        try
        {
            string url = source.Url.EndsWith("q=", StringComparison.Ordinal) ? source.Url[..^2].TrimEnd('?', '/') : source.Url;
            if (source.Domain == "catalog.update.microsoft.com") url = "https://www.catalog.update.microsoft.com/";
            Open(url);
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Abrir fonte"); }
    }
    private void SearchSelectedSource()
    {
        if (hunterSources.SelectedItem is not DriverSource source || hunterList.SelectedItem is not HardwareDriver device || hunterInventory is null) return;
        try { Open(DriverHunter.SearchUrl(source, device, hunterInventory)); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Pesquisa"); }
    }
    private void SearchMultiple()
    {
        if (hunterList.SelectedItem is not HardwareDriver device || hunterInventory is null) return;
        // The action opens exactly three tabs, using a hardware model ID, never the instance ID/serial.
        var sources = new[] { DriverHunter.Sources[0], DriverHunter.Preferred(device, hunterInventory) ?? DriverHunter.Sources[2], DriverHunter.Sources[1] };
        if (MessageBox.Show(this, "Abrir 3 pesquisas no navegador usando o ID do hardware (ou o modelo quando o ID estiver indisponível)?\n\n" + string.Join("\n", sources.Select(s => "• " + s.Name)), "Pesquisa em várias fontes", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try { foreach (var source in sources) Open(DriverHunter.SearchUrl(source, device, hunterInventory)); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Pesquisa"); }
    }
    private void CopySelectedId()
    {
        if (hunterList.SelectedItem is not HardwareDriver device || string.IsNullOrEmpty(device.HardwareId)) return;
        try { Clipboard.SetText(device.HardwareId); hunterStatus.Text = "ID de hardware copiado."; }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Copiar ID"); }
    }
    private async Task RescanLocalAsync()
    {
        if (!await RunPnPUtilAsync("Procurando alterações de hardware no Windows", new[] { "/scan-devices" })) return;
        await LoadHunterAsync();
    }
    private async Task InstallInfAsync()
    {
        using var d = new OpenFileDialog { Filter = "Pacote de driver (*.inf)|*.inf", Title = "Selecione o INF extraído de uma fonte confiável", CheckFileExists = true, Multiselect = false };
        if (d.ShowDialog(this) != DialogResult.OK) return;
        if (!string.Equals(Path.GetExtension(d.FileName), ".inf", StringComparison.OrdinalIgnoreCase)) return;
        if (MessageBox.Show(this, $"Adicionar e instalar este pacote?\n\n{d.FileName}\n\nUse um pacote oficial, extraído e compatível. O Windows verifica as políticas de assinatura e compatibilidade; não serão forçadas substituições nem desativadas proteções. Faça backup dos seus arquivos.", "Confirmar instalação INF", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        if (await RunPnPUtilAsync("Instalando pacote INF", new[] { "/add-driver", Path.GetFullPath(d.FileName), "/install" }))
            await LoadHunterAsync();
    }
    private async Task BackupDriversAsync()
    {
        using var d = new FolderBrowserDialog { Description = "Escolha uma pasta de destino para o backup dos drivers de terceiros." };
        if (d.ShowDialog(this) != DialogResult.OK) return;
        await RunPnPUtilAsync("Exportando drivers de terceiros", new[] { "/export-driver", "*", d.SelectedPath });
    }
    private async Task<bool> RunPnPUtilAsync(string title, string[] arguments)
    {
        if (busy || hunterInstalling || hunterLoading) { MessageBox.Show(this, "Aguarde a operação atual."); return false; }
        hunterInstalling = true; UpdateHunterActions(); SetBusy(true); hunterStatus.Text = title + "…"; hunterStatus.ForeColor = Blue;
        try
        {
            // Only invoke the trusted Windows executable; never interpolate URLs or downloaded script text.
            string executable = Path.Combine(Environment.SystemDirectory, "pnputil.exe");
            var info = new ProcessStartInfo(executable) { UseShellExecute = true, Verb = "runas" };
            foreach (string arg in arguments) info.ArgumentList.Add(arg);
            using var process = Process.Start(info) ?? throw new InvalidOperationException("Não foi possível iniciar o PnPUtil.");
            await process.WaitForExitAsync();
            bool ok = process.ExitCode == 0 || process.ExitCode == 3010;
            hunterStatus.ForeColor = ok ? Accent : Amber;
            hunterStatus.Text = ok ? (process.ExitCode == 3010 ? "Operação concluída; reinicialização necessária." : "Windows concluiu a operação. Confirme o estado do dispositivo na nova detecção.") : $"PnPUtil retornou código {process.ExitCode}. Nenhuma instalação foi confirmada.";
            MessageBox.Show(this, hunterStatus.Text, title, MessageBoxButtons.OK, ok ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            return ok;
        }
        catch (Exception ex) { hunterStatus.ForeColor = Amber; hunterStatus.Text = "Operação não concluída: " + ex.Message; MessageBox.Show(this, hunterStatus.Text, title); return false; }
        finally { hunterInstalling = false; SetBusy(false); UpdateHunterActions(); }
    }
}
