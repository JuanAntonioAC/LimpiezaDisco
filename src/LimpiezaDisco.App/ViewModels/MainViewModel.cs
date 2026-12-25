using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LimpiezaDisco.Core;

namespace LimpiezaDisco.App.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private CleanupEngine _engine;

    public MainViewModel()
    {
        _engine = CreateEngine();
        RefreshVolume();
    }

    public bool IsMobile =>
        DeviceInfo.Current.Platform == DevicePlatform.Android
        || DeviceInfo.Current.Platform == DevicePlatform.iOS;

    public string MobileWarning =>
        "En el teléfono el sistema no permite vaciar otras apps. Esto no es la utilidad de escritorio: solo se puede limpiar la caché de esta app.";

    public ObservableCollection<CategoryItem> Categories { get; } = [];

    [ObservableProperty]
    public partial string DiskSummary { get; set; } = "Pulsa Escanear para medir el disco.";

    [ObservableProperty]
    public partial string Status { get; set; } = "Nada se borra hasta que pulses Limpiar. El log guarda cada ruta.";

    [ObservableProperty]
    public partial string LogPath { get; set; } = CleanupLog.DefaultDirectory;

    [ObservableProperty]
    public partial double Progress { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ScanCommand), nameof(CleanCommand), nameof(DryRunCommand))]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    public partial string LastResult { get; set; } = "";

    private bool IsIdle => !IsBusy;

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private Task ScanAsync()
    {
        LastResult = "";
        return RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        IsBusy = true;
        Status = "Escaneando (sin borrar)…";
        Progress = 0;
        try
        {
            _engine = CreateEngine();
            LogPath = _engine.Log.FilePath;
            var progress = new Progress<CleanupProgress>(p =>
            {
                Progress = p.Percent / 100.0;
                Status = p.Message;
            });
            var results = await _engine.ScanAsync(progress);
            Categories.Clear();
            foreach (var item in results.OrderByDescending(static r => r.Bytes))
            {
                Categories.Add(new CategoryItem(item));
            }

            RefreshVolume();
            var total = results.Sum(static r => r.Bytes);
            Status = $"Escaneo listo. Encontrado {CleanupEngine.FormatBytes(total)}. Revisa las casillas.";
        }
        catch (Exception ex)
        {
            Status = "No se pudo escanear: " + ex.Message;
        }
        finally
        {
            IsBusy = false;
            Progress = 1;
        }
    }

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private async Task CleanAsync()
    {
        var selected = Categories.Where(static c => c.IsSelected).Select(static c => c.Id).ToList();
        if (selected.Count == 0)
        {
            Status = "No hay categorías marcadas. Elige qué limpiar.";
            return;
        }

        var page = Application.Current?.Windows.FirstOrDefault()?.Page;
        if (page is not null)
        {
            var names = string.Join(", ", Categories.Where(static c => c.IsSelected).Select(static c => c.Name));
            var ok = await page.DisplayAlertAsync(
                "¿Limpiar lo marcado?",
                "Se van a borrar solo estas categorías:\n\n" + names + "\n\nPuedes ver cada ruta en el log. El código es abierto (MIT).",
                "Limpiar",
                "Cancelar");
            if (!ok)
            {
                return;
            }
        }

        IsBusy = true;
        var before = VolumeSpace.SystemVolume();
        try
        {
            var includeAdmin = Categories.Any(static c => c.IsSelected && c.Risk == RiskLevel.RequiresAdmin);
            if (includeAdmin && page is not null)
            {
                var adminOk = await page.DisplayAlertAsync(
                    "Esto pide administrador",
                    "Marcaste archivos del sistema (por ejemplo Windows Update). Vas a ver el resultado en el log. Si esta ventana no está elevada, esas rutas se omitirán. El código está en GitHub / el repo LimpiezaDisco.",
                    "Continuar",
                    "Cancelar");
                if (!adminOk)
                {
                    return;
                }
            }

            var progress = new Progress<CleanupProgress>(p =>
            {
                Progress = p.Percent / 100.0;
                Status = p.Message;
            });
            var result = await _engine.CleanAsync(selected, dryRun: false, includeAdmin: includeAdmin, progress: progress);
            RefreshVolume();
            var after = VolumeSpace.SystemVolume();
            LastResult = $"Liberado {CleanupEngine.FormatBytes(result.BytesDeleted)} (archivos que se pudieron borrar).";
            var warnings = result.Categories.Sum(static c => c.Outcomes.Count(static o => o.Error is not null));
            if (warnings > 0)
            {
                LastResult += $" {warnings} ruta(s) con avisos: en uso, sin permiso u omitidas; mira el log.";
            }

            if (_engine.Log.WriteError is { } logError)
            {
                LastResult += " El log quedó incompleto: " + logError;
            }

            if (before is not null && after is not null)
            {
                LastResult += $" Libre: {CleanupEngine.FormatBytes(before.FreeBytes)} → {CleanupEngine.FormatBytes(after.FreeBytes)}.";
            }

            Status = "Listo. Revisa el log si algo quedó en uso.";
        }
        catch (Exception ex)
        {
            Status = "Error al limpiar: " + ex.Message;
        }
        finally
        {
            IsBusy = false;
        }

        // Vuelve a medir sin borrar LastResult: es el resultado de la limpieza.
        await RefreshAsync();
    }

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private async Task DryRunAsync()
    {
        var selected = Categories.Where(static c => c.IsSelected).Select(static c => c.Id).ToList();
        if (selected.Count == 0)
        {
            Status = "Marca categorías y pulsa Simular, o primero Escanear.";
            return;
        }

        IsBusy = true;
        try
        {
            var result = await _engine.CleanAsync(selected, dryRun: true, includeAdmin: true);
            LastResult = $"Simulación: se habrían liberado {CleanupEngine.FormatBytes(result.BytesDeleted)}. Nada se borró.";
            Status = "Dry-run terminado. El log tiene las rutas.";
        }
        catch (Exception ex)
        {
            Status = "Error en dry-run: " + ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task OpenLogAsync()
    {
        try
        {
            Directory.CreateDirectory(CleanupLog.DefaultDirectory);
            var file = File.Exists(_engine.Log.FilePath) ? _engine.Log.FilePath : CleanupLog.LatestFile();
            if (File.Exists(file))
            {
                await Launcher.Default.OpenAsync(new OpenFileRequest("Log de LimpiezaDisco", new ReadOnlyFile(file)));
            }
            else
            {
                Status = "Aún no hay log. Escanea primero. Carpeta: " + CleanupLog.DefaultDirectory;
            }
        }
        catch (Exception ex)
        {
            Status = "No se pudo abrir el log: " + ex.Message;
        }
    }

    [RelayCommand]
    private void SelectSafe()
    {
        foreach (var item in Categories)
        {
            item.IsSelected = item.Risk == RiskLevel.Safe && item.Bytes > 0;
        }
    }

    [RelayCommand]
    private void SelectNone()
    {
        foreach (var item in Categories)
        {
            item.IsSelected = false;
        }
    }

    private void RefreshVolume()
    {
        var volume = VolumeSpace.SystemVolume();
        if (volume is null)
        {
            DiskSummary = "No se pudo leer el disco del sistema.";
            return;
        }

        DiskSummary =
            $"{volume.Name}  libre {CleanupEngine.FormatBytes(volume.FreeBytes)} de {CleanupEngine.FormatBytes(volume.TotalBytes)}  (usado {CleanupEngine.FormatBytes(volume.UsedBytes)})";
    }

    private static CleanupEngine CreateEngine()
    {
        string? mobile = null;
        if (DeviceInfo.Current.Platform == DevicePlatform.Android
            || DeviceInfo.Current.Platform == DevicePlatform.iOS)
        {
            mobile = FileSystem.CacheDirectory;
        }

        return new CleanupEngine(mobileCacheDirectory: mobile);
    }
}
