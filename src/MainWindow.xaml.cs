
using System.Windows;
using System.Windows.Controls;

namespace OptiPanel;

public partial class MainWindow : Window
{
    private readonly OptimizationService service = new();
    private OptimizationItem? selected;
    private readonly List<OptimizationItem> items = new()
    {
        new(){Id="game_mode",Name="Windows Game Mode",Category="Игры",Description="Включает игровой режим Windows.",Risk="Низкий",Hive="HKCU",KeyPath=@"Software\Microsoft\GameBar",ValueName="AutoGameModeEnabled",TargetValue=1},
        new(){Id="gamedvr",Name="Game DVR Capture",Category="Игры",Description="Отключает фоновую запись игрового процесса через Game DVR.",Risk="Низкий",Hive="HKCU",KeyPath=@"System\GameConfigStore",ValueName="GameDVR_Enabled",TargetValue=0},
        new(){Id="appcapture",Name="App Capture",Category="Игры",Description="Отключает захват игрового процесса для текущего пользователя.",Risk="Низкий",Hive="HKCU",KeyPath=@"Software\Microsoft\Windows\CurrentVersion\GameDVR",ValueName="AppCaptureEnabled",TargetValue=0},
        new(){Id="mouse_accel",Name="Ускорение мыши",Category="Ввод",Description="Отключает Enhance Pointer Precision в настройках указателя Windows.",Risk="Низкий",Hive="HKCU",KeyPath=@"Control Panel\Mouse",ValueName="MouseSpeed",TargetValue="0",ValueKind="String"},
        new(){Id="mouse_threshold1",Name="Порог мыши 1",Category="Ввод",Description="Отключает первый порог ускорения указателя.",Risk="Низкий",Hive="HKCU",KeyPath=@"Control Panel\Mouse",ValueName="MouseThreshold1",TargetValue="0",ValueKind="String"},
        new(){Id="mouse_threshold2",Name="Порог мыши 2",Category="Ввод",Description="Отключает второй порог ускорения указателя.",Risk="Низкий",Hive="HKCU",KeyPath=@"Control Panel\Mouse",ValueName="MouseThreshold2",TargetValue="0",ValueKind="String"},
        new(){Id="menu_delay",Name="MenuShowDelay",Category="Интерфейс",Description="Уменьшает задержку открытия меню Windows. Не повышает FPS в игре напрямую.",Risk="Низкий",Hive="HKCU",KeyPath=@"Control Panel\Desktop",ValueName="MenuShowDelay",TargetValue="0",ValueKind="String"},
        new(){Id="delivery_mode",Name="Delivery Optimization",Category="Сеть и фон",Description="Запрещает загрузку обновлений с других ПК через Delivery Optimization. Обновления Windows остаются доступны.",Risk="Средний",Hive="HKLM",KeyPath=@"SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization",ValueName="DODownloadMode",TargetValue=0},
        new(){Id="visual_fx",Name="Визуальные эффекты меню",Category="Интерфейс",Description="Отключает анимацию меню для текущего пользователя.",Risk="Низкий",Hive="HKCU",KeyPath=@"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects",ValueName="VisualFXSetting",TargetValue=2},
        new(){Id="gamebar_presence",Name="Game Bar Presence Writer",Category="Игры",Description="Отключает автоматическое включение Game Bar Presence Writer для текущего пользователя.",Risk="Низкий",Hive="HKCU",KeyPath=@"Software\Microsoft\GameBar",ValueName="ShowStartupPanel",TargetValue=0},
        new(){Id="background_apps",Name="Фоновая активность приложений",Category="Windows",Description="Политика фоновой активности приложений. Влияние зависит от версии Windows и отдельных приложений.",Risk="Средний",Hive="HKCU",KeyPath=@"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications",ValueName="GlobalUserDisabled",TargetValue=1},
        new(){Id="power_throttle",Name="Power Throttling",Category="CPU и питание",Description="Отключает энергосберегающее ограничение фоновых процессов на уровне политики Windows. На некоторых системах эффекта может не быть.",Risk="Средний",Hive="HKLM",KeyPath=@"SYSTEM\CurrentControlSet\Control\Power\PowerThrottling",ValueName="PowerThrottlingOff",TargetValue=1}
    };

    public MainWindow()
    {
        InitializeComponent();
        CategoryBox.ItemsSource = new[] {"Все", "Игры", "Ввод", "Интерфейс", "Сеть и фон", "Windows", "CPU и питание"};
        CategoryBox.SelectedIndex = 0;
        ItemsList.ItemsSource = items;
        StatusText.Text = service.IsAdmin ? "Запущено с правами администратора." : "Нет прав администратора — часть системных параметров будет недоступна.";
    }

    private void CategoryBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CategoryBox.SelectedItem is not string category || ItemsList is null) return;
        ItemsList.ItemsSource = category == "Все" ? items : items.Where(x => x.Category == category).ToList();
    }

    private void ItemsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        selected = ItemsList.SelectedItem as OptimizationItem;
        ShowAudit();
    }

    private void ShowAudit()
    {
        if (selected is null) return;
        AuditName.Text = selected.Name;
        AuditDescription.Text = selected.Description + "\n\n" + selected.Recommendation;
        AuditRisk.Text = selected.Risk;
        AuditPath.Text = $"{selected.Hive}\\{selected.KeyPath}\\{selected.ValueName}";
        CurrentValue.Text = SafeRead(selected);
        TargetValue.Text = Convert.ToString(selected.TargetValue) ?? "";
        AuditStatus.Text = service.HasBackup(selected) ? "Резервная копия исходного значения сохранена." : "Резервная копия ещё не создана.";
    }

    private string SafeRead(OptimizationItem item)
    {
        try { return service.Read(item); }
        catch (Exception ex) { return "Ошибка чтения: " + ex.Message; }
    }

    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        if (selected is null) return;
        try { service.Apply(selected); ShowAudit(); AuditStatus.Text = "Параметр применён. Перезагрузка или выход из системы могут потребоваться не для всех настроек."; }
        catch (Exception ex) { AuditStatus.Text = "Не удалось применить: " + ex.Message; }
    }

    private void Rollback_Click(object sender, RoutedEventArgs e)
    {
        if (selected is null) return;
        try { service.Rollback(selected); ShowAudit(); AuditStatus.Text = "Исходное значение восстановлено."; }
        catch (Exception ex) { AuditStatus.Text = "Не удалось откатить: " + ex.Message; }
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => ShowAudit();
    private void Overview_Click(object sender, RoutedEventArgs e) { PageTitle.Text = "Обзор"; StatusText.Text = "Выбери раздел «Оптимизация» для управления параметрами."; }
    private void Optimization_Click(object sender, RoutedEventArgs e) { PageTitle.Text = "Оптимизация системы"; }
    private void Profiles_Click(object sender, RoutedEventArgs e) { MessageBox.Show("Профили будут добавлены после проверки полного списка твиков. Сейчас не применяем неизвестные наборы параметров.", "Профили"); }
    private void Restore_Click(object sender, RoutedEventArgs e) { MessageBox.Show("Откат доступен для каждого применённого параметра справа. Резервные копии хранятся в профиле пользователя.", "Восстановление"); }
    private void About_Click(object sender, RoutedEventArgs e) { MessageBox.Show("OptiPanel — первая рабочая основа. Список параметров будет расширяться после сверки с аудитами оригинала.", "О программе"); }
}
