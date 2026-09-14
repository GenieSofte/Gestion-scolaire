using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfJournalAuditNotesRepository : IJournalAuditNotesRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfJournalAuditNotesRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public void Ajouter(JournalAuditNotes entree) => _contexte.JournalAuditNotes.Add(entree);
}
