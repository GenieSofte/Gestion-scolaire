using System;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

public class TraducteurErreursTests
{
    [Fact]
    public void AppelApiEchoueException_garde_son_message_tel_quel()
    {
        var exception = new AppelApiEchoueException("Le serveur a refusé la requête : quota dépassé.");

        var message = TraducteurErreurs.VersMessageHumain(exception);

        Assert.Equal("Le serveur a refusé la requête : quota dépassé.", message);
    }

    [Fact]
    public void DomainException_garde_son_message_tel_quel()
    {
        var exception = new DomainException("Le matricule est déjà utilisé.");

        var message = TraducteurErreurs.VersMessageHumain(exception);

        Assert.Equal("Le matricule est déjà utilisé.", message);
    }

    [Fact]
    public void Exception_quelconque_devient_un_message_generique_rassurant()
    {
        var exception = new InvalidOperationException("NullReferenceException at line 42 in DbContext.cs");

        var message = TraducteurErreurs.VersMessageHumain(exception);

        Assert.Equal(
            "Une erreur inattendue est survenue. Vos données locales restent en sécurité — réessayez dans quelques instants.",
            message);
    }
}
