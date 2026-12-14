using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Regles;

/// <summary>Travail 12d : prépare l'année suivante à partir d'une année existante. Nouvelle année « En préparation », mêmes
/// classes (vides), mêmes périodes de notation décalées de la durée qui sépare les deux années. Rien n'est modifié dans l'année
/// source ; les élèves s'inscrivent ensuite dans les nouvelles classes.</summary>
public static class PassageAnnee
{
    public sealed record Resultat(AnneeScolaire Annee, IReadOnlyList<Classe> Classes, IReadOnlyList<PeriodeNotation> Periodes);

    public static Resultat Preparer(AnneeScolaire source, IEnumerable<Classe> classesSource, IEnumerable<PeriodeNotation> periodesSource,
        IEnumerable<AnneeScolaire> existantes, string libelle, DateTime debut, DateTime fin, DateTime? aujourdHui = null)
    {
        if (source.EstSupprime)
            throw new DomainException("L'année de départ est archivée : choisissez une autre année.");

        ReglesAnneeScolaire.Valider(libelle, debut, fin,
            ReglesAnneeScolaire.Existantes(existantes), aujourdHui: aujourdHui)
            .LeverSiInvalide();

        var annee = new AnneeScolaire(source.EtablissementId, TexteNormalise.Nettoyer(libelle), DatesCalendaires.Enregistrable(debut),
            DatesCalendaires.Enregistrable(fin),
            AnneeScolaire.IdentifiantLibre(source.EtablissementId, debut, fin, id => existantes.Any(a => a.Id == id)));
        var decalage = annee.DateDebut.Date - source.DateDebut.Date;

        var classes = classesSource
            .Where(c => c.AnneeScolaireId == source.Id && !c.EstSupprime)
            .OrderBy(c => c.Nom)
            .Select(c => new Classe(c.EtablissementId, c.Nom, c.NiveauClasseId, annee.Id, c.Cycle, c.TypeEnseignement, c.FiliereId, c.Capacite, c.Salle))
            .ToList();

        var periodes = periodesSource
            .Where(p => p.AnneeScolaireId == source.Id && !p.EstSupprime)
            .OrderBy(p => p.DateDebut)
            .Select(p => new PeriodeNotation(p.EtablissementId, annee.Id, p.Nom, Borner(p.DateDebut + decalage, annee), Borner(p.DateFin + decalage, annee)))
            .ToList();

        return new Resultat(annee, classes, periodes);
    }

    // Une période décalée ne doit jamais sortir de la nouvelle année (années de durées différentes).
    private static DateTime Borner(DateTime date, AnneeScolaire annee) =>
        date < annee.DateDebut ? annee.DateDebut : date > annee.DateFin ? annee.DateFin : date;
}
