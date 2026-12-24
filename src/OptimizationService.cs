using System.IO;
using Microsoft.Win32;
using System.Text.Json;
using System.Security.Principal;

namespace OptiPanel;

public sealed class OptimizationService
{
    private readonly string backupDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OptiPanel", "Backups");

    public bool IsAdmin => new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);

    private static RegistryKey Base(string hive) => hive == "HKLM" ? Registry.LocalMachine : Registry.CurrentUser;

    public string Read(OptimizationItem item)
    {
        using var key = Base(item.Hive).OpenSubKey(item.KeyPath, false);
        var value = key?.GetValue(item.ValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
        return value is null ? "(не задано)" : Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "(пусто)";
    }

    public void Apply(OptimizationItem item)
    {
        if (!IsAdmin && item.Hive == "HKLM") throw new UnauthorizedAccessException("Для этого параметра нужны права администратора.");
        Directory.CreateDirectory(backupDir);
        var backupPath = Path.Combine(backupDir, item.Id + ".json");
        if (!File.Exists(backupPath))
        {
            using var key = Base(item.Hive).OpenSubKey(item.KeyPath, false);
            var old = key?.GetValue(item.ValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            var entry = new BackupEntry {
                Id = item.Id, Existed = old is not null,
                Kind = old is null ? null : (key!.GetValueKind(item.ValueName).ToString()),
                Value = old is null ? null : Convert.ToString(old, System.Globalization.CultureInfo.InvariantCulture)
            };
            File.WriteAllText(backupPath, JsonSerializer.Serialize(entry));
        }
        using var writable = Base(item.Hive).CreateSubKey(item.KeyPath, true);
        writable.SetValue(item.ValueName, item.TargetValue,
            Enum.TryParse<RegistryValueKind>(item.ValueKind, out var kind) ? kind : RegistryValueKind.DWord);
    }

    public void Rollback(OptimizationItem item)
    {
        var backupPath = Path.Combine(backupDir, item.Id + ".json");
        if (!File.Exists(backupPath)) throw new InvalidOperationException("Для этого параметра нет сохранённой резервной копии.");
        var entry = JsonSerializer.Deserialize<BackupEntry>(File.ReadAllText(backupPath))
                    ?? throw new InvalidDataException("Резервная копия повреждена.");
        if (!IsAdmin && item.Hive == "HKLM") throw new UnauthorizedAccessException("Для отката нужны права администратора.");
        using var key = Base(item.Hive).CreateSubKey(item.KeyPath, true);
        if (!entry.Existed) key.DeleteValue(item.ValueName, false);
        else
        {
            var kind = Enum.TryParse<RegistryValueKind>(entry.Kind, out var parsed) ? parsed : RegistryValueKind.String;
            object value = kind switch {
                RegistryValueKind.DWord => int.Parse(entry.Value ?? "0"),
                RegistryValueKind.QWord => long.Parse(entry.Value ?? "0"),
                RegistryValueKind.String or RegistryValueKind.ExpandString => entry.Value ?? "",
                _ => entry.Value ?? ""
            };
            key.SetValue(item.ValueName, value, kind);
        }
        File.Delete(backupPath);
    }

    public bool HasBackup(OptimizationItem item) =>
        File.Exists(Path.Combine(backupDir, item.Id + ".json"));
}
