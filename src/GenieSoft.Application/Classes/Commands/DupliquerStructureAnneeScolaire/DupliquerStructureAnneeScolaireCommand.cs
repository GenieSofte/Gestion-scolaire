using MediatR;

namespace GenieSoft.Application.Classes.Commands.DupliquerStructureAnneeScolaire;

/// <summary>Point 7.4 de l'audit — duplique la structure de classes (et leurs affectations
/// titulaires) d'une année scolaire source vers une année scolaire cible, déjà existante
/// (créée au préalable via Paramètres &gt; Années scolaires). Retourne les identifiants des
/// classes effectivement créées — une classe source dont le nom existe déjà dans l'année
/// cible est ignorée (anti-doublon, voir le handler), pas dupliquée une seconde fois.</summary>
public sealed record DupliquerStructureAnneeScolaireCommand(
    Guid EtablissementId, Guid AnneeSourceId, Guid AnneeCibleId) : IRequest<IReadOnlyList<Guid>>;
