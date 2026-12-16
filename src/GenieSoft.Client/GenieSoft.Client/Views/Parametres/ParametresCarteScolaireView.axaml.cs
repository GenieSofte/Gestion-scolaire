using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Documents;
using GenieSoft.Client.ViewModels.Parametres;
using GenieSoft.Client.Views.Documents;

namespace GenieSoft.Client.Views.Parametres;

public partial class ParametresCarteScolaireView : UserControl
{
    public ParametresCarteScolaireView() => AvaloniaXamlLoader.Load(this);

    /// <summary>« Imprimer une carte d'essai » : la carte de l'aperçu, en PDF au format de la carte, ouverte dans le lecteur du système (même chemin
    /// que l'impression d'une vraie carte).</summary>
    private async void SurClicImprimerCarteEssai(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not ParametresGeneralViewModel { CarteApercu: { } carte }) return;

        await EnregistrementExportBulletins.ImprimerAsync(this, this.FindControl<Panel>("HoteExport")!,
            ExportDocuments.PourCarte(FormatExportBulletin.Pdf, carte), new SuiviCarteEssai());
    }

    /// <summary>L'issue de l'impression d'essai, en notification : l'onglet n'a pas de zone de message à lui.</summary>
    private sealed class SuiviCarteEssai : ISuiviExportBulletins
    {
        public void SignalerAvancement(string? avancement) { }

        public void ConfirmerExport(string message) => ServiceNotifications.Instance.Succes(message);

        public void SignalerEchecExport(string message) => ServiceNotifications.Instance.Echec(message);
    }
}
