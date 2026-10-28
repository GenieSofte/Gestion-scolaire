using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.ViewModels.Auth;

/// <summary>
/// Premier lancement d'un poste installé (2026-10-28) : il ne sait pas encore à quelle école il appartient. La personne qui l'installe saisit
/// le code de rattachement affiché sur la fiche de l'école (tableau de bord GénieSoft), le poste montre l'école trouvée, puis s'y rattache après
/// confirmation — jamais sur la seule saisie, pour qu'un code mal recopié ne rattache pas le poste à une autre école. Ensuite : la connexion.
/// Une base locale qui contient déjà une autre école bloque le rattachement (<see cref="ContenuPosteLocal"/>) : les deux écoles se
/// mélangeraient à la synchronisation.
/// </summary>
public partial class RattachementPosteViewModel : ViewModelBase
{
    public const string MessageCodeMalForme = "Le code compte 8 caractères, par exemple K7PM-4XQ2.";

    private readonly IServiceRattachementPoste _service;
    private readonly Action<Guid> _rattacher;
    private readonly Func<Guid, CancellationToken, Task<AutreEcoleSurLePoste?>> _trouverAutreEcole;

    public RattachementPosteViewModel() : this(new ServiceRattachementPoste(), ConfigurationClient.Rattacher, TrouverAutreEcoleDansLaBaseAsync)
    {
    }

    /// <param name="rattacher">Enregistre l'école du poste (<see cref="ConfigurationClient.Rattacher"/> hors tests).</param>
    /// <param name="trouverAutreEcole">Autre école déjà présente dans la base du poste (<see cref="ContenuPosteLocal"/> hors tests) ; par
    /// défaut, aucune.</param>
    public RattachementPosteViewModel(IServiceRattachementPoste service, Action<Guid> rattacher,
        Func<Guid, CancellationToken, Task<AutreEcoleSurLePoste?>>? trouverAutreEcole = null)
    {
        _service = service;
        _rattacher = rattacher;
        _trouverAutreEcole = trouverAutreEcole ?? ((_, _) => Task.FromResult<AutreEcoleSurLePoste?>(null));
    }

    private static async Task<AutreEcoleSurLePoste?> TrouverAutreEcoleDansLaBaseAsync(Guid etablissementId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await ContenuPosteLocal.TrouverAutreEcoleAsync(contexte, etablissementId, ct);
    }

    /// <summary>Le refus quand la base du poste contient déjà une autre école.</summary>
    public static string MessageAutreEcole(AutreEcoleSurLePoste autre, string ecoleChoisie) =>
        $"Ce poste contient déjà les données {(autre.Nom is null ? "d'une autre école" : $"de « {autre.Nom} »")}. Pour le rattacher à « {ecoleChoisie} », "
        + "il faut d'abord le remettre à zéro : désinstallez GénieSchool en supprimant ses données, ou contactez le support GénieSoft. Rien n'a été modifié.";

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
    private async Task ConfirmerAsync()
    {
        if (EcoleTrouvee is not { } ecole) return;
        MessageErreur = null;
        EstEnCours = true;
        try
        {
            // Vérifiée avant d'écrire quoi que ce soit : en cas de refus, le poste reste tel qu'il était.
            if (await _trouverAutreEcole(ecole.EtablissementId, CancellationToken.None) is { } autre)
            {
                MessageErreur = MessageAutreEcole(autre, ecole.Nom);
                return;
            }

            _rattacher(ecole.EtablissementId);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageErreur = "Le poste n'a pas pu enregistrer son école (dossier de données inaccessible). Contactez le support GénieSoft.";
            return;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Base illisible : sans savoir ce qu'elle contient, on ne rattache pas (prudence plutôt qu'un mélange d'écoles).
            MessageErreur = "Le poste n'a pas pu vérifier sa base locale. Contactez le support GénieSoft ; rien n'a été modifié.";
            return;
        }
        finally
        {
            EstEnCours = false;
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
