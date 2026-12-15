using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Ce que deviendra un fichier : posé sur un élève sans photo, remplaçant sa photo, ou ignoré (et pourquoi).</summary>
public enum EtatImportPhoto
{
    Nouvelle,
    Remplace,
    Ignore,
}

/// <summary>Un fichier choisi, et l'élève qu'il désigne par son nom (le matricule).</summary>
public sealed partial class LigneImportPhoto : ObservableObject
{
    public LigneImportPhoto(string nomFichier, string? nomEleve, Guid? eleveId, EtatImportPhoto etat, string message, byte[]? jpeg)
    {
        NomFichier = nomFichier;
        NomEleve = nomEleve;
        EleveId = eleveId;
        Etat = etat;
        Message = message;
        Jpeg = jpeg;
    }

    public string NomFichier { get; }
    public string? NomEleve { get; }
    public Guid? EleveId { get; }
    public byte[]? Jpeg { get; }

    [ObservableProperty]
    public partial EtatImportPhoto Etat { get; set; }

    [ObservableProperty]
    public partial string Message { get; set; }

    /// <summary>Rempli après l'import : la photo est enregistrée.</summary>
    [ObservableProperty]
    public partial bool? Reussi { get; set; }

    public bool EstImportable => Etat != EtatImportPhoto.Ignore && Jpeg is not null && EleveId is not null;
}

/// <summary>
/// Modale « Importer des photos » de la liste des élèves (RAPPORT.md §127.6, lot 5). Le jour de la photo, le photographe livre un dossier dont chaque
/// fichier porte le matricule de l'élève (« CSB-0042.jpg ») : on choisit les fichiers, la modale les associe aux élèves, les normalise et montre ce qui
/// va se passer AVANT d'enregistrer ; puis un rapport par fichier. Un fichier sans élève, refusé ou en double est ignoré, jamais bloquant.
/// </summary>
public partial class ImporterPhotosViewModel : ModalViewModelBase<bool>
{
    /// <summary>Une école de 1 500 élèves importe classe par classe : au-delà, le choix est sans doute une erreur (dossier entier du téléphone).</summary>
    public const int FichiersMax = 500;

    private readonly IEleveRepository _eleves;
    private readonly IServicePhotoEleve _photos;

    public ImporterPhotosViewModel(IEleveRepository eleves, IServicePhotoEleve photos)
    {
        _eleves = eleves;
        _photos = photos;
    }

