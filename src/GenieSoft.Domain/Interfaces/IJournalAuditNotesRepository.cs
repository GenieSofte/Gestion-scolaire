using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IJournalAuditNotesRepository
{
    void Ajouter(JournalAuditNotes entree);
}
