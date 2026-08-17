using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using TimeSmart.Application;
using TimeSmart.Domain;

namespace TimeSmart.Desktop.Services;

/// <summary>
/// Produit le récapitulatif mensuel en PDF.
/// </summary>
/// <remarks>
/// Ce document est destiné à être transmis (employeur, comptabilité) : il porte donc le
/// nom de la personne, le mois couvert et les totaux, et non seulement la liste des
/// journées. Les durées y sont écrites en heures et minutes, forme lisible par un
/// humain, contrairement au CSV qui vise un tableur.
/// </remarks>
public static class PdfExportWriter
{
    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    private const string Gris = "#5F646A";
    private const string GrisClair = "#EBEDEF";
    private const string Vert = "#1E7546";
    private const string Rouge = "#A43B38";

    public static void Write(
        string path, IReadOnlyList<WorkDayExportRow> rows, DateOnly month, string fullName)
    {
        var travaille = rows.Aggregate(TimeSpan.Zero, (total, r) => total + r.WorkedDuration);
        var prevu = rows.Aggregate(TimeSpan.Zero, (total, r) => total + r.ExpectedDuration);
        var ecart = travaille - prevu;
        var libelleMois = month.ToDateTime(TimeOnly.MinValue).ToString("MMMM yyyy", French);
        libelleMois = char.ToUpperInvariant(libelleMois[0]) + libelleMois[1..];

        Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(1.8f, Unit.Centimetre);
                page.DefaultTextStyle(style => style.FontSize(9.5f));

                page.Header().Column(colonne =>
                {
                    colonne.Item().Row(ligne =>
                    {
                        ligne.RelativeItem().Column(gauche =>
                        {
                            gauche.Item().Text("Relevé d'heures").FontSize(18).SemiBold();
                            gauche.Item().PaddingTop(2).Text(libelleMois).FontSize(11).FontColor(Gris);
                        });
                        ligne.ConstantItem(200).AlignRight().Column(droite =>
                        {
                            droite.Item().AlignRight().Text(fullName).FontSize(11).SemiBold();
                            droite.Item().AlignRight().PaddingTop(2)
                                .Text($"Établi le {DateTime.Today.ToString("d MMMM yyyy", French)}")
                                .FontSize(9).FontColor(Gris);
                        });
                    });
                    colonne.Item().PaddingTop(12).LineHorizontal(1).LineColor(GrisClair);
                });

                page.Content().PaddingVertical(14).Column(colonne =>
                {
                    colonne.Item().PaddingBottom(14).Row(ligne =>
                    {
                        ligne.RelativeItem().Element(c => Total(c, "Heures travaillées", Formater(travaille), null));
                        ligne.RelativeItem().Element(c => Total(c, "Heures prévues", Formater(prevu), null));
                        ligne.RelativeItem().Element(c => Total(
                            c, "Écart", FormaterSigne(ecart), ecart >= TimeSpan.Zero ? Vert : Rouge));
                        ligne.RelativeItem().Element(c => Total(
                            c, "Journées saisies", rows.Count.ToString(CultureInfo.InvariantCulture), null));
                    });

                    if (rows.Count == 0)
                    {
                        colonne.Item().PaddingTop(30).AlignCenter()
                            .Text("Aucune journée saisie sur ce mois.").FontColor(Gris);
                        return;
                    }

                    colonne.Item().Table(table =>
                    {
                        table.ColumnsDefinition(colonnes =>
                        {
                            colonnes.ConstantColumn(78);   // Date
                            colonnes.ConstantColumn(46);   // Début
                            colonnes.ConstantColumn(46);   // Fin
                            colonnes.ConstantColumn(46);   // Pause
                            colonnes.ConstantColumn(56);   // Travaillé
                            colonnes.ConstantColumn(50);   // Prévu
                            colonnes.ConstantColumn(52);   // Écart
                            colonnes.RelativeColumn();     // Note
                        });

                        table.Header(entete =>
                        {
                            foreach (var titre in new[]
                                     { "Date", "Début", "Fin", "Pause", "Travaillé", "Prévu", "Écart", "Note" })
                            {
                                entete.Cell().Element(CelluleEntete).Text(titre).SemiBold().FontColor(Gris);
                            }
                        });

                        foreach (var row in rows)
                        {
                            var jour = row.Date.ToDateTime(TimeOnly.MinValue).ToString("ddd dd/MM", French);

                            table.Cell().Element(Cellule).Text(jour);
                            table.Cell().Element(Cellule).Text(row.StartTime.ToString("HH\\:mm", CultureInfo.InvariantCulture));
                            table.Cell().Element(Cellule).Text(row.EndTime.ToString("HH\\:mm", CultureInfo.InvariantCulture));
                            table.Cell().Element(Cellule).Text(Formater(row.BreakDuration));
                            table.Cell().Element(Cellule).Text(Formater(row.WorkedDuration)).SemiBold();
                            table.Cell().Element(Cellule).Text(Formater(row.ExpectedDuration)).FontColor(Gris);
                            table.Cell().Element(Cellule)
                                .Text(FormaterSigne(row.Delta))
                                .FontColor(row.Status == WorkDayStatus.Deficit ? Rouge : Vert);
                            table.Cell().Element(Cellule).Text(row.Note ?? string.Empty).FontColor(Gris);
                        }
                    });
                });

                page.Footer().AlignCenter().Text(texte =>
                {
                    texte.DefaultTextStyle(style => style.FontSize(8.5f).FontColor(Gris));
                    texte.Span("TimeSmart · page ");
                    texte.CurrentPageNumber();
                    texte.Span(" / ");
                    texte.TotalPages();
                });
            });
        }).GeneratePdf(path);
    }

    private static void Total(IContainer container, string libelle, string valeur, string? couleur)
    {
        container.Column(colonne =>
        {
            colonne.Item().Text(libelle).FontSize(8.5f).FontColor(Gris);
            var texte = colonne.Item().PaddingTop(3).Text(valeur).FontSize(15).SemiBold();
            if (couleur is not null)
                texte.FontColor(couleur);
        });
    }

    private static IContainer CelluleEntete(IContainer container) =>
        container.BorderBottom(1).BorderColor(GrisClair).PaddingVertical(5).PaddingRight(4);

    private static IContainer Cellule(IContainer container) =>
        container.BorderBottom(1).BorderColor(GrisClair).PaddingVertical(4).PaddingRight(4);

    // Le PDF est lu par un humain : on garde les heures et minutes, indépendamment du
    // format choisi dans l'application pour l'affichage à l'écran.
    private static string Formater(TimeSpan duree) =>
        $"{(int)duree.Duration().TotalHours}h{duree.Duration().Minutes:00}";

    private static string FormaterSigne(TimeSpan duree) =>
        (duree < TimeSpan.Zero ? "−" : "+") + Formater(duree);
}
