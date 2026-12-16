using System.Printing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using SMZ.Conta.App.Models;

namespace SMZ.Conta.App.Printing;

public sealed class LibrettoSommozzatorePrintService
{
    public void Print(Personale persona, IReadOnlyList<RegistroImmersioneRiga> immersioni, int anno)
    {
        var dialog = new PrintDialog { PrintTicket = { PageOrientation = PageOrientation.Portrait,
            PageMediaSize = new PageMediaSize(PageMediaSizeName.ISOA4) } };
        if (dialog.ShowDialog() == true)
            dialog.PrintDocument(BuildPaginator(persona, immersioni, anno), $"Libretto sommozzatore {anno:D4} - {persona.NominativoCompleto}");
    }

    public DocumentPaginator BuildPaginator(Personale persona, IReadOnlyList<RegistroImmersioneRiga> immersioni, int anno)
    {
        if (anno is < 1 or > 9999) throw new ArgumentOutOfRangeException(nameof(anno));
        var ordered = immersioni.Where(item => item.DataServizio.Year == anno && item.PerId == persona.PerId && !item.OperatoreEsterno)
            .OrderBy(item => item.DataServizio).ThenBy(item => item.ServizioGiornalieroId).ThenBy(item => item.NumeroImmersione).ToList();
        FlowDocument Sheet() => new() { FontFamily = PrintTheme.DocumentFont, FontSize = 10.5,
            PagePadding = new Thickness(40), Foreground = PrintTheme.TextBrush };
        var sheets = new List<FlowDocument>();
        var cover = Sheet();
        cover.Blocks.Add(PrintTheme.RepublicEmblem(56));
        cover.Blocks.Add(Text("LIBRETTO DEL SOMMOZZATORE", 20));
        cover.Blocks.Add(Text($"{QualificaFormatter.Abbrevia(persona.Qualifica)} {persona.NominativoCompleto}".Trim(), 17));
        cover.Blocks.Add(Text($"PerID: {persona.PerId}\nBrevetto SMZ: {persona.NumeroBrevettoSmz}\nData di nascita: {persona.DataNascita:dd/MM/yyyy}\nLuogo di nascita: {persona.LuogoNascita}", 12));
        cover.Blocks.Add(Text($"Anno {anno:D4}", 18));
        sheets.Add(cover);

        var abilitazioni = persona.Abilitazioni.OrderBy(item => item.Tipo?.Categoria, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(item => item.Tipo?.Descrizione, StringComparer.CurrentCultureIgnoreCase).ToList();
        foreach (var chunk in abilitazioni.Chunk(14).DefaultIfEmpty(Array.Empty<PersonaleAbilitazione>()))
        {
            var sheet = Sheet();
            sheet.Blocks.Add(Text("ABILITAZIONI", 17));
            sheet.Blocks.Add(Text($"{QualificaFormatter.Abbrevia(persona.Qualifica)} {persona.NominativoCompleto} - Anno {anno:D4}", 12));
            sheet.Blocks.Add(new Paragraph(new Run("Abilitazioni registrate in anagrafica, con le relative date e annotazioni."))
            { Margin = new Thickness(0, 0, 0, 12) });
            var table = CreateTable(236, 70, 55, 90, 90, 172);
            AddRow(table, true, "ABILITAZIONE", "LIVELLO", "PROF. MAX", "CONSEGUIMENTO", "SCADENZA", "NOTE");
            if (chunk.Length == 0) AddEmptyRow(table, "Nessuna abilitazione registrata in anagrafica.");
            foreach (var abilitazione in chunk)
            {
                var descrizione = abilitazione.Tipo?.Descrizione;
                if (string.IsNullOrWhiteSpace(descrizione)) descrizione = abilitazione.Tipo?.Codice;
                if (string.IsNullOrWhiteSpace(descrizione)) descrizione = $"Abilitazione n. {abilitazione.TipoAbilitazioneId}";
                var row = AddRow(table, false,
                    descrizione,
                    Valore(abilitazione.Livello), abilitazione.ProfonditaMetri is { } profondita ? $"{profondita} m" : "—",
                    abilitazione.DataConseguimento?.ToString("dd/MM/yyyy") ?? "—",
                    abilitazione.DataScadenza?.ToString("dd/MM/yyyy") ?? "—", abilitazione.Note);
                PrintTheme.ApplyPersonBackground(row, table.RowGroups[0].Rows.Count % 2 == 1);
            }
            sheet.Blocks.Add(table);
            sheet.Blocks.Add(Text($"Libretto SMZ - Anno {anno:D4} - Pagina {sheets.Count + 1}", 10));
            sheets.Add(sheet);
        }

        var progressivo = 0;
        foreach (var chunk in ordered.GroupBy(i => i.ServizioImmersioneId).Chunk(12)
                     .DefaultIfEmpty(Array.Empty<IGrouping<long, RegistroImmersioneRiga>>()))
        {
            var sheet = Sheet();
            sheet.Blocks.Add(Text($"IMMERSIONI - ANNO {anno:D4}", 16));
            sheet.Blocks.Add(Text($"{QualificaFormatter.Abbrevia(persona.Qualifica)} {persona.NominativoCompleto}", 12));
            var table = CreateTable(.4, 1, 1.65, 2.1, 2.1, 1.1, .55, .5);
            AddRow(table, true, "N.", "DATA", "LOCALITÀ", "SCOPO", "DIRETTORE IMMERSIONE", "APPARATO", "PROF.", "ORE");
            if (chunk.Length == 0) AddEmptyRow(table, $"Nessuna immersione registrata nell'anno {anno:D4}.");
            foreach (var dive in chunk)
            {
                progressivo++;
                foreach (var r in dive)
                {
                    var row = AddRow(table, false, progressivo.ToString(), r.DataServizioDescrizione,
                        r.Localita, r.ScopoImmersione, r.DirettoreImmersioneDisplay,
                        r.Apparato, r.ProfonditaDisplay, r.OreImmersioneDisplay);
                    PrintTheme.ApplyPersonBackground(row, progressivo % 2 == 0);
                }
            }
            sheet.Blocks.Add(table);
            sheet.Blocks.Add(Text($"Libretto SMZ - Anno {anno:D4} - Pagina {sheets.Count + 1}", 10));
            sheets.Add(sheet);
        }
        return new SingleSheetDocumentPaginator(sheets, SingleSheetDocumentPaginator.A4);
    }

    private static Paragraph Text(string text, double size) => new(new Run(text))
    { FontSize = size, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 12, 0, 14) };

