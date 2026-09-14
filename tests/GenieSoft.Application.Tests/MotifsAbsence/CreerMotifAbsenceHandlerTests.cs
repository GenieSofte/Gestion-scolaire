using GenieSoft.Application.MotifsAbsence.Commands.CreerMotifAbsence;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.MotifsAbsence;

public class CreerMotifAbsenceHandlerTests
{
    [Fact]
    public async Task Handle_cree_un_motif_absence_et_retourne_son_identifiant()
    {
        var motifs = new Mock<IMotifAbsenceRepository>();
        MotifAbsence? capture = null;
        motifs.Setup(m => m.Ajouter(It.IsAny<MotifAbsence>())).Callback<MotifAbsence>(m => capture = m);
        var uow = new Mock<IUnitOfWork>();

        var handler = new CreerMotifAbsenceHandler(motifs.Object, uow.Object);
        var etablissementId = Guid.NewGuid();
        var commande = new CreerMotifAbsenceCommand("MALADIE", "Maladie", false, etablissementId);

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        Assert.NotNull(capture);
        Assert.Equal("MALADIE", capture!.Code);
        motifs.Verify(m => m.Ajouter(It.IsAny<MotifAbsence>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
