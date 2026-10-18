using FluentValidation;
using GenieSoft.Domain.Entities;

namespace GenieSoft.Application.Eleves.Commands.CreerEleve;

public sealed class CreerEleveValidator : AbstractValidator<CreerEleveCommand>
{
    public CreerEleveValidator()
    {
        RuleFor(x => x.EtablissementId).NotEmpty();
        RuleFor(x => x.NumeroMatricule).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Prenom).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Nom).NotEmpty().MaximumLength(100);
        RuleFor(x => x.StatutEleveId).NotEmpty();
        RuleFor(x => x.Sexe).MaximumLength(10);
        RuleFor(x => x.LieuNaissance).MaximumLength(100);
        RuleFor(x => x.EtablissementPrecedent).MaximumLength(150);
        RuleFor(x => x.PhotoNomFichier).MaximumLength(260);
        RuleFor(x => x.Adresse).MaximumLength(Eleve.LongueurAdresseMax);
    }
}