    private static string Valore(string text) => string.IsNullOrWhiteSpace(text) ? "—" : text;

    private static Table CreateTable(params double[] widths)
    {
        var table = new Table { CellSpacing = 0 };
        foreach (var width in widths)
            table.Columns.Add(new TableColumn { Width = new GridLength(width / widths.Sum() * (SingleSheetDocumentPaginator.A4.Width - 80)) });
        table.RowGroups.Add(new TableRowGroup());
        return table;
    }

    private static void AddEmptyRow(Table table, string message)
    {
        var row = new TableRow();
        row.Cells.Add(new TableCell(new Paragraph(new Run(message)))
        { ColumnSpan = table.Columns.Count, Padding = new Thickness(8), BorderBrush = PrintTheme.BorderBrush, BorderThickness = new Thickness(.5) });
        table.RowGroups[0].Rows.Add(row);
    }

    private static TableRow AddRow(Table table, bool header, params string[] cells)
    {
        var row = new TableRow();
        foreach (var text in cells)
            row.Cells.Add(new TableCell(new Paragraph(new Run(text))
            { Margin = new Thickness(0), TextAlignment = header ? TextAlignment.Center : TextAlignment.Left })
            { BorderBrush = PrintTheme.BorderBrush, BorderThickness = new Thickness(.5),
                Padding = new Thickness(3, 5, 3, 5), FontWeight = header ? FontWeights.Bold : FontWeights.Normal,
                Background = header ? PrintTheme.HeaderBackground : null });
        table.RowGroups[0].Rows.Add(row);
        return row;
    }
}
