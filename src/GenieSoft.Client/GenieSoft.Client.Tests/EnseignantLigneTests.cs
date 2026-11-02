using System;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Enseignants;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>La ligne ouvre la modale « Modifier » : un champ qu'elle ne porte pas serait effacé à l'enregistrement.</summary>
public class EnseignantLigneTests
{
    [Fact]
    public void La_ligne_construite_depuis_la_liste_porte_le_numero_de_carte_d_identite_et_l_experience()
    {
        var dto = new EnseignantApiDto(Guid.NewGuid(), "Fatima", "Souley", Guid.NewGuid(), true, "ENS-001", "Féminin", "90000000",
            "Licence", "Français", "fatima@ecole.ne", [Guid.NewGuid()], NumeroCarteIdentite: "NE-1234567", AnneesExperience: 9);

        var ligne = EnseignantLigne.De(dto);

        Assert.Equal("NE-1234567", ligne.NumeroCarteIdentite);
        Assert.Equal(9, ligne.AnneesExperience);
        Assert.Equal(dto.MatiereIds, ligne.MatiereIds);
        Assert.Equal("Fatima Souley", ligne.Nom);
    }

    [Fact]
    public void La_ligne_construite_depuis_la_fiche_porte_le_numero_de_carte_d_identite_et_l_experience()
    {
        var identite = FicheEnseignantFabrique.Identite() with { NumeroCarteIdentite = "NE-7654321", AnneesExperience = 3 };

        var ligne = EnseignantLigne.De(identite);

        Assert.Equal("NE-7654321", ligne.NumeroCarteIdentite);
        Assert.Equal(3, ligne.AnneesExperience);
        Assert.Equal(identite.Email, ligne.Email);
    }
}