    public ObservableCollection<LigneImportPhoto> Lignes { get; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ImporterCommand))]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstChoix))]
    [NotifyCanExecuteChangedFor(nameof(ImporterCommand))]
    public partial bool EstAnalyse { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstChoix))]
    public partial bool EstTermine { get; set; }

    public bool EstChoix => !EstAnalyse && !EstTermine;

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    [ObservableProperty]
    public partial string? TexteResume { get; set; }

    public int NombreImportables => Lignes.Count(l => l.EstImportable);

    public string TexteImporter => NombreImportables > 1 ? $"Importer {NombreImportables} photos" : "Importer la photo";

    /// <summary>Analyse les fichiers choisis : élève désigné par le matricule, photo normalisée, photo existante remplacée ou non.</summary>
    public async Task AnalyserAsync(IReadOnlyList<(string Nom, byte[] Contenu)> fichiers)
    {
        MessageErreur = null;
        if (fichiers.Count == 0) return;
        if (fichiers.Count > FichiersMax)
        {
            MessageErreur = $"{fichiers.Count} fichiers choisis : {FichiersMax} au plus à la fois. Importez classe par classe.";
            return;
        }

        EstEnCours = true;
        try
        {
            var eleves = await _eleves.ObtenirElevesAsync(CancellationToken.None);
            var parMatricule = eleves
                .Where(e => !string.IsNullOrWhiteSpace(e.NumeroMatricule))
                .GroupBy(e => e.NumeroMatricule!.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
            var designes = fichiers
                .Select(f => parMatricule.GetValueOrDefault(Path.GetFileNameWithoutExtension(f.Nom).Trim()))
                .OfType<EleveApiDto>()
                .Select(e => e.Id)
                .Distinct()
                .ToList();
            var existantes = await _photos.ObtenirPlusieursAsync(designes, CancellationToken.None);
            var peutRemplacer = GardeDroits.Autorise(CodesPermission.EleveModifier);

            Lignes.Clear();
            var dejaVus = new HashSet<Guid>();
            foreach (var (nom, contenu) in fichiers.OrderBy(f => f.Nom, StringComparer.OrdinalIgnoreCase))
            {
                var matricule = Path.GetFileNameWithoutExtension(nom).Trim();
                if (!parMatricule.TryGetValue(matricule, out var eleve))
                {
                    Lignes.Add(new LigneImportPhoto(nom, null, null, EtatImportPhoto.Ignore,
                        $"Aucun élève n'a le matricule « {matricule} » : renommez le fichier avec le matricule de l'élève.", null));
                    continue;
                }

                var nomEleve = $"{eleve.Prenom} {eleve.Nom}";
                if (!dejaVus.Add(eleve.Id))
                {
                    Lignes.Add(new LigneImportPhoto(nom, nomEleve, eleve.Id, EtatImportPhoto.Ignore,
                        "Un autre fichier porte déjà ce matricule : un seul est importé.", null));
                    continue;
                }

                byte[] jpeg;
                try
                {
                    using var flux = new MemoryStream(contenu);
                    jpeg = await _photos.PreparerAsync(flux, nom, CancellationToken.None);
                }
                catch (PhotoInvalideException ex)
                {
                    Lignes.Add(new LigneImportPhoto(nom, nomEleve, eleve.Id, EtatImportPhoto.Ignore, ex.Message, null));
                    continue;
                }

                if (!existantes.ContainsKey(eleve.Id))
                    Lignes.Add(new LigneImportPhoto(nom, nomEleve, eleve.Id, EtatImportPhoto.Nouvelle, "Nouvelle photo.", jpeg));
                else if (peutRemplacer)
                    Lignes.Add(new LigneImportPhoto(nom, nomEleve, eleve.Id, EtatImportPhoto.Remplace, "Remplace la photo actuelle.", jpeg));
                else
                    Lignes.Add(new LigneImportPhoto(nom, nomEleve, eleve.Id, EtatImportPhoto.Ignore,
                        "L'élève a déjà une photo, et vous n'avez pas le droit de modifier sa fiche.", null));
            }

            TexteResume = Resume();
            EstAnalyse = true;
            OnPropertyChanged(nameof(NombreImportables));
            OnPropertyChanged(nameof(TexteImporter));
        }
        catch (Exception ex)
        {
            MessageErreur = $"Les fichiers n'ont pas pu être analysés : {TraducteurErreurs.VersMessageHumain(ex)}";
        }
        finally
        {
            EstEnCours = false;
        }
    }

    /// <summary>« 38 nouvelles photos · 2 remplacements · 3 fichiers ignorés ».</summary>
    private string Resume()
    {
        var nouvelles = Lignes.Count(l => l.Etat == EtatImportPhoto.Nouvelle);
        var remplacements = Lignes.Count(l => l.Etat == EtatImportPhoto.Remplace);
        var ignores = Lignes.Count(l => l.Etat == EtatImportPhoto.Ignore);
        var parties = new List<string> { $"{nouvelles} nouvelle{S(nouvelles)} photo{S(nouvelles)}" };
        if (remplacements > 0) parties.Add($"{remplacements} remplacement{S(remplacements)}");
        if (ignores > 0) parties.Add($"{ignores} fichier{S(ignores)} ignoré{S(ignores)}");
        return string.Join(" · ", parties);
    }

    private static string S(int n) => n > 1 ? "s" : string.Empty;

    private bool PeutImporter() => EstAnalyse && !EstEnCours && !EstTermine && NombreImportables > 0;

    [RelayCommand(CanExecute = nameof(PeutImporter))]
    private async Task ImporterAsync()
    {
        EstEnCours = true;
        try
        {
            foreach (var ligne in Lignes.Where(l => l.EstImportable))
            {
                try
                {
                    await _photos.EnregistrerAsync(ligne.EleveId!.Value, ligne.Jpeg!, CancellationToken.None);
                    ligne.Reussi = true;
                    ligne.Message = ligne.Etat == EtatImportPhoto.Remplace ? "Photo remplacée." : "Photo enregistrée.";
                }
                catch (Exception ex)
                {
                    ligne.Reussi = false;
                    ligne.Message = $"Non enregistrée : {TraducteurErreurs.VersMessageHumain(ex)}";
                }
            }

            var reussies = Lignes.Count(l => l.Reussi == true);
            var echecs = Lignes.Count(l => l.Reussi == false);
            TexteResume = $"{reussies} photo{S(reussies)} enregistrée{S(reussies)}"
                          + (echecs > 0 ? $" · {echecs} échec{S(echecs)}" : string.Empty)
                          + ". Enregistré sur ce poste : envoyé au serveur à la prochaine synchronisation.";
            EstTermine = true;
        }
        finally
        {
            EstEnCours = false;
        }
    }

    [RelayCommand]
    private void Recommencer()
    {
        Lignes.Clear();
        EstAnalyse = false;
        TexteResume = null;
    }

    [RelayCommand]
    private void Annuler()
    {
        if (!EstEnCours) Fermer(false);
    }

    [RelayCommand]
    private void Terminer() => Fermer(Lignes.Any(l => l.Reussi == true));
}
