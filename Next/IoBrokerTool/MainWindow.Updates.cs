using Avalonia.Interactivity;
using IoBrokerTool.Dialogs;
using IoBrokerTool.Services;

namespace IoBrokerTool;

public partial class MainWindow
{
    private StudioUpdate? _availableUpdate;
    private async Task CheckStudioUpdate(bool manual)
    {
        UpdateButton.IsEnabled = false;
        UpdateButton.Content = "Suche nach Updates …";
        try
        {
            _availableUpdate = await StudioUpdate.Check(StudioUpdate.Current);
            if (_availableUpdate is not null)
            {
                UpdateButton.Classes.Remove("secondary");
                UpdateButton.Classes.Add("primary");
                AppendLog($"Studio {_availableUpdate.Version} ist verfügbar.");
            }
            else if (manual) await ShowInfo("ioBroker Studio", "Du verwendest die aktuelle Version.");
        }
        catch (Exception ex)
        {
            AppendLog("Updateprüfung nicht möglich: " + ex.Message);
            if (manual) await ShowInfo("Updateprüfung nicht möglich", "GitHub konnte nicht geprüft werden. Bitte später erneut versuchen.\n" + ex.Message);
        }
        finally
        {
            UpdateButton.Content = _availableUpdate is null ? "Nach Updates suchen" : $"Update auf {_availableUpdate.Version} verfügbar";
            UpdateButton.IsEnabled = true;
        }
    }

    private async void OnStudioUpdate(object? sender, RoutedEventArgs e)
    {
        if (_operationCancellation is not null) return;
        if (_availableUpdate is null) await CheckStudioUpdate(true);
        if (_availableUpdate is not { } update || _operationCancellation is not null || !IsVisible) return;
        if (!await new ConfirmDialog($"Studio {update.Version} installieren?",
            $"Installiert: {StudioUpdate.Current.ToString(3)}. Studio lädt das Update von GitHub, prüft es und startet neu. " +
            "Offene Terminals werden getrennt. Bitte schließe weitere Studio-Fenster. Einstellungen und Backups bleiben erhalten. Dein ioBroker-Server wird nicht aktualisiert.",
            "Jetzt installieren").ShowDialog(this)) return;
        var prepared = false;
        await RunUiOperation("Studio-Update wird geladen …", async token =>
        {
            await update.Prepare(new Progress<double>(value => SetOperationProgress(
                value >= 1 ? "Paket prüfen und Neustart vorbereiten …" : "Studio-Update wird geladen …", value)), token);
            prepared = true;
            CancelOperationButton.IsEnabled = false;
        });
        if (prepared) Close();
    }
}
