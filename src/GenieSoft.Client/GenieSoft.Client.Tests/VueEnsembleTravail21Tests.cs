using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using GenieSoft.Client.ViewModels.Notes;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Travail 21c : ligne de synthèse par évaluation et export de la vue d'ensemble.</summary>
public class VueEnsembleTravail21Tests
{
    [Fact]
    public void Synthese_moyenne_extremes_et_reussite_sur_le_bareme()
    {
        var s = NotesViewModel.StatistiquesDe([30m, 20m, 0m, 40m], 40m); // 15, 10, 0, 20 sur 20

        Assert.Equal("22,5", s.Moyenne);
        Assert.Equal("40", s.PlusForte);
        Assert.Equal("0", s.PlusFaible);
        Assert.Equal("75 %", s.Reussite);
    }

    [Fact]
    public void Synthese_sans_note_affiche_des_tirets()
    {
        Assert.Equal(new StatistiqueEvaluation("—", "—", "—", "—"), NotesViewModel.StatistiquesDe([], 20m));
    }

    private static ExportVueEnsembleNotes Export() => new(
        "Notes — Maths", "6e A · Maths · Trimestre 1", ["Devoir 1 (/20 · ×2)"],
        [new LigneVueEnsemble(Guid.NewGuid(), "Awa DIOP", "AD", "M1", [new CelluleLecture("14,5", false, false)], "14,5", "—")],
        [new StatistiqueEvaluation("14,5", "14,5", "14,5", "100 %")], "14,5 / 20", new DateTime(2026, 12, 7, 10, 0, 0));

    [Fact]
    public void Tableau_titres_eleves_puis_quatre_lignes_de_synthese()
    {
        var t = Export().Tableau();

        Assert.Equal(["Élève", "Devoir 1 (/20 · ×2)", "Moy. provisoire", "Moy. officielle"], t[0]);
        Assert.Equal(["Awa DIOP", "14,5", "14,5", "—"], t[1]);
        Assert.Equal(6, t.Count);
        Assert.Equal("100 %", t[5][1]);
    }

    [Fact]
    public void Excel_et_pdf_s_ecrivent()
    {
        using var xlsx = new MemoryStream();
        Export().EcrireExcel(xlsx);
        xlsx.Position = 0;
        using (var zip = new ZipArchive(xlsx))
        {
            var feuille = new StreamReader(zip.GetEntry("xl/worksheets/sheet1.xml")!.Open()).ReadToEnd();
            Assert.Contains("Awa DIOP", feuille);
            Assert.Contains("<v>14.5</v>", feuille); // les notes restent des nombres
        }

        using var pdf = new MemoryStream();
        Export().EcrirePdf(pdf);
        Assert.StartsWith("%PDF", System.Text.Encoding.ASCII.GetString(pdf.ToArray(), 0, 4));
    }
}
