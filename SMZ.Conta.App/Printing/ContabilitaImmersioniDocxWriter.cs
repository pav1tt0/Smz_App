using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Xml.Linq;

namespace SMZ.Conta.App.Printing;

// Uses the print document as its source so filters, grouping, amounts and totals
// cannot diverge between paper and the editable Word report. No Office required.
public static class ContabilitaImmersioniDocxWriter
{
    private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

    public static void Write(string filePath, FlowDocument document)
    {
        var body = new XElement(W + "body");
        var blocks = document.Blocks.Cast<Block>().ToList();
        for (var index = 0; index < blocks.Count; index++)
        {
            body.Add(blocks[index] switch
            {
                Paragraph paragraph => ParagraphXml(paragraph, index < blocks.Count - 1),
                Table table => TableXml(table),
                _ => throw new NotSupportedException("Contenuto non supportato nel prospetto Word di contabilita."),
            });
        }
        body.Add(new XElement(W + "sectPr",
            new XElement(W + "pgSz", Attr("w", 11906), Attr("h", 16838)),
            new XElement(W + "pgMar", Attr("top", Twips(document.PagePadding.Top)),
                Attr("right", Twips(document.PagePadding.Right)), Attr("bottom", Twips(document.PagePadding.Bottom)),
                Attr("left", Twips(document.PagePadding.Left)), Attr("header", 0), Attr("footer", 0), Attr("gutter", 0))));

        using var buffer = new MemoryStream();
        using (var archive = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            XNamespace contentTypes = "http://schemas.openxmlformats.org/package/2006/content-types";
            AddPart(archive, "[Content_Types].xml", new XElement(contentTypes + "Types",
                new XElement(contentTypes + "Default", new XAttribute("Extension", "rels"), new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
                new XElement(contentTypes + "Default", new XAttribute("Extension", "xml"), new XAttribute("ContentType", "application/xml")),
                new XElement(contentTypes + "Override", new XAttribute("PartName", "/word/document.xml"),
                    new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"))));
            XNamespace relationships = "http://schemas.openxmlformats.org/package/2006/relationships";
            AddPart(archive, "_rels/.rels", new XElement(relationships + "Relationships",
                new XElement(relationships + "Relationship", new XAttribute("Id", "rId1"),
                    new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"),
                    new XAttribute("Target", "word/document.xml"))));
            AddPart(archive, "word/document.xml", new XElement(W + "document", new XAttribute(XNamespace.Xmlns + "w", W), body));
        }
        File.WriteAllBytes(filePath, buffer.ToArray());
    }

    private static XElement TableXml(Table table)
    {
        var widths = table.Columns.Select(column => Twips(column.Width.Value)).ToArray();
        var borders = new XElement(W + "tblBorders", new[] { "top", "left", "bottom", "right", "insideH", "insideV" }
            .Select(side => new XElement(W + side, Attr("val", "single"), Attr("sz", 5), Attr("color", "536070"))));
        var result = new XElement(W + "tbl",
            new XElement(W + "tblPr",
                new XElement(W + "tblW", Attr("w", widths.Sum()), Attr("type", "dxa")), borders,
                new XElement(W + "tblLayout", Attr("type", "fixed")),
                new XElement(W + "tblCellMar", new[] { "top", "left", "bottom", "right" }
                    .Select(side => new XElement(W + side, Attr("w", 45), Attr("type", "dxa"))))),
            new XElement(W + "tblGrid", widths.Select(width => new XElement(W + "gridCol", Attr("w", width)))));
        var rows = table.RowGroups.SelectMany(group => group.Rows.Cast<TableRow>()).ToList();
        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            var source = rows[rowIndex];
            var row = new XElement(W + "tr", new XElement(W + "trPr", new XElement(W + "cantSplit"),
                rowIndex == 0 ? new XElement(W + "tblHeader") : null));
            for (var column = 0; column < source.Cells.Count; column++)
            {
                var cell = source.Cells[column];
                var color = cell.Background is SolidColorBrush brush
                    ? $"{brush.Color.R:X2}{brush.Color.G:X2}{brush.Color.B:X2}" : "FFFFFF";
                row.Add(new XElement(W + "tc",
                    new XElement(W + "tcPr", new XElement(W + "tcW", Attr("w", widths[column]), Attr("type", "dxa")),
                        new XElement(W + "shd", Attr("val", "clear"), Attr("fill", color)),
                        new XElement(W + "vAlign", Attr("val", "center"))),
                    cell.Blocks.Cast<Paragraph>().Select(paragraph => ParagraphXml(paragraph))));
            }
            result.Add(row);
        }
        return result;
    }

    private static XElement ParagraphXml(Paragraph paragraph, bool keepNext = false)
    {
        var alignment = paragraph.TextAlignment switch
        {
            TextAlignment.Center => "center",
            TextAlignment.Right => "right",
            TextAlignment.Justify => "both",
            _ => "left",
        };
        var properties = new XElement(W + "pPr", keepNext ? new XElement(W + "keepNext") : null,
            new XElement(W + "spacing", Attr("before", Twips(paragraph.Margin.Top)),
                Attr("after", Twips(paragraph.Margin.Bottom)), Attr("line", 240), Attr("lineRule", "auto")),
            new XElement(W + "jc", Attr("val", alignment)));
        var run = new XElement(W + "r", new XElement(W + "rPr",
            new XElement(W + "rFonts", Attr("ascii", "Calibri"), Attr("hAnsi", "Calibri")),
            paragraph.FontWeight.ToOpenTypeWeight() >= FontWeights.Bold.ToOpenTypeWeight() ? new XElement(W + "b") : null,
            new XElement(W + "sz", Attr("val", (int)Math.Round(paragraph.FontSize * 72 / 96 * 2))),
            new XElement(W + "lang", Attr("val", "it-IT"))));
        var text = new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text.TrimEnd('\r', '\n');
        var lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        for (var index = 0; index < lines.Length; index++)
        {
            if (index > 0) run.Add(new XElement(W + "br"));
            run.Add(new XElement(W + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), lines[index]));
        }
        return new XElement(W + "p", properties, run);
    }

    // WPF represents automatic paragraph margins as NaN; Word requires a
    // non-negative numeric spacing instead of the automatic sentinel.
    private static int Twips(double pixels) => double.IsFinite(pixels) ? Math.Max(0, (int)Math.Round(pixels * 15)) : 0;
    private static XAttribute Attr(string name, object value) => new(W + name, Convert.ToString(value, CultureInfo.InvariantCulture)!);
    private static void AddPart(ZipArchive archive, string name, XElement root)
    {
        using var stream = archive.CreateEntry(name, CompressionLevel.Optimal).Open();
        new XDocument(new XDeclaration("1.0", "utf-8", "yes"), root).Save(stream);
    }
}
