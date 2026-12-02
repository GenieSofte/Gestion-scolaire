using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Domain.Entities;

/// <summary>Période de validité d'un emploi du temps de classe : toute l'année pour une école à l'année, une semaine pour une école qui
/// refait son emploi du temps chaque semaine. Les créneaux s'y rattachent (<see cref="CreneauEdt.PeriodeEdtId"/>). Jamais supprimée,
/// seulement archivée.</summary>
public sealed class PeriodeEdt : EntiteEtablissement
{
    public const string LibelleAnneeEntiere = "Année entière";

    /// <summary>Période courte (moins de 31 jours : une semaine, une quinzaine). Une période courte PERSONNALISE ces jours-là : elle
    /// remplace, pour sa classe, l'emploi du temps d'une période longue (l'année, un trimestre) qui la contient (RAPPORT.md §163).</summary>
    public static bool EstCourte(DateTime debut, DateTime fin) => (fin.Date - debut.Date).TotalDays < 31;

    public Guid ClasseId { get; private set; }
    public Guid AnneeScolaireId { get; private set; }
    public DateTime DateDebut { get; private set; }
    public DateTime DateFin { get; private set; }
    public string? Libelle { get; private set; }

    private PeriodeEdt()
    {
    }

    public PeriodeEdt(Guid etablissementId, Guid classeId, Guid anneeScolaireId, DateTime dateDebut, DateTime dateFin, string? libelle, Guid? id = null)
    {
        Verifier(classeId, anneeScolaireId, dateDebut, dateFin, libelle);

        Id = id ?? Guid.NewGuid();
        EtablissementId = etablissementId;
        ClasseId = classeId;
        AnneeScolaireId = anneeScolaireId;
        DateDebut = DatesCalendaires.Enregistrable(dateDebut);
        DateFin = DatesCalendaires.Enregistrable(dateFin);
        Libelle = string.IsNullOrWhiteSpace(libelle) ? null : libelle.Trim();
        DateCreation = DateTime.UtcNow;
    }

    public void Modifier(DateTime dateDebut, DateTime dateFin, string? libelle, DateTime maintenant)
    {
        Verifier(ClasseId, AnneeScolaireId, dateDebut, dateFin, libelle);
        DateDebut = DatesCalendaires.Enregistrable(dateDebut);
        DateFin = DatesCalendaires.Enregistrable(dateFin);
        Libelle = string.IsNullOrWhiteSpace(libelle) ? null : libelle.Trim();
        MarquerModifie(maintenant);
    }

    /// <summary>Identifiant de la période « Année entière » créée par la migration : le même sur le serveur et sur chaque poste hors ligne,
    /// donc jamais de doublon. Les 4 premiers groupes de la classe + le dernier groupe de l'année, calculable aussi en SQL
    /// (migrations <c>PeriodesEmploiDuTemps</c>).</summary>
    public static Guid IdAnneeEntiere(Guid classeId, Guid anneeScolaireId) =>
        Guid.Parse(classeId.ToString("D")[..24] + anneeScolaireId.ToString("D")[24..]);

    public bool Contient(DateTime jour)
    {
        var j = DatesCalendaires.Normaliser(jour);
        return DatesCalendaires.Normaliser(DateDebut) <= j && j <= DatesCalendaires.Normaliser(DateFin);
    }

    /// <summary>Décalage vers la période suivante : la durée arrondie à la semaine entière (lundi-vendredi → lundi suivant).</summary>
    public TimeSpan DecalageVersSuivante()
    {
        var jours = (DatesCalendaires.Normaliser(DateFin) - DatesCalendaires.Normaliser(DateDebut)).Days + 1;
        return TimeSpan.FromDays((jours + 6) / 7 * 7);
    }

    /// <summary>Règles rejouées par le serveur au push : la fusion par réflexion contourne le constructeur.</summary>
    public static void Verifier(Guid classeId, Guid anneeScolaireId, DateTime dateDebut, DateTime dateFin, string? libelle)
    {
        if (classeId == Guid.Empty)
            throw new DomainException("La classe de la période est obligatoire.");
        if (anneeScolaireId == Guid.Empty)
            throw new DomainException("L'année scolaire de la période est obligatoire.");
        if (DatesCalendaires.Normaliser(dateFin) < DatesCalendaires.Normaliser(dateDebut))
            throw new DomainException("La date de fin de la période ne peut pas précéder sa date de début.");
        Garde.Longueur(libelle, 100, "Le libellé de la période");
    }

    public static void VerifierDansAnnee(DateTime dateDebut, DateTime dateFin, AnneeScolaire annee)
    {
        if (DatesCalendaires.Normaliser(dateDebut) < DatesCalendaires.Normaliser(annee.DateDebut)
            || DatesCalendaires.Normaliser(dateFin) > DatesCalendaires.Normaliser(annee.DateFin))
            throw new DomainException($"La période doit être comprise dans l'année scolaire {annee.Libelle}.");
    }

    /// <summary>Deux périodes non archivées d'une même classe ne se chevauchent pas (bornes incluses), sauf une période courte dans une
    /// longue : c'est une semaine personnalisée, qui remplace la longue ces jours-là (RAPPORT.md §163). Rejoué par le serveur au push.</summary>
    public static void VerifierSansChevauchement(PeriodeEdt periode, IEnumerable<PeriodeEdt> autres)
    {
        if (periode.EstSupprime) return;
        var debut = DatesCalendaires.Normaliser(periode.DateDebut);
        var fin = DatesCalendaires.Normaliser(periode.DateFin);
        var courte = EstCourte(periode.DateDebut, periode.DateFin);
        var conflit = autres.FirstOrDefault(p => p.Id != periode.Id && !p.EstSupprime && p.ClasseId == periode.ClasseId
            && EstCourte(p.DateDebut, p.DateFin) == courte
            && DatesCalendaires.Normaliser(p.DateDebut) <= fin && debut <= DatesCalendaires.Normaliser(p.DateFin));
        if (conflit is not null)
            throw new DomainException(
                $"Cette période chevauche « {conflit.Libelle ?? "sans libellé"} » ({conflit.DateDebut:dd/MM/yyyy} – {conflit.DateFin:dd/MM/yyyy}) de la même classe.");
    }
}
