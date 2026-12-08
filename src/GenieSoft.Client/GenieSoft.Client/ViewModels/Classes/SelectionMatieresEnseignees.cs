using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Classes;

/// <summary>
/// « Matières enseignées » d'une classe (Points 7.2 et 7.3 de l'audit, correctif de fond) : une
/// classe a plusieurs matières, chacune avec son enseignant, et un titulaire (professeur
/// principal) choisi parmi elles. Partagé par « Nouvelle classe » et « Modifier la classe » :
/// même saisie, mêmes règles.
///
/// Le titulaire n'est plus un champ à part avec sa propre matière, mais un <b>drapeau sur l'une des
/// affectations</b> (recommandation validée). <see cref="AppliquerAsync"/> compare l'état saisi à
/// celui d'origine de chaque ligne : une affectation inchangée n'est pas touchée, une affectation
/// décochée ou dont l'enseignant ou le drapeau change est archivée puis, si besoin, recréée
/// (une affectation ne se modifie pas : elle se remplace, coefficient et heures reportés). Il ne
/// subsiste jamais deux titulaires pour la même classe, y compris quand les données en contenaient
/// déjà deux (bug du Point 7.3 avant son correctif).
/// </summary>
public sealed partial class SelectionMatieresEnseignees : ObservableObject
{
    private static readonly StringComparer ComparateurNoms =
        StringComparer.Create(CultureInfo.GetCultureInfo("fr-FR"), ignoreCase: true);

    /// <summary>Affectations archivées pendant l'enregistrement en cours ou un essai précédent : un
    /// nouvel essai après un échec ne les archive pas une seconde fois.</summary>
    private readonly HashSet<Guid> _archivees = [];

    public ObservableCollection<LigneMatiereEnseignee> Lignes { get; } = [];

    /// <summary>Lignes cochées et dotées d'un enseignant : les seules qui peuvent porter le titre de
    /// titulaire. Alimente la liste « Professeur principal ».</summary>
    public ObservableCollection<LigneMatiereEnseignee> TitulairesPossibles { get; } = [];

    [ObservableProperty]
    public partial LigneMatiereEnseignee? Titulaire { get; set; }

    [ObservableProperty]
    public partial string ResumeSelection { get; set; } = "Aucune matière sélectionnée";

    public bool ALignes => Lignes.Count > 0;
    public bool ASelection => Lignes.Any(l => l.EstComplete);

    /// <summary>Levé à chaque changement de coche, d'enseignant ou de titulaire — l'écran s'en sert
    /// pour afficher « Modifications non enregistrées ».</summary>
    public event EventHandler? SelectionModifiee;

    partial void OnTitulaireChanged(LigneMatiereEnseignee? value) => SelectionModifiee?.Invoke(this, EventArgs.Empty);

    /// <summary>Construit une ligne par matière non archivée, triées par nom. <paramref name="existantes"/>
    /// (affectations en place pour la classe) coche les lignes et désigne le titulaire ; vide pour une
    /// nouvelle classe. Peut être rappelé : les lignes sont alors reconstruites.</summary>
    public void Charger(
        IEnumerable<MatiereApiDto> matieres,
        IEnumerable<EnseignantApiDto> enseignants,
        IReadOnlyList<AffectationEnseignantApiDto> existantes)
    {
        foreach (var ligne in Lignes) ligne.PropertyChanged -= SurChangementDeLigne;
        Lignes.Clear();
        _archivees.Clear();

        var tousLesEnseignants = enseignants.ToList();
        var actifs = tousLesEnseignants.Where(e => e.Actif).ToList();

        foreach (var matiere in matieres.Where(m => !m.EstSupprime).OrderBy(m => m.Nom, ComparateurNoms))
        {
            // Une seule affectation par matière est montrée : de préférence celle du titulaire. Une
            // éventuelle seconde (deux enseignants sur la même matière) reste intacte en base.
            var origine = existantes
                .Where(a => a.MatiereId == matiere.Id)
                .OrderByDescending(a => a.ProfesseurPrincipal)
                .FirstOrDefault();
            var enseignantOrigine = origine is null ? null : tousLesEnseignants.FirstOrDefault(e => e.Id == origine.EnseignantId);
            // Travail 23 : seuls ceux qui ont la matière dans leur fiche ; l'enseignant déjà affecté reste, même inactif ou sans la matière.
            var proposes = actifs.Where(e => e.MatiereIds.Contains(matiere.Id)).ToList();
            if (enseignantOrigine is not null && !proposes.Contains(enseignantOrigine)) proposes.Add(enseignantOrigine);

            var ligne = new LigneMatiereEnseignee(matiere, proposes, origine)
            {
                EstCochee = origine is not null,
                Enseignant = enseignantOrigine,
            };
            ligne.PropertyChanged += SurChangementDeLigne;
            Lignes.Add(ligne);
        }

        Titulaire = Lignes.FirstOrDefault(l => l.Origine is { ProfesseurPrincipal: true } && l.EstComplete);
        RecalculerTitulaires();
        OnPropertyChanged(nameof(ALignes));
    }

    /// <summary>Décoche tout et oublie le titulaire — après la création d'une classe, le formulaire
    /// repart vide.</summary>
    public void Reinitialiser()
    {
        Titulaire = null;
        foreach (var ligne in Lignes)
        {
            ligne.EstCochee = false;
            ligne.Enseignant = null;
        }
    }

