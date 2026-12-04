namespace GenieSoft.Application.AnneesScolaires.Queries.ObtenirAnneesScolaires;

public sealed record AnneeScolaireDto(Guid Id, string Libelle, DateTime DateDebut, DateTime DateFin, string Statut = "EnCours");
