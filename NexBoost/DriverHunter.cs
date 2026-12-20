using System.Management;

namespace NexBoost;

internal sealed record HardwareDriver(string Name, string Vendor, string HardwareId, string DeviceClass, int ErrorCode,
    string Version, string Provider, string Inf, bool? Signed)
{
    public string State => ErrorCode < 0 ? "Estado não informado" : ErrorCode == 0 ? (Version.Length == 0 ? "Sem versão informada" : "OK") : ErrorCode switch
    {
        28 => "Driver ausente (28)", 18 => "Reinstalar driver (18)", 31 => "Não carregou (31)", 39 => "Não carregou (39)",
        22 => "Desativado (22)", 43 => "Erro de dispositivo (43)", _ => $"Código {ErrorCode}"
    };
    public string SearchKey => HardwareId.Length == 0 ? Name : HardwareId;
    public override string ToString() => (ErrorCode > 0 ? "⚠  " : "    ") + Name;
}
internal sealed record DriverInventory(List<HardwareDriver> Devices, string Computer, string Board, string Windows, bool Partial);
internal sealed record DriverSource(string Name, string Url, string Domain = "")
{
    public override string ToString() => Name;
}

internal static class DriverHunter
{
    private sealed record Installed(string Version, string Provider, string Inf, bool? Signed);
    public static DriverInventory Read()
    {
        var installed = new Dictionary<string, Installed>(StringComparer.OrdinalIgnoreCase);
        bool partial = false;
        try
        {
            using var search = new ManagementObjectSearcher("SELECT DeviceID, DriverVersion, DriverProviderName, InfName, IsSigned FROM Win32_PnPSignedDriver");
            using var result = search.Get();
            foreach (ManagementObject d in result)
            {
                using (d)
                {
                    string id = S(d, "DeviceID");
                    if (id.Length > 0) installed[id] = new(S(d, "DriverVersion"), S(d, "DriverProviderName"), S(d, "InfName"), d["IsSigned"] is bool sign ? sign : null);
                }
            }
        }
        catch { partial = true; }

        var devices = new List<HardwareDriver>();
        using (var search = new ManagementObjectSearcher("SELECT Name, Manufacturer, PNPDeviceID, HardwareID, PNPClass, ConfigManagerErrorCode, Present FROM Win32_PnPEntity"))
        using (var result = search.Get())
        {
            foreach (ManagementObject d in result)
            {
                using (d)
                {
                    if (d["Present"] is bool present && !present) continue;
                    string name = S(d, "Name"), id = S(d, "PNPDeviceID");
                    if (name.Length == 0) name = "Dispositivo desconhecido";
                    if (id.Length == 0) continue;
                    // Never send the instance ID (which can contain a unique serial number) to web search.
                    var hwids = d["HardwareID"] as string[] ?? Array.Empty<string>();
                    string hardwareId = hwids.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)) ?? "";
                    int code = d["ConfigManagerErrorCode"] is null ? -1 : Convert.ToInt32(d["ConfigManagerErrorCode"]);
                    installed.TryGetValue(id, out var package);
                    devices.Add(new(name, S(d, "Manufacturer"), hardwareId, S(d, "PNPClass"), code, package?.Version ?? "",
                        package?.Provider ?? "", package?.Inf ?? "", package?.Signed));
                }
            }
        }
        string windows = ReadModel("Win32_OperatingSystem", "Caption", "OSArchitecture");
        return new(devices.OrderByDescending(d => d.ErrorCode > 0).ThenBy(d => d.Name).ToList(),
            ReadModel("Win32_ComputerSystem", "Manufacturer", "Model"),
            ReadModel("Win32_BaseBoard", "Manufacturer", "Product"), windows, partial);
    }
    private static string S(ManagementBaseObject d, string key) => Convert.ToString(d[key])?.Trim() ?? "";
    private static string ReadModel(string cls, string prop1, string prop2)
    {
        try
        {
            using var search = new ManagementObjectSearcher($"SELECT {prop1}, {prop2} FROM {cls}");
            using var result = search.Get();
            foreach (ManagementObject d in result)
            {
                using (d) return (S(d, prop1) + " " + S(d, prop2)).Trim();
            }
        }
        catch { }
        return "Não identificado";
    }
    public static readonly DriverSource[] Sources =
    {
        new("Microsoft Update Catalog", "https://www.catalog.update.microsoft.com/Search.aspx?q=", "catalog.update.microsoft.com"),
        new("Google • ID e modelo", "https://www.google.com/search?q="),
        new("Bing • ID e modelo", "https://www.bing.com/search?q="),
        new("DuckDuckGo • ID e modelo", "https://duckduckgo.com/?q="),
        new("NVIDIA GeForce / RTX", "https://www.nvidia.com/pt-br/geforce/drivers/", "nvidia.com"),
        new("AMD Radeon / Ryzen / chipset", "https://www.amd.com/pt/support.html", "amd.com"),
        new("Intel • Driver & Support Assistant", "https://www.intel.com.br/content/www/br/pt/support/detect.html", "intel.com"),
        new("Realtek • rede e áudio", "https://www.realtek.com/", "realtek.com"),
        new("Qualcomm • suporte OEM", "https://www.qualcomm.com/drivers", "qualcomm.com"),
        new("Broadcom", "https://www.broadcom.com/support", "broadcom.com"),
        new("MediaTek", "https://www.mediatek.com/", "mediatek.com"),
        new("Dell • PCs e notebooks", "https://www.dell.com/support/home/", "dell.com"),
        new("HP • PCs e impressoras", "https://support.hp.com/drivers", "hp.com"),
        new("Lenovo • PCs e notebooks", "https://pcsupport.lenovo.com/", "lenovo.com"),
        new("ASUS • placas-mãe e notebooks", "https://www.asus.com/support/", "asus.com"),
        new("Gigabyte • placas-mãe e notebooks", "https://www.gigabyte.com/Support", "gigabyte.com"),
        new("MSI • placas-mãe e notebooks", "https://www.msi.com/support", "msi.com"),
        new("ASRock • placas-mãe", "https://www.asrock.com/support/", "asrock.com"),
        new("Acer • PCs e notebooks", "https://www.acer.com/support", "acer.com"),
        new("Samsung • dispositivos e armazenamento", "https://www.samsung.com/support/", "samsung.com"),
        new("Western Digital / SanDisk", "https://support-en.wd.com/", "wd.com"),
        new("Logitech • periféricos", "https://support.logi.com/", "logi.com"),
        new("Brother • impressoras", "https://support.brother.com/", "brother.com"),
        new("Epson • impressoras", "https://epson.com/Support/sl/s", "epson.com"),
        new("Canon • impressoras", "https://www.usa.canon.com/support", "canon.com"),
        new("Snappy Driver Installer Origin • externo", "https://www.snappy-driver-installer.org/"),
        new("DriversCloud • externo", "https://www.driverscloud.com/en/my-drivers")
    };
    public static DriverSource? Preferred(HardwareDriver d, DriverInventory inventory)
    {
        string id = d.HardwareId.ToUpperInvariant(), name = (d.Name + " " + d.Vendor).ToUpperInvariant();
        string? domain =
            id.Contains("VEN_10DE") || name.Contains("NVIDIA") ? "nvidia.com" :
            id.Contains("VEN_1002") || id.Contains("VEN_1022") || name.Contains("AMD") ? "amd.com" :
            id.Contains("VEN_8086") || name.Contains("INTEL") ? "intel.com" :
            id.Contains("VEN_10EC") || name.Contains("REALTEK") ? "realtek.com" :
            id.Contains("VEN_168C") || id.Contains("VEN_17CB") || name.Contains("QUALCOMM") ? "qualcomm.com" :
            id.Contains("VEN_14E4") || name.Contains("BROADCOM") ? "broadcom.com" :
            id.Contains("VEN_14C3") || name.Contains("MEDIATEK") ? "mediatek.com" : null;
        if (domain is not null) return Sources.First(s => s.Domain == domain);
        return Oem(inventory);
    }
    public static DriverSource? Oem(DriverInventory inventory)
    {
        string model = (inventory.Computer + " " + inventory.Board).ToUpperInvariant();
        string? domain = model.Contains("DELL") ? "dell.com" : model.Contains("HEWLETT") || model.StartsWith("HP ") ? "hp.com" :
            model.Contains("LENOVO") ? "lenovo.com" : model.Contains("ASUSTEK") || model.Contains("ASUS") ? "asus.com" :
            model.Contains("GIGABYTE") ? "gigabyte.com" : model.Contains("MICRO-STAR") || model.Contains("MSI") ? "msi.com" :
            model.Contains("ASROCK") ? "asrock.com" : model.Contains("ACER") ? "acer.com" : null;
        return domain is null ? null : Sources.First(s => s.Domain == domain);
    }
    public static string SearchUrl(DriverSource source, HardwareDriver d, DriverInventory inventory)
    {
        string exact = d.HardwareId.Length == 0 ? d.Name : "\"" + d.HardwareId + "\"";
        string query = exact + " driver Windows " + (inventory.Windows.Contains("11") ? "11" : "10") + " x64";
        if (source.Domain == "catalog.update.microsoft.com") return source.Url + Uri.EscapeDataString(d.SearchKey);
        if (source.Url.EndsWith("q=", StringComparison.Ordinal)) return source.Url + Uri.EscapeDataString(query);
        if (source.Domain.Length > 0) return "https://www.bing.com/search?q=" + Uri.EscapeDataString("site:" + source.Domain + " " + query);
        return source.Url;
    }
}
