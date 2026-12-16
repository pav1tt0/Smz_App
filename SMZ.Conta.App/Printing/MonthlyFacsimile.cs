using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using SMZ.Conta.App.Models;

namespace SMZ.Conta.App.Printing;

public sealed class MonthlyFacsimile
{
    private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    public required byte[] Docx { get; init; }
    public required byte[] Emblem { get; init; }
    public required string Subject { get; init; }
    public required string Circular { get; init; }
    public required string Declaration { get; init; }
    public required string[] Headers { get; init; }
    public required IReadOnlyList<string[]> Rows { get; init; }
    public IReadOnlyList<bool> RigheAlternate { get; init; } = [];
    public bool IsAssistenza { get; init; }

    private sealed record RigaFacsimile(object ChiavePersona, string[] Valori);

    public static MonthlyFacsimile Assistenza(string period, IReadOnlyList<AssistenzaSmzRiepilogo> rows) =>
        Build(true, period, rows.OrdinaPerQualifica(row => row.Qualifica, row => row.Nominativo, row => row.DataDecorrenzaQualifica, perId: row => row.PerId)
            .Select(row => new RigaFacsimile(row.PerId is > 0 ? row.PerId.Value : (object)row.Nominativo.Trim().ToUpperInvariant(),
                [QualificaFormatter.Abbrevia(row.Qualifica), row.Nominativo, row.DateServizioDescrizione, row.GiornateImpiego.ToString(CultureInfo.CurrentCulture)])).ToList());

    public static MonthlyFacsimile FuoriSede(string period, IEnumerable<IndennitaFuoriSedeSummary> rows) =>
        Build(false, period, rows.OrdinaPerQualifica(row => row.Qualifica, row => row.Nominativo, row => row.DataDecorrenzaQualifica, perId: row => row.PerId)
            .Select(row => new RigaFacsimile(row.PerId,
                [QualificaFormatter.Abbrevia(row.Qualifica), row.Nominativo, row.DateServizioDescrizione, row.GiornateImpiego.ToString(CultureInfo.CurrentCulture)])).ToList());

