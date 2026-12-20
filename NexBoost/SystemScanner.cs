using System.Diagnostics.Eventing.Reader;
using System.Management;
using System.Runtime.InteropServices;

namespace NexBoost;

internal sealed record ScanProgress(int Percent, string Title, string Detail);
internal sealed record DriverOffer(string Id, int Revision, string Title)
{
    public override string ToString() => Title;
}
internal sealed record ScanResult(List<string> DeviceIssues, List<DriverOffer> Offers, bool DeviceScanOk, bool UpdateScanOk, int Warnings, string Report);
internal sealed record InstallResult(string Headline, int Errors, bool Reboot, string Report);

internal static class SystemScanner
{
    public static ScanResult Scan(IProgress<ScanProgress> progress)
    {
        var lines = new List<string> { "NEXBOOST — DIAGNÓSTICO", DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"), "" };
        var issues = new List<string>(); var offers = new List<DriverOffer>();
        int warnings = 0; bool deviceOk = false, updateOk = false;
        progress.Report(new(5, "Verificando dispositivos", "Lendo os códigos de erro do Gerenciador de Dispositivos…"));
        lines.Add("DISPOSITIVOS E DRIVERS INSTALADOS");
        try
        {
            using var search = new ManagementObjectSearcher("SELECT Name, PNPDeviceID, ConfigManagerErrorCode FROM Win32_PnPEntity WHERE ConfigManagerErrorCode <> 0");
            using var result = search.Get();
            foreach (ManagementObject d in result)
            {
                using (d)
                {
                    int code = Convert.ToInt32(d["ConfigManagerErrorCode"]);
                    string name = Convert.ToString(d["Name"]) ?? Convert.ToString(d["PNPDeviceID"]) ?? "Dispositivo desconhecido";
                    string issue = $"{name} | Código {code}: {DeviceMessage(code)}";
                    issues.Add(issue); lines.Add("• " + issue);
                }
            }
            deviceOk = true;
            if (issues.Count == 0) lines.Add("Nenhum código de erro PnP encontrado.");
        }
        catch (Exception ex) { warnings++; lines.Add("Verificação PnP incompleta: " + ex.Message); }
        lines.Add("Um código de erro não significa necessariamente driver defeituoso. Pode indicar hardware, dispositivo desativado ou configuração.");
        lines.Add("");

        progress.Report(new(30, "Verificando armazenamento", "Consultando as unidades e os estados informados pelo Windows…"));
        lines.Add("ARMAZENAMENTO");
        try
        {
            using var search = new ManagementObjectSearcher("SELECT Model, Status, Size FROM Win32_DiskDrive");
            using var result = search.Get();
            if (result.Count == 0) { warnings++; lines.Add("Nenhuma unidade informada."); }
            foreach (ManagementObject d in result)
            {
                using (d)
                {
                    string status = Convert.ToString(d["Status"]) ?? "Não informado";
                    lines.Add($"{d["Model"]} | {Convert.ToDouble(d["Size"] ?? 0) / 1e9:0.0} GB | Estado WMI: {status}");
                    if (!status.Equals("OK", StringComparison.OrdinalIgnoreCase)) warnings++;
                }
            }
        }
        catch (Exception ex) { warnings++; lines.Add("Leitura das unidades incompleta: " + ex.Message); }
        lines.Add("O estado WMI não é um teste SMART completo nem um percentual de saúde.");
        lines.Add("");

        progress.Report(new(55, "Verificando eventos do Windows", "Consultando registros recentes de desligamentos inesperados…"));
        lines.Add("EVENTOS DO SISTEMA (últimos 30 dias)");
        try
        {
            var q = new EventLogQuery("System", PathType.LogName, "*[System[TimeCreated[timediff(@SystemTime) <= 2592000000] and ((EventID=41 and Provider[@Name='Microsoft-Windows-Kernel-Power']) or (EventID=6008 and Provider[@Name='EventLog']))]]") { ReverseDirection = true };
            using var reader = new EventLogReader(q); int count = 0;
            while (true) { using var record = reader.ReadEvent(); if (record is null) break; count++; }
            lines.Add($"{count} evento(s) de desligamento inesperado (IDs 41 ou 6008). Eventos podem se referir ao mesmo desligamento.");
            if (count > 0) warnings++;
        }
        catch (Exception ex) { warnings++; lines.Add("Não foi possível consultar eventos: " + ex.Message); }
        lines.Add("");

        progress.Report(new(75, "Buscando drivers", "Consultando o Windows Update. A busca pode demorar alguns minutos…"));
        lines.Add("WINDOWS UPDATE — DRIVERS");
        try
        {
            dynamic session = NewCom("Microsoft.Update.Session");
            dynamic result = session.CreateUpdateSearcher().Search("IsInstalled=0 and IsHidden=0 and Type='Driver'");
            int resultCode = (int)result.ResultCode;
            if (resultCode != 2) { warnings++; lines.Add($"Busca não totalmente bem-sucedida (código {resultCode})."); }
            else updateOk = true;
            dynamic found = result.Updates;
            for (int i = 0; i < (int)found.Count; i++)
            {
                dynamic u = found.Item(i);
                dynamic identity = u.Identity;
                var offer = new DriverOffer((string)identity.UpdateID, (int)identity.RevisionNumber, (string)u.Title);
                offers.Add(offer); lines.Add("• " + offer.Title);
            }
            if (offers.Count == 0) lines.Add(updateOk ? "Nenhum driver oferecido pelo serviço configurado." : "Nenhum resultado confiável retornado.");
        }
        catch (Exception ex) { warnings++; lines.Add("Busca indisponível: " + ex.Message); }
        lines.Add("As ofertas dependem do Windows Update e das políticas do computador; não representam todos os drivers existentes. Uma oferta não garante corrigir um dispositivo com erro.");
        lines.Add("Arquivos do sistema: use SFC/DISM na aba Ferramentas para verificações de integridade específicas.");
        lines.Add("");
        lines.Add($"Resultado: {issues.Count} código(s) de dispositivo; {offers.Count} oferta(s) de driver; {warnings} alerta(s) ou limitações.");
        return new ScanResult(issues, offers, deviceOk, updateOk, warnings, string.Join(Environment.NewLine, lines));
    }

    public static InstallResult Install(DriverOffer[] selected, IProgress<ScanProgress> progress)
    {
        if (selected.Length == 0) throw new ArgumentException("Nenhum driver selecionado.");
        var lines = new List<string> { "INSTALAÇÃO DE DRIVERS — WINDOWS UPDATE", DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss") };
        bool reboot = false; int errors = 0, installed = 0;
        dynamic session = NewCom("Microsoft.Update.Session");
        dynamic result = session.CreateUpdateSearcher().Search("IsInstalled=0 and IsHidden=0 and Type='Driver'");
        if ((int)result.ResultCode != 2) throw new InvalidOperationException("O Windows Update não concluiu a nova busca. Tente novamente.");
        dynamic found = result.Updates;
        for (int i = 0; i < selected.Length; i++)
        {
            var offer = selected[i];
            int basePct = 10 + (i * 90 / selected.Length);
            progress.Report(new(basePct, "Preparando driver", offer.Title));
            try
            {
                dynamic? update = null;
                for (int n = 0; n < (int)found.Count; n++)
                {
                    dynamic candidate = found.Item(n);
                    if ((string)candidate.Identity.UpdateID == offer.Id && (int)candidate.Identity.RevisionNumber == offer.Revision) { update = candidate; break; }
                }
                if (update is null) throw new InvalidOperationException("A oferta já não está disponível. Verifique novamente.");
                if ((bool)update.InstallationBehavior.CanRequestUserInput) throw new InvalidOperationException("Este driver exige interação adicional; use o Windows Update.");
                if (!(bool)update.EulaAccepted) update.AcceptEula();
                dynamic collection = NewCom("Microsoft.Update.UpdateColl");
                collection.Add(update);
                var downloader = session.CreateUpdateDownloader();
                downloader.Updates = collection;
                progress.Report(new(basePct, "Baixando driver", offer.Title));
                dynamic download = downloader.Download();
                if ((int)download.ResultCode != 2) throw new InvalidOperationException($"Falha no download: código {(int)download.ResultCode}, HRESULT 0x{unchecked((uint)(int)download.HResult):X8}.");
                progress.Report(new(Math.Min(99, basePct + 45 / selected.Length), "Instalando driver", offer.Title));
                dynamic installer = session.CreateUpdateInstaller();
                installer.Updates = collection;
                installer.AllowSourcePrompts = false;
                dynamic install = installer.Install();
                reboot |= (bool)install.RebootRequired;
                if ((int)install.ResultCode != 2) throw new InvalidOperationException($"Instalação não confirmada: código {(int)install.ResultCode}, HRESULT 0x{unchecked((uint)(int)install.HResult):X8}.");
                installed++; lines.Add("OK: " + offer.Title);
            }
            catch (Exception ex) { errors++; lines.Add("NÃO CONFIRMADO: " + offer.Title + " | " + ex.Message); }
            // Do not start another driver if the Windows Update agent requires a restart.
            if (reboot && i + 1 < selected.Length)
            {
                for (int j = i + 1; j < selected.Length; j++) lines.Add("ADIADO ATÉ REINICIAR: " + selected[j].Title);
                errors += selected.Length - i - 1;
                break;
            }
        }
        if (reboot) lines.Add("O Windows informou que será necessário reiniciar. Não será reiniciado automaticamente.");
        string headline = $"{installed} instalado(s) • {errors} não confirmado(s)/adiado(s)";
        lines.Add(headline);
        return new InstallResult(headline, errors, reboot, string.Join(Environment.NewLine, lines));
    }

    private static dynamic NewCom(string name)
    {
        var type = Type.GetTypeFromProgID(name) ?? throw new InvalidOperationException("Componente do Windows indisponível: " + name);
        return Activator.CreateInstance(type) ?? throw new InvalidOperationException("Não foi possível iniciar " + name);
    }

    private static string DeviceMessage(int code) => code switch
    {
        1 => "Configuração incorreta",
        10 => "Dispositivo não consegue iniciar",
        18 => "Reinstalação de drivers indicada pelo Windows",
        22 => "Dispositivo desativado",
        28 => "Driver não instalado",
        31 => "Windows não consegue carregar os drivers",
        32 => "Serviço de driver desativado",
        39 => "Driver não carregado",
        43 => "Dispositivo relatou problema",
        45 => "Dispositivo não conectado",
        48 => "Driver bloqueado",
        52 => "Assinatura do driver não verificada",
        _ => "Consulte as propriedades do dispositivo no Windows"
    };
}
