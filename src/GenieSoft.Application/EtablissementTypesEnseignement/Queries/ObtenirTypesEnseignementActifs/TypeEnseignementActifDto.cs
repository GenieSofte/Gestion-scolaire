using GenieSoft.Domain.Enums;

namespace GenieSoft.Application.EtablissementTypesEnseignement.Queries.ObtenirTypesEnseignementActifs;

public sealed record TypeEnseignementActifDto(Guid Id, TypeEnseignement TypeEnseignement, DateTime? DateActivation);
