using GenieSoft.Domain.Enums;

namespace GenieSoft.Application.Inscriptions.Queries.ObtenirInscriptions;

public sealed record InscriptionDto(
    Guid Id, Guid EleveId, Guid AnneeScolaireId, Guid ClasseId, TypeInscription TypeInscription, StatutInscription StatutInscription);
