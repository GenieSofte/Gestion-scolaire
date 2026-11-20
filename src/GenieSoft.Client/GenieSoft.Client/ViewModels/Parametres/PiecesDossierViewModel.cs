using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>Une ligne de la liste des pièces : affichage, et édition sur place du nom et du caractère obligatoire.</summary>
public sealed partial class LignePieceDossier : ObservableObject
{
    public LignePieceDossier(PieceDossier piece)
    {
        Piece = piece;
        NomSaisi = piece.Nom;
        ObligatoireSaisi = piece.Obligatoire;
    }

    public PieceDossier Piece { get; }
    public string Nom => Piece.Nom;
    public bool EstSysteme => Piece.Systeme;
    public bool EstPersonnalisee => !Piece.Systeme;
    public string ExigenceTexte => Piece.Obligatoire ? "Obligatoire" : "Facultative";
    public string OrigineTexte => Piece.Systeme ? "Fournie par GénieSchool" : "Propre à l'école";
    public string UtilisationsTexte => Piece.Utilisations switch
    {
        0 => "Aucun élève",
        1 => "1 élève",
        var n => $"{n} élèves",
    };

    [ObservableProperty]
    public partial bool EnEdition { get; set; }

    [ObservableProperty]
    public partial string NomSaisi { get; set; }

    [ObservableProperty]
    public partial bool ObligatoireSaisi { get; set; }
}

/// <summary>
/// Section « Pièces du dossier » de Paramètres › Académique (RAPPORT.md §159) : la liste des papiers que l'école demande aux familles,
/// cochés ensuite dans la fiche de chaque élève. Les pièces fournies par GénieSchool (Certificat de nationalité) sont verrouillées.
/// Retirer une pièce la sort de la liste sans effacer ce qui a déjà été enregistré pour les élèves.
/// </summary>
public sealed partial class PiecesDossierViewModel : SectionParametresViewModelBase
{
    private const string EchecChargement = "Les pièces du dossier n'ont pas pu être chargées sur ce poste.";
    private const string EchecEnregistrement = "La pièce n'a pas pu être enregistrée sur ce poste. Réessayez.";

    private readonly IServicePiecesDossier _service;
    private readonly IServiceModal _modal;

    public PiecesDossierViewModel(IServicePiecesDossier? service = null, IServiceModal? modal = null)
    {
        _service = service ?? new ServicePiecesDossierLocal();
        _modal = modal ?? ServiceModal.Instance;
        _ = ChargerAsync();
    }

    public bool PeutGerer => GardeDroits.Autorise(CodesPermission.TypeDocumentCreer);
    public bool EstEnLectureSeule => !PeutGerer;

    public ObservableCollection<LignePieceDossier> Pieces { get; } = [];

    public override async Task ChargerAsync()
    {
        await ChargerAvecVerrouAsync(async () =>
        {
            var pieces = await _service.ObtenirAsync(CancellationToken.None);
            Pieces.Clear();
            foreach (var piece in pieces) Pieces.Add(new LignePieceDossier(piece));
        }, EchecChargement);
    }

    // ---------- Ajout ----------

    [ObservableProperty]
    public partial string NouveauNom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool NouvelleObligatoire { get; set; } = true;

    [RelayCommand]
    private Task AjouterAsync() => ExecuterAsync(async () =>
    {
        var nom = NouveauNom.Trim();
        await _service.AjouterAsync(nom, NouvelleObligatoire, CancellationToken.None);
        NouveauNom = string.Empty;
        NouvelleObligatoire = true;
        await ChargerAsync();
        Reussir($"« {nom} » est ajoutée : elle apparaît dans l'onglet Documents de chaque élève.");
    });

    // ---------- Modification sur place ----------

    [RelayCommand]
    private void Modifier(LignePieceDossier? ligne)
    {
        if (ligne is null || ligne.EstSysteme || !PeutGerer) return;
        foreach (var autre in Pieces) autre.EnEdition = false;
        ligne.NomSaisi = ligne.Nom;
        ligne.ObligatoireSaisi = ligne.Piece.Obligatoire;
        ligne.EnEdition = true;
    }

    [RelayCommand]
    private static void AnnulerModification(LignePieceDossier? ligne)
    {
        if (ligne is not null) ligne.EnEdition = false;
    }

    [RelayCommand]
    private Task EnregistrerModificationAsync(LignePieceDossier? ligne) => ligne is null ? Task.CompletedTask : ExecuterAsync(async () =>
    {
        await _service.ModifierAsync(ligne.Piece.Id, ligne.NomSaisi, ligne.ObligatoireSaisi, CancellationToken.None);
        await ChargerAsync();
        Reussir($"La pièce « {ligne.NomSaisi.Trim()} » est modifiée.");
    });

    // ---------- Retrait ----------

    [RelayCommand]
    private async Task RetirerAsync(LignePieceDossier? ligne)
    {
        if (ligne is null || ligne.EstSysteme) return;
        if (!PeutGerer)
        {
            Echouer(GardeDroits.MessageRefus("retirer une pièce du dossier"));
            return;
        }

        EffacerMessages();
        try
        {
            var deja = ligne.Piece.Utilisations > 0
                ? $" Elle est déjà enregistrée pour {ligne.UtilisationsTexte.ToLowerInvariant()} : cet historique est conservé."
                : string.Empty;
            var confirme = await _modal.ConfirmerAsync(
                "Retirer cette pièce de la liste ?",
                $"« {ligne.Nom} » ne sera plus demandée aux familles.{deja}",
                ct => _service.RetirerAsync(ligne.Piece.Id, ct),
                texteConfirmer: "Retirer", destructif: true);
            if (confirme)
            {
                await ChargerAsync();
                Reussir($"« {ligne.Nom} » est retirée de la liste.");
            }
        }
        catch (Exception ex)
        {
            Echouer(Traduire(ex, EchecEnregistrement));
        }
    }

    private async Task ExecuterAsync(Func<Task> action)
    {
        if (!PeutGerer)
        {
            Echouer(GardeDroits.MessageRefus("modifier les pièces du dossier"));
            return;
        }

        EffacerMessages();
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            Echouer(Traduire(ex, EchecEnregistrement));
        }
    }
}