    private static MonthlyFacsimile Build(bool assistenza, string period, List<RigaFacsimile> sourceRows)
    {
        var rows = sourceRows.Select(row => row.Valori).ToList();
        var alternanza = new AlternanzaPersone<object>();
        var righeAlternate = sourceRows.Select(row => alternanza.IsAlternata(row.ChiavePersona)).ToList();
        var name = assistenza ? "AssistenzaSmz" : "IndennitaFuoriSede";
        using var template = typeof(MonthlyFacsimile).Assembly.GetManifestResourceStream($"SMZ.PrintTemplates.{name}.docx")
            ?? throw new InvalidOperationException("Facsimile mensile non disponibile.");
        using var source = new ZipArchive(template, ZipArchiveMode.Read);
        var document = XDocument.Load(source.GetEntry("word/document.xml")!.Open());
        var body = document.Root!.Element(W + "body")!;
        foreach (var paragraph in body.Elements(W + "p"))
        {
            ReplaceText(paragraph, @"mese\s+di\s+(_{4,})", period.ToUpper(CultureInfo.GetCultureInfo("it-IT")));
            // The supplied SFS form contains a stray letter after 'Nucleo'.
            if (!assistenza) ReplaceText(paragraph, @"(?<=Nucleo)\s+c\s*$", " ");
        }
        var tables = body.Elements(W + "tbl").ToArray();
        var table = tables[0];
        if (assistenza)
        {
            // Keep the assistance declaration, using the same table layout as the off-site form.
            using var layout = typeof(MonthlyFacsimile).Assembly.GetManifestResourceStream("SMZ.PrintTemplates.IndennitaFuoriSede.docx")!;
            using var layoutArchive = new ZipArchive(layout, ZipArchiveMode.Read);
            var layoutDocument = XDocument.Load(layoutArchive.GetEntry("word/document.xml")!.Open());
            table = new XElement(layoutDocument.Descendants(W + "tbl").First());
            tables[0].ReplaceWith(table);
            var headerCells = table.Elements(W + "tr").First().Elements(W + "tc").ToArray();
            string[] labels = ["Qualifica", "Nome", "Giornate svolte", "Totale"];
            for (var i = 0; i < labels.Length; i++) SetCellText(headerCells[i], labels[i]);
        }
        var header = table.Elements(W + "tr").First();
        var rowTemplate = new XElement(table.Elements(W + "tr").Skip(1).First());
        var headers = header.Elements(W + "tc").Select(cell => string.Join("\n", cell.Elements(W + "p").Select(Text)).Trim()).ToArray();
        var headerProperties = header.Element(W + "trPr");
        if (headerProperties is null) { headerProperties = new XElement(W + "trPr"); header.AddFirst(headerProperties); }
        if (headerProperties.Element(W + "tblHeader") is null) headerProperties.Add(new XElement(W + "tblHeader"));
        foreach (var row in table.Elements(W + "tr").Skip(1).ToArray()) row.Remove();
        // The second SFS table is blank stationery, not an additional dataset.
        foreach (var extra in tables.Skip(1)) extra.Remove();
        foreach (var pageBreak in body.Descendants(W + "lastRenderedPageBreak").ToArray()) pageBreak.Remove();
        foreach (var pageBreak in body.Descendants(W + "br").Where(e => (string?)e.Attribute(W + "type") == "page").ToArray()) pageBreak.Remove();
        if (rows.Count == 0)
        {
            rows.Add([assistenza ? "Nessuna assistenza SMZ nel mese selezionato." : "Nessun servizio fuori sede nel mese selezionato.", "", "", ""]);
            righeAlternate.Add(false);
        }
        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            var values = rows[rowIndex];
            var row = new XElement(rowTemplate);
            var cells = row.Elements(W + "tc").ToArray();
            for (var i = 0; i < cells.Length; i++)
            {
                SetCellText(cells[i], values[i]);
                var cellProperties = cells[i].Element(W + "tcPr");
                if (cellProperties is null) { cellProperties = new XElement(W + "tcPr"); cells[i].AddFirst(cellProperties); }
                cellProperties.Elements(W + "shd").Remove();
                var shading = new XElement(W + "shd", new XAttribute(W + "val", "clear"),
                    new XAttribute(W + "color", "auto"), new XAttribute(W + "fill", righeAlternate[rowIndex] ? "F8FAFC" : "FFFFFF"));
                if (cellProperties.Element(W + "vAlign") is { } alignment) alignment.AddBeforeSelf(shading);
                else cellProperties.Add(shading);
            }
            var propertiesRow = row.Element(W + "trPr");
            if (propertiesRow is null) { propertiesRow = new XElement(W + "trPr"); row.AddFirst(propertiesRow); }
            if (propertiesRow.Element(W + "cantSplit") is null) propertiesRow.Add(new XElement(W + "cantSplit"));
            table.Add(row);
        }
        var paragraphs = body.Elements(W + "p").Select(Text).Where(t => !string.IsNullOrWhiteSpace(t)).ToList();
        var subjectStart = paragraphs.FindIndex(t => t.StartsWith("OGGETTO:", StringComparison.Ordinal));
        var circularIndex = paragraphs.FindIndex(t => t.StartsWith("(Circolare", StringComparison.Ordinal));
        using var output = new MemoryStream();
        using (var archive = new ZipArchive(output, ZipArchiveMode.Create, true))
        {
            foreach (var entry in source.Entries)
            {
                using var target = archive.CreateEntry(entry.FullName, CompressionLevel.Optimal).Open();
                if (entry.FullName == "word/document.xml") document.Save(target);
                else { using var input = entry.Open(); input.CopyTo(target); }
            }
        }
        using var emblem = new MemoryStream();
        using (var image = source.GetEntry("word/media/image1.png")!.Open()) image.CopyTo(emblem);
        return new MonthlyFacsimile
        {
            Docx = output.ToArray(), Emblem = emblem.ToArray(), IsAssistenza = assistenza,
            Subject = Regex.Replace(string.Join(" ", paragraphs.Skip(subjectStart).Take(circularIndex - subjectStart)), @"\s+", " "),
            Circular = paragraphs[circularIndex], Declaration = paragraphs.First(t => t.StartsWith("Il sottoscritto", StringComparison.Ordinal)),
            Headers = headers, Rows = rows, RigheAlternate = righeAlternate,
        };
    }

    private static void SetCellText(XElement cell, string value)
    {
        var paragraph = cell.Element(W + "p") ?? new XElement(W + "p");
        var properties = paragraph.Element(W + "pPr") is { } pp ? new XElement(pp) : null;
        var runProperties = paragraph.Descendants(W + "rPr").FirstOrDefault() is { } rp ? new XElement(rp) : null;
        cell.Elements().Where(e => e.Name != W + "tcPr").Remove();
        cell.Add(new XElement(W + "p", properties, new XElement(W + "r", runProperties,
            new XElement(W + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), value))));
    }

    private static string Text(XElement element) => string.Concat(element.Descendants().Select(e =>
        e.Name == W + "t" ? e.Value : e.Name == W + "tab" ? " " : e.Name == W + "br" ? "\n" : ""));

    private static void ReplaceText(XElement paragraph, string pattern, string replacement)
    {
        var nodes = paragraph.Descendants(W + "t").ToArray();
        var text = string.Concat(nodes.Select(n => n.Value));
        foreach (Match match in Regex.Matches(text, pattern, RegexOptions.IgnoreCase).Cast<Match>().Reverse())
        {
            var range = match.Groups.Count > 1 ? match.Groups[1] : match;
            var position = 0;
            var inserted = false;
            foreach (var node in nodes)
            {
                var value = node.Value;
                var end = position + value.Length;
                if (position < range.Index + range.Length && end > range.Index)
                {
                    var from = Math.Max(0, range.Index - position);
                    var to = Math.Min(value.Length, range.Index + range.Length - position);
                    node.Value = value[..from] + (inserted ? "" : replacement) + value[to..];
                    node.SetAttributeValue(XNamespace.Xml + "space", "preserve");
                    inserted = true;
                }
                position = end;
            }
        }
    }
}
