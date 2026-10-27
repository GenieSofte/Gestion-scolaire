using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.ViewModels.Auth;

/// <summary>
/// Premier lancement d'un poste installé (2026-10-28) : il ne sait pas encore à quelle école il appartient. La personne qui l'installe saisit
/// le code de rattachement affiché sur la fiche de l'école (tableau de bord GénieSoft), le poste montre l'école trouvée, puis s'y rattache après
/// confirmation — jamais sur la seule saisie, pour qu'un code mal recopié ne rattache pas le poste à une autre école. Ensuite : la connexion.
/// </summary>
public partial class RattachementPosteViewModel : ViewModelBase
{
    public const string MessageCodeMalForme = "Le code compte 8 caractères, par exemple K7PM-4XQ2.";

    private readonly IServiceRattachementPoste _service;
    private readonly Action<Guid> _rattacher;

    public RattachementPosteViewModel() : this(new ServiceRattachementPoste(), ConfigurationClient.Rattacher)
    {
    }

    /// <param name="rattacher">Enregistre l'école du poste (<see cref="ConfigurationClient.Rattacher"/> hors tests).</param>
    public RattachementPosteViewModel(IServiceRattachementPoste service, Action<Guid> rattacher)
    {
        _service = service;
        _rattacher = rattacher;
    }

    /// <summary>Le poste est rattaché : l'écran de connexion peut s'ouvrir.</summary>
    public event EventHandler? PosteRattache;

    [ObservableProperty]
    public partial string Code { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? CodeErreur { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstEcoleTrouvee))]
    [NotifyPropertyChangedFor(nameof(DescriptionEcole))]
    public partial EcoleRattachement? EcoleTrouvee { get; set; }

    public bool EstEcoleTrouvee => EcoleTrouvee is not null;

    public string? DescriptionEcole => EcoleTrouvee is null
        ? null
        : string.IsNullOrWhiteSpace(EcoleTrouvee.Ville) ? EcoleTrouvee.Nom : $"{EcoleTrouvee.Nom} — {EcoleTrouvee.Ville}";

    partial void OnCodeChanged(string value)
    {
        // Un code retouché après la recherche ne garde pas l'école du code précédent.
        CodeErreur = null;
        MessageErreur = null;
        EcoleTrouvee = null;
    }

    [RelayCommand]
    private async Task RechercherAsync()
    {
        MessageErreur = null;
        if (!ReglesCodeRattachement.EstBienForme(ReglesCodeRattachement.Normaliser(Code)))
        {
            CodeErreur = MessageCodeMalForme;
            return;
        }

        EstEnCours = true;
        try
        {
            EcoleTrouvee = await _service.TrouverEcoleAsync(Code, CancellationToken.None);
        }
        catch (RattachementEchoueException ex)
        {
            MessageErreur = ex.Message;
        }
        finally
        {
            EstEnCours = false;
        }
    }

    [RelayCommand]
    private void Confirmer()
    {
        if (EcoleTrouvee is null) return;
        try
        {
            _rattacher(EcoleTrouvee.EtablissementId);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageErreur = "Le poste n'a pas pu enregistrer son école (dossier de données inaccessible). Contactez le support GénieSoft.";
            return;
        }

        PosteRattache?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>« Ce n'est pas mon école » : retour à la saisie du code.</summary>
    [RelayCommand]
    private void ChangerDeCode()
    {
        EcoleTrouvee = null;
        MessageErreur = null;
    }
}