    private void SurChangementDeLigne(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(LigneMatiereEnseignee.EstCochee) or nameof(LigneMatiereEnseignee.Enseignant))
        {
            RecalculerTitulaires();
            SelectionModifiee?.Invoke(this, EventArgs.Empty);
        }
    }

    private void RecalculerTitulaires()
    {
        var complets = Lignes.Where(l => l.EstComplete).ToList();
        var courant = Titulaire;

        if (!complets.SequenceEqual(TitulairesPossibles))
        {
            TitulairesPossibles.Clear();
            foreach (var ligne in complets) TitulairesPossibles.Add(ligne);
        }

        // La liste déroulante peut avoir vidé sa sélection pendant la reconstruction : on la rétablit
        // si la ligne est toujours un titulaire possible, sinon il n'y a plus de titulaire.
        Titulaire = courant is not null && complets.Contains(courant) ? courant : null;

        var nombre = complets.Count;
        ResumeSelection = nombre switch
        {
            0 => "Aucune matière sélectionnée",
            1 => "1 matière sélectionnée",
            _ => $"{nombre} matières sélectionnées",
        };
        OnPropertyChanged(nameof(ASelection));
    }

    /// <summary>Marque chaque matière cochée sans enseignant d'un message à côté de la ligne.</summary>
    /// <returns>Vrai si toutes les lignes cochées ont un enseignant.</returns>
    public bool Valider()
    {
        var valide = true;
        foreach (var ligne in Lignes)
        {
            if (ligne.EstCochee && ligne.Enseignant is null)
            {
                ligne.Erreur = "Choisissez l'enseignant de cette matière.";
                valide = false;
            }
            else
            {
                ligne.Erreur = null;
            }
        }

        return valide;
    }

    /// <summary>Enregistre la saisie dans les affectations de la classe : retire ce qui est décoché ou
    /// remplacé, ramène à un seul titulaire, crée ce qui est nouveau. Une erreur sur une matière est
    /// consignée sans interrompre les autres ; l'état de chaque ligne suit les opérations réussies, de
    /// sorte qu'un nouvel appel après correction ne refait que le reste, sans doublon.</summary>
    /// <param name="existantes">Affectations non archivées de la classe à l'ouverture (vide pour une
    /// nouvelle classe) — sert à repérer les titulaires en double.</param>
    /// <returns>Une phrase par matière en échec (« Français : … ») ; vide si tout a réussi.</returns>
    public async Task<IReadOnlyList<string>> AppliquerAsync(
        IAffectationEnseignantRepository depot,
        Guid classeId,
        Guid anneeScolaireId,
        IReadOnlyList<AffectationEnseignantApiDto> existantes,
        CancellationToken ct)
    {
        var echecs = new List<string>();
        var titulaire = Titulaire is { EstComplete: true } t ? t : null;

        // 1. Retirer ce qui est décoché ou remplacé (autre enseignant, titulaire ajouté ou retiré).
        foreach (var ligne in Lignes)
        {
            if (ligne.Origine is not { } origine) continue;

            var inchangee = ligne.EstComplete
                && origine.EnseignantId == ligne.Enseignant!.Id
                && origine.ProfesseurPrincipal == ReferenceEquals(ligne, titulaire);
            if (inchangee) continue;

            if (await EssayerAsync(() => depot.ArchiverAffectationEnseignantAsync(origine.Id, ct), ligne.Matiere.Nom, echecs, ct))
            {
                _archivees.Add(origine.Id);
                ligne.DefinirOrigine(null);
            }
        }

        // 2. Un seul titulaire : archiver les autres affectations de titulaire de la classe, y compris
        //    celles qu'aucune ligne n'affiche (doublons hérités, matière archivée).
        if (titulaire is not null)
        {
            var affichees = Lignes.Where(l => l.Origine is not null).Select(l => l.Origine!.Id).ToHashSet();
            foreach (var autre in existantes.Where(a => a.ProfesseurPrincipal && !_archivees.Contains(a.Id) && !affichees.Contains(a.Id)))
            {
                if (await EssayerAsync(() => depot.ArchiverAffectationEnseignantAsync(autre.Id, ct), "Titulaire précédent", echecs, ct))
                {
                    _archivees.Add(autre.Id);
                }
            }
        }

        // 3. Créer ce qui est nouveau.
        foreach (var ligne in Lignes.Where(l => l.EstComplete && l.Origine is null))
        {
            var requete = new CreerAffectationEnseignantApiRequest(
                ligne.Enseignant!.Id, classeId, ligne.Matiere.Id, anneeScolaireId,
                ligne.Coefficient, ligne.HeuresParSemaine, ReferenceEquals(ligne, titulaire));

            try
            {
                var id = await depot.CreerAffectationEnseignantAsync(requete, ct);
                ligne.DefinirOrigine(new AffectationEnseignantApiDto(
                    id, requete.EnseignantId, classeId, requete.MatiereId, anneeScolaireId,
                    requete.Coefficient, requete.HeuresParSemaine, requete.ProfesseurPrincipal));
            }
            catch (Exception ex) when (ErreursOperation.EstAttendue(ex, ct))
            {
                echecs.Add($"{ligne.Matiere.Nom} : {ErreursOperation.MessagePourUtilisateur(ex)}");
            }
        }

        return echecs;
    }

    /// <summary>Les échecs d'<see cref="AppliquerAsync"/> en une suite de phrases terminées par un point,
    /// prêtes à être insérées dans un message.</summary>
    public static string ResumerEchecs(IReadOnlyList<string> echecs) =>
        string.Join(" ", echecs.Select(e => e.EndsWith('.') ? e : e + "."));

    private static async Task<bool> EssayerAsync(Func<Task> operation, string contexte, List<string> echecs, CancellationToken ct)
    {
        try
        {
            await operation();
            return true;
        }
        catch (Exception ex) when (ErreursOperation.EstAttendue(ex, ct))
        {
            echecs.Add($"{contexte} : {ErreursOperation.MessagePourUtilisateur(ex)}");
            return false;
        }
    }
}
