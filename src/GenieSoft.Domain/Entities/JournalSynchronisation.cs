using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class JournalSynchronisation : EntiteEtablissement
{
    public Guid AppareilId { get; private set; }
    public DateTime DebutSync { get; private set; }
    public DateTime? FinSync { get; private set; }
    public int? EnregistrementsPousses { get; private set; }
    public int? EnregistrementsTires { get; private set; }
    public StatutSynchronisation Statut { get; private set; }

    private JournalSynchronisation()
    {
    }

    public JournalSynchronisation(Guid etablissementId, Guid appareilId, DateTime debutSync)
    {
        if (appareilId == Guid.Empty)
            throw new DomainException("L'appareil est obligatoire.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        AppareilId = appareilId;
        DebutSync = debutSync;
        Statut = StatutSynchronisation.EnCours;
        DateCreation = DateTime.UtcNow;
    }

    public void Terminer(int enregistrementsPousses, int enregistrementsTires, DateTime finSync, DateTime maintenant)
    {
        if (Statut != StatutSynchronisation.EnCours)
            throw new DomainException("Seule une synchronisation en cours peut être terminée.");
        if (enregistrementsPousses < 0)
            throw new DomainException("Le nombre d'enregistrements poussés ne peut pas être négatif.");
        if (enregistrementsTires < 0)
            throw new DomainException("Le nombre d'enregistrements tirés ne peut pas être négatif.");

        EnregistrementsPousses = enregistrementsPousses;
        EnregistrementsTires = enregistrementsTires;
        FinSync = finSync;
        Statut = StatutSynchronisation.Terminee;
        MarquerModifie(maintenant);
    }

    public void Echouer(DateTime finSync, DateTime maintenant)
    {
        if (Statut != StatutSynchronisation.EnCours)
            throw new DomainException("Seule une synchronisation en cours peut être marquée en échec.");

        FinSync = finSync;
        Statut = StatutSynchronisation.Echouee;
        MarquerModifie(maintenant);
    }
}
