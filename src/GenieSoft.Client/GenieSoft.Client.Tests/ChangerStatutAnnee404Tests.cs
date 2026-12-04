using GenieSoft.Client.Services;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>« Ouvrir l'année » en 404 : jamais « L'Api a répondu avec une erreur (404) », mais la vraie cause.</summary>
public class ChangerStatutAnnee404Tests
{
    [Fact]
    public void Un_404_sans_corps_dit_que_le_serveur_n_est_pas_a_jour() =>
        Assert.Equal(ServiceAnneesScolaires.MessageServeurPasAJour, ServiceAnneesScolaires.MessageIntrouvable(""));

    [Fact]
    public void Un_404_avec_message_dit_que_l_annee_n_est_pas_encore_sur_le_serveur() =>
        Assert.Equal(ServiceAnneesScolaires.MessageAnneePasEncoreSurServeur,
            ServiceAnneesScolaires.MessageIntrouvable("{ erreur: introuvable }"));
}
