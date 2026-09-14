using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfJournalAuditRepository : IJournalAuditRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfJournalAuditRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public void Ajouter(JournalAudit entree) => _contexte.JournauxAudit.Add(entree);
}
