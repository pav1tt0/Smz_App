using System.Globalization;
using System.IO;
using System.Printing;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;
using SMZ.Conta.App.Data;
using SMZ.Conta.App.Models;

namespace SMZ.Conta.App.Printing;

public enum RegistroImmersioniMensilePrintLayout
{
    Normale,
    Compatto,
}

public sealed class RegistroImmersioniMensilePrintService
{
    private readonly PersonaleRepository _repository;

    public RegistroImmersioniMensilePrintService(PersonaleRepository repository)
    {
        _repository = repository;
    }

    public Task<bool> PrintAsync(
        int anno,
        int mese,
        string meseDescrizione,
        RegistroImmersioniMensilePrintLayout layout = RegistroImmersioniMensilePrintLayout.Normale,
        IProgress<string>? progress = null)
    {
        var inizio = new DateOnly(anno, mese, 1);
        return PrintAsync(inizio, inizio.AddMonths(1).AddDays(-1), layout, progress);
    }

    public async Task<bool> PrintAsync(DateOnly inizio, DateOnly fine,
        RegistroImmersioniMensilePrintLayout layout = RegistroImmersioniMensilePrintLayout.Normale,
        IProgress<string>? progress = null)
    {

        var dialog = new PrintDialog
        {
            PrintTicket = { PageOrientation = PageOrientation.Portrait,
                PageMediaSize = new PageMediaSize(PageMediaSizeName.ISOA4) },
        };
        if (dialog.ShowDialog() != true)
        {
            return false;
        }

        // Transfer only printer settings. WPF documents and printer objects are
        // created, paginated, submitted and disposed on the same STA worker.
        var serverName = dialog.PrintQueue.HostingPrintServer.Name;
        var queueName = dialog.PrintQueue.Name;
        using var ticketStream = dialog.PrintTicket.GetXmlStream();
        var ticket = ticketStream.ToArray();
        await PrepareAndPrintAsync(inizio, fine, layout, paginator =>
        {
            using var server = new PrintServer(serverName);
            using var queue = new PrintQueue(server, queueName);
            using var stream = new MemoryStream(ticket);
            var workerDialog = new PrintDialog { PrintQueue = queue, PrintTicket = new PrintTicket(stream) };
            workerDialog.PrintDocument(paginator, $"Registro immersioni {inizio:dd-MM-yyyy} - {fine:dd-MM-yyyy}");
        }, progress);
        return true;
    }

    private Task PrepareAndPrintAsync(DateOnly inizio, DateOnly fine,
        RegistroImmersioniMensilePrintLayout layout, Action<DocumentPaginator> submit, IProgress<string>? progress)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var culture = CultureInfo.CurrentCulture;
        var uiCulture = CultureInfo.CurrentUICulture;
        var thread = new Thread(() =>
        {
            Exception? error = null;
            try
            {
                CultureInfo.CurrentCulture = culture;
                CultureInfo.CurrentUICulture = uiCulture;
                var paginator = BuildPaginator(inizio, fine, layout, progress);
                progress?.Report("Invio del registro alla stampante in corso...");
                submit(paginator);
            }
            catch (Exception ex) { error = ex; }
            finally
            {
                try { Dispatcher.CurrentDispatcher.InvokeShutdown(); }
                catch (Exception ex) { error ??= ex; }
            }

            if (error is null) completion.SetResult();
            else completion.SetException(error);
        }) { IsBackground = true, Name = "SMZ - Stampa registro immersioni" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
    }

    public DocumentPaginator BuildPaginator(DateOnly inizio, DateOnly fine,
        RegistroImmersioniMensilePrintLayout layout = RegistroImmersioniMensilePrintLayout.Normale,
        IProgress<string>? progress = null)
    {
        progress?.Report("Lettura dei servizi e del personale del registro...");
        var righe = _repository.GetRegistroImmersioni(inizio, fine);
        var servizi = _repository.GetServiziGiornalieriRecenti(maxItems: -1,
                dataInizio: inizio.ToString("yyyy-MM-dd"), dataFine: fine.ToString("yyyy-MM-dd"))
            .Where(item => item.ImmersioniTotali > 0)
            .Select(item => _repository.GetServizioGiornalieroById(item.ServizioGiornalieroId)!)
            .OrderBy(item => item.DataServizio).ThenBy(item => item.NumeroOrdineServizio).ToList();
        var cataloghi = _repository.GetCataloghiServizio();
        var persone = GetPersone(servizi);
        FlowDocument NewSheet() => new()
        {
            FontFamily = PrintTheme.DocumentFont,
            FontSize = GetFontSize(layout),
            PagePadding = GetPagePadding(layout),
            Foreground = PrintTheme.TextBrush,
        };
        var sheets = new List<FlowDocument>();
        var cover = NewSheet();
        var periodo = $"Dal {inizio:dd/MM/yyyy} al {fine:dd/MM/yyyy}";
        AddCoverPage(cover, FormatMese(inizio, fine));
        sheets.Add(cover);
        foreach (var servizio in servizi)
        {
            progress?.Report($"Preparazione servizio {sheets.Count} di {servizi.Count}...");
            var sheet = NewSheet();
            AddServicePage(sheet, servizio, persone, cataloghi);
            sheet.Blocks.Add(new Paragraph(new Run($"Responsabile del servizio: {FormatPersona(servizio.ResponsabileServizioPerId, persone)}")));
            foreach (var immersione in servizio.Immersioni.OrderBy(item => item.NumeroImmersione))
            {
                if (!string.IsNullOrWhiteSpace(immersione.Note))
                    sheet.Blocks.Add(new Paragraph(new Run($"Note immersione {immersione.NumeroImmersione}: {immersione.Note}")));
            }
            sheets.Add(sheet);
        }
        var summary = NewSheet();
        summary.Blocks.Add(BuildRiepilogoTable(periodo, righe));
        summary.Blocks.Add(BuildResponsabileSignature());
        sheets.Add(summary);
        progress?.Report($"Impaginazione di {sheets.Count} pagine A4 in corso...");
        return new SingleSheetDocumentPaginator(sheets, SingleSheetDocumentPaginator.A4,
            pagina => progress?.Report($"Impaginazione pagina {pagina} di {sheets.Count}..."));
    }

    private static double GetFontSize(RegistroImmersioniMensilePrintLayout layout) =>
        layout == RegistroImmersioniMensilePrintLayout.Compatto ? 8.5 : 10;

    private static Thickness GetPagePadding(RegistroImmersioniMensilePrintLayout layout) =>
        new Thickness(36);

    private static string FormatMese(DateOnly inizio, DateOnly fine)
    {
        var cultura = CultureInfo.GetCultureInfo("it-IT");
        string Mese(DateOnly data) => cultura.TextInfo.ToTitleCase(data.ToString("MMMM yyyy", cultura));
        return inizio.Year == fine.Year && inizio.Month == fine.Month
            ? $"Mese di {Mese(inizio)}"
            : $"Mesi da {Mese(inizio)} a {Mese(fine)}";
    }

    private static void AddCoverPage(FlowDocument document, string periodo)
    {
        document.Blocks.Add(PrintTheme.RepublicEmblem(68, new Thickness(0, 0, 0, 8)));
        AddCentered(document, "POLIZIA DI STATO", 20, FontWeights.Bold);
        AddCentered(document, "Centro Nautico e Sommozzatori", 15, FontWeights.Bold);
        AddCentered(document, "Nucleo Sommozzatori", 15, FontWeights.Bold);
        AddCentered(document, "La Spezia", 13, FontWeights.Normal);
        document.Blocks.Add(CreateDivider(new Thickness(120, 28, 120, 0)));
        AddCentered(document, "REGISTRO IMMERSIONI", 18, FontWeights.Bold, new Thickness(0, 72, 0, 0));
        AddCentered(document, periodo, 13, FontWeights.Bold, new Thickness(0, 12, 0, 0));
    }

    private void AddServicePage(
        FlowDocument document,
        ServizioGiornaliero servizio,
        IReadOnlyDictionary<int, Personale> persone,
        CataloghiServizioSnapshot cataloghi)
    {
        var section = new Section
        {
            BreakPageBefore = false,
        };

        var titleText = string.IsNullOrWhiteSpace(servizio.NumeroOrdineServizio)
            ? servizio.DataServizio.ToString("dddd dd/MM/yyyy", CultureInfo.CurrentCulture).ToUpper(CultureInfo.CurrentCulture)
            : $"{servizio.DataServizio.ToString("dddd dd/MM/yyyy", CultureInfo.CurrentCulture).ToUpper(CultureInfo.CurrentCulture)} - Ordine servizio {servizio.NumeroOrdineServizio}";
        var title = new Paragraph(new Run(titleText))
        {
            FontSize = 11,
            FontWeight = FontWeights.Bold,
            Background = PrintTheme.SectionBackground,
            Padding = new Thickness(5, 3, 5, 3),
            Margin = new Thickness(0, 0, 0, 8),
        };
        section.Blocks.Add(title);

        section.Blocks.Add(new Paragraph(new Run("SCHEDA SERVIZIO - REGISTRO IMMERSIONI")) { FontSize = 15, FontWeight = FontWeights.Bold, TextAlignment = TextAlignment.Center });
        section.Blocks.Add(BuildServizioHeaderTable(servizio, persone, cataloghi));
        section.Blocks.Add(BuildIndennitaTable(servizio, cataloghi));
        section.Blocks.Add(BuildPersonaleTable(servizio, persone, cataloghi));
        section.Blocks.Add(BuildAttivitaSvoltaTable(servizio));
        section.Blocks.Add(new Paragraph { Margin = new Thickness(0, 2, 0, 6) });

        document.Blocks.Add(section);
    }

    private Table BuildServizioHeaderTable(
        ServizioGiornaliero servizio,
        IReadOnlyDictionary<int, Personale> persone,
        CataloghiServizioSnapshot cataloghi)
    {
        var table = CreateTable(60, 75, 85, 80, 170, 200);
        AddHeaderRow(table, "GIORNO", "DATA", "N. SERVIZIO", "ORARIO", "LOCALITA'", "SCOPO IMMERSIONE");
        AddRow(
            table,
            CultureInfo.CurrentCulture.TextInfo.ToTitleCase(servizio.DataServizio.ToString("dddd", CultureInfo.CurrentCulture)),
            servizio.DataServizio.ToString("dd/MM/yyyy", CultureInfo.CurrentCulture),
            servizio.NumeroOrdineServizio,
            servizio.OrarioServizio,
            FormatDettaglioImmersioni(servizio, immersione => ResolveLocalita(immersione.LocalitaOperativaId ?? servizio.LocalitaOperativaId, cataloghi)),
            FormatDettaglioImmersioni(servizio, immersione => ResolveScopo(immersione.ScopoImmersioneId ?? servizio.ScopoImmersioneId, cataloghi)));

        var roleTable = CreateTable(85, 145, 145, 145, 150);
        AddHeaderRow(roleTable, "IMMERSIONE", "DIRETTORE IMMERSIONE", "OPERATORE SOCCORSO", "ASSISTENZA BLSD", "ASSIST. SANITARIA");
        foreach (var immersione in servizio.Immersioni.OrderBy(item => item.NumeroImmersione))
        {
            AddRow(
                roleTable,
                $"IMMERSIONE {immersione.NumeroImmersione} {FormatOrario(immersione)}",
                FormatPersona(immersione.DirettoreImmersionePerId, persone),
                FormatPersona(immersione.OperatoreSoccorsoPerId, persone),
                FormatPersona(immersione.AssistenteBlsdPerId, persone),
                FormatPersona(immersione.AssistenteSanitarioPerId, persone));
        }

        var wrapper = CreateTable(670);
        var cell = new TableCell { Padding = new Thickness(0), BorderThickness = new Thickness(0) };
        cell.Blocks.Add(table);
        cell.Blocks.Add(roleTable);
        wrapper.RowGroups[0].Rows.Add(new TableRow());
        wrapper.RowGroups[0].Rows[0].Cells.Add(cell);
        return wrapper;
    }

    private Table BuildIndennitaTable(ServizioGiornaliero servizio, CataloghiServizioSnapshot cataloghi)
    {
        var table = CreateTable(210, 150, 250, 60);
        AddRow(
            table,
            "Servizio svolto a bordo dell'unita navale",
            string.Join(", ", servizio.GetUnitaNavaliIds().Select(id => ResolveUnitaNavale(id, cataloghi))),
            "Indennita supp. di fuori sede art. 12 D.P.R. 57/2022",
            servizio.FuoriSede ? "SI" : string.Empty);
        return table;
    }

    private static Table BuildAttivitaSvoltaTable(ServizioGiornaliero servizio)
    {
        var table = CreateTable(130, 540);
        AddRow(table, "Attivita svolta", servizio.AttivitaSvolta);
        return table;
    }

    private Table BuildPersonaleTable(
        ServizioGiornaliero servizio,
        IReadOnlyDictionary<int, Personale> persone,
        CataloghiServizioSnapshot cataloghi)
    {
        var table = CreateTable(80, 190, 55, 65, 145, 65, 65);
        AddHeaderRow(table, "QUAL.", "COGNOME E NOME", "IMM.", "CATEG.", "TIPOLOGIA", "PROF. Mt.", "ORE IMM.");

        var righe = servizio.Partecipanti
            .Where(item => item.Presente)
            .SelectMany(partecipante => BuildPartecipanteRows(servizio, partecipante, persone, cataloghi))
            .Concat(servizio.OperatoriSubEsterni.SelectMany(operatore => BuildOperatoreEsternoRows(servizio, operatore, cataloghi)))
            .OrdinaPerQualifica(item => item.Qualifica, item => item.Nominativo, item => item.DataDecorrenzaQualifica, perId: item => item.PerId).ToList();

        if (righe.Count == 0)
        {
            AddRow(table, string.Empty, "Nessun personale SMZ presente", string.Empty, string.Empty, string.Empty, string.Empty, string.Empty);
            return table;
        }

        var alternanza = new AlternanzaPersone<(int? PerId, long? EsternoId)>();
        foreach (var gruppo in righe.GroupBy(row => (row.PerId, row.OperatoreEsternoId)))
        {
            var primaRiga = true;
            var alternata = alternanza.IsAlternata(gruppo.Key);
            foreach (var row in gruppo)
            {
                var valori = new[] { row.Immersione, row.Categoria, row.Tipologia, row.Profondita, row.Ore };
                var rigaStampa = AddRow(table, primaRiga ? new[] { row.Qualifica, row.Nominativo }.Concat(valori).ToArray() : valori);
                if (primaRiga)
                {
                    rigaStampa.Cells[0].RowSpan = gruppo.Count();
                    rigaStampa.Cells[1].RowSpan = gruppo.Count();
                }
                PrintTheme.ApplyPersonBackground(rigaStampa, alternata);
                primaRiga = false;
            }
        }

        return table;
    }

    private IEnumerable<RegistroPrintPersonaleRow> BuildPartecipanteRows(
        ServizioGiornaliero servizio,
        ServizioPartecipante partecipante,
        IReadOnlyDictionary<int, Personale> persone,
        CataloghiServizioSnapshot cataloghi)
    {
        if (!persone.TryGetValue(partecipante.PerId, out var persona))
        {
            yield break;
        }

        var partecipazioni = servizio.Immersioni.OrderBy(item => item.NumeroImmersione)
            .SelectMany(immersione => immersione.Partecipazioni
                .Where(item => item.ServizioPartecipanteId == partecipante.ServizioPartecipanteId)
                .Select(item => (immersione, partecipazione: item)))
            .ToList();

        if (partecipazioni.Count == 0)
        {
            yield return new RegistroPrintPersonaleRow(
                QualificaFormatter.Abbrevia(persona.Qualifica),
                persona.NominativoCompleto,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                persona.DataDecorrenzaQualifica, persona.PerId);
            yield break;
        }

        foreach (var item in partecipazioni)
        {
            var tipologia = cataloghi.TipologieImmersione
                .FirstOrDefault(tipo => tipo.TipologiaImmersioneOperativaId == item.partecipazione.TipologiaImmersioneOperativaId)
                ?.Descrizione ?? string.Empty;
            yield return new RegistroPrintPersonaleRow(
                QualificaFormatter.Abbrevia(persona.Qualifica),
                persona.NominativoCompleto,
                item.immersione.NumeroImmersione.ToString(CultureInfo.CurrentCulture),
                ResolveCategoria(item.partecipazione.CategoriaContabileOreId, cataloghi),
                tipologia,
                item.partecipazione.ProfonditaMetri?.ToString(CultureInfo.CurrentCulture) ?? string.Empty,
                item.partecipazione.OreImmersione is { } ore ? ore.ToString("0.##", CultureInfo.CurrentCulture) : string.Empty,
                persona.DataDecorrenzaQualifica, persona.PerId);
        }
    }

    private static IEnumerable<RegistroPrintPersonaleRow> BuildOperatoreEsternoRows(
        ServizioGiornaliero servizio,
        ServizioOperatoreSubEsterno operatore,
        CataloghiServizioSnapshot cataloghi)
    {
        var partecipazioni = servizio.Immersioni.OrderBy(item => item.NumeroImmersione)
            .SelectMany(immersione => immersione.PartecipazioniEsterne
                .Where(item => item.ServizioOperatoreSubEsternoId == operatore.ServizioOperatoreSubEsternoId)
                .Select(item => (immersione, partecipazione: item)))
            .ToList();

        if (partecipazioni.Count == 0)
        {
            yield return new RegistroPrintPersonaleRow(
                QualificaFormatter.Abbrevia(operatore.Qualifica),
                $"{operatore.Nominativo} ({operatore.Reparto})",
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                OperatoreEsternoId: operatore.ServizioOperatoreSubEsternoId);
            yield break;
        }

        foreach (var item in partecipazioni)
        {
            var tipologia = cataloghi.TipologieImmersione
                .FirstOrDefault(tipo => tipo.TipologiaImmersioneOperativaId == item.partecipazione.TipologiaImmersioneOperativaId)
                ?.Descrizione ?? string.Empty;
            yield return new RegistroPrintPersonaleRow(
                QualificaFormatter.Abbrevia(operatore.Qualifica),
                $"{operatore.Nominativo} ({operatore.Reparto})",
                item.immersione.NumeroImmersione.ToString(CultureInfo.CurrentCulture),
                ResolveCategoria(item.partecipazione.CategoriaContabileOreId, cataloghi),
                tipologia,
                item.partecipazione.ProfonditaMetri?.ToString(CultureInfo.CurrentCulture) ?? string.Empty,
                item.partecipazione.OreImmersione is { } ore ? ore.ToString("0.##", CultureInfo.CurrentCulture) : string.Empty,
                OperatoreEsternoId: operatore.ServizioOperatoreSubEsternoId);
        }
    }

    private static Table BuildRiepilogoTable(string periodo, IReadOnlyList<RegistroImmersioneRiga> righe)
    {
        var table = CreateTable(180, 180, 180, 180);
        var title = new TableRow();
        title.Cells.Add(new TableCell(new Paragraph(new Run($"RIEPILOGO NUMERO IMMERSIONI EFFETTUATE - {periodo}"))
        {
            TextAlignment = TextAlignment.Center,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(2),
        })
        {
            ColumnSpan = 4,
            BorderBrush = PrintTheme.BorderBrush,
            BorderThickness = new Thickness(PrintTheme.BorderThickness),
            Padding = new Thickness(3),
            Background = PrintTheme.SectionBackground,
        });
        table.RowGroups[0].Rows.Add(title);

        AddHeaderRow(
            table,
            "IMMERSIONI ADDESTRATIVE A MARE ED IN BACINO DELIMITATO",
            "IMMERSIONI ORDINARIE",
            "IMMERSIONI PER SPERIMENTAZIONE ATTREZZATURE E MATERIALI SUBACQUEI",
            "IMMERSIONI IN CAMERA IPERBARICA");

        AddRow(
            table,
            CountCategoria(righe, "ADDESTR").ToString(CultureInfo.CurrentCulture),
            CountCategoria(righe, "ORDIN").ToString(CultureInfo.CurrentCulture),
            CountCategoria(righe, "SPER").ToString(CultureInfo.CurrentCulture),
            CountCategoria(righe, "CAMERA").ToString(CultureInfo.CurrentCulture));
        return table;
    }

    private static Paragraph BuildResponsabileSignature()
    {
        var firma = new Paragraph
        {
            TextAlignment = TextAlignment.Right,
            Margin = new Thickness(0, 34, 70, 0),
        };
        firma.Inlines.Add(new Run("Il RESPONSABILE"));
        firma.Inlines.Add(new LineBreak());
        firma.Inlines.Add(new Run("NUCLEO SOMMOZZATORI"));
        firma.Inlines.Add(new LineBreak());
        firma.Inlines.Add(new Run("____________________________"));
        return firma;
    }

    private Dictionary<int, Personale> GetPersone(IEnumerable<ServizioGiornaliero> servizi)
    {
        var perIds = servizi
            .SelectMany(servizio => servizio.Partecipanti.Select(item => item.PerId)
                .Concat(servizio.Immersioni.SelectMany(item => new[]
                {
                    item.DirettoreImmersionePerId,
                    item.OperatoreSoccorsoPerId,
                    item.AssistenteBlsdPerId,
                    item.AssistenteSanitarioPerId,
                }).Append(servizio.ResponsabileServizioPerId).Where(item => item is not null).Select(item => item!.Value)))
            .Distinct();

        var result = new Dictionary<int, Personale>();
        foreach (var perId in perIds)
        {
            if (_repository.GetPersonaleById(perId) is { } persona)
            {
                result[perId] = persona;
            }
        }

        return result;
    }

    private static int CountCategoria(IEnumerable<RegistroImmersioneRiga> righe, string token) =>
        righe
            .Where(item => item.CategoriaRegistro.Contains(token, StringComparison.CurrentCultureIgnoreCase))
            .Select(item => item.ServizioImmersioneId)
            .Distinct()
            .Count();

    private static string ResolveLocalita(int? id, CataloghiServizioSnapshot cataloghi) =>
        id is { } value
            ? cataloghi.LocalitaOperative.FirstOrDefault(item => item.LocalitaOperativaId == value)?.Descrizione ?? string.Empty
            : string.Empty;

    private static string FormatDettaglioImmersioni(ServizioGiornaliero servizio, Func<ServizioImmersione, string> descrizione)
    {
        var valori = servizio.Immersioni.OrderBy(item => item.NumeroImmersione)
            .Select(item => (item.NumeroImmersione, Testo: descrizione(item))).ToList();
        return valori.Select(item => item.Testo).Distinct().Count() == 1
            ? valori[0].Testo
            : string.Join("\n", valori.Select(item => $"Imm. {item.NumeroImmersione}: {item.Testo}"));
    }

    private static string ResolveCategoria(int? id, CataloghiServizioSnapshot cataloghi)
    {
        var codice = cataloghi.CategorieContabiliOre.FirstOrDefault(item => item.CategoriaContabileOreId == id)?.Codice ?? string.Empty;
        return codice == "CI" ? "C.I." : codice;
    }

    private static string ResolveScopo(int? id, CataloghiServizioSnapshot cataloghi) =>
        id is { } value
            ? cataloghi.ScopiImmersione.FirstOrDefault(item => item.ScopoImmersioneId == value)?.Descrizione ?? string.Empty
            : string.Empty;

    private static string ResolveUnitaNavale(int? id, CataloghiServizioSnapshot cataloghi) =>
        id is { } value
            ? cataloghi.UnitaNavali.FirstOrDefault(item => item.UnitaNavaleId == value)?.Descrizione ?? string.Empty
            : string.Empty;

    private static string FormatPersona(int? perId, IReadOnlyDictionary<int, Personale> persone)
    {
        if (perId is not { } value || !persone.TryGetValue(value, out var persona))
        {
            return string.Empty;
        }

        var qualifica = QualificaFormatter.Abbrevia(persona.Qualifica);
        return string.IsNullOrWhiteSpace(qualifica)
            ? persona.NominativoCompleto
            : $"{qualifica} {persona.NominativoCompleto}";
    }

    private static string FormatOrario(ServizioImmersione immersione)
    {
        var inizio = immersione.OrarioInizio?.ToString("HH:mm") ?? string.Empty;
        var fine = immersione.OrarioFine?.ToString("HH:mm") ?? string.Empty;
        return (inizio, fine) switch
        {
            ("", "") => string.Empty,
            (_, "") => inizio,
            ("", _) => fine,
            _ => $"{inizio}-{fine}",
        };
    }

    private static void AddCentered(
        FlowDocument document,
        string text,
        double fontSize,
        FontWeight fontWeight,
        Thickness? margin = null)
    {
        document.Blocks.Add(new Paragraph(new Run(text))
        {
            TextAlignment = TextAlignment.Center,
            FontSize = fontSize,
            FontWeight = fontWeight,
            Margin = margin ?? new Thickness(0, 0, 0, 1),
        });
    }

    private static BlockUIContainer CreateDivider(Thickness margin) =>
        new(new Border
        {
            Height = 1,
            Background = PrintTheme.BorderBrush,
            Margin = margin,
        });

    private static Table CreateTable(params double[] widths)
    {
        // FlowDocument tables require pixel widths: star widths are not laid out
        // proportionally by the WPF document formatter.
        var availableWidth = SingleSheetDocumentPaginator.A4.Width - 72;
        var totalWidth = widths.Sum();
        var table = new Table { CellSpacing = 0, Margin = new Thickness(0, 0, 0, 4) };
        foreach (var width in widths)
        {
            table.Columns.Add(new TableColumn { Width = new GridLength(width / totalWidth * availableWidth) });
        }

        table.RowGroups.Add(new TableRowGroup());
        return table;
    }

    private static void AddHeaderRow(Table table, params string[] values)
    {
        var row = new TableRow { FontWeight = FontWeights.Bold };
        var rowIndex = table.RowGroups[0].Rows.Count;
        for (var columnIndex = 0; columnIndex < values.Length; columnIndex++)
        {
            row.Cells.Add(CreateCell(values[columnIndex], true, rowIndex, columnIndex));
        }

        table.RowGroups[0].Rows.Add(row);
    }

    private static TableRow AddRow(Table table, params string[] values)
    {
        var row = new TableRow();
        var rowIndex = table.RowGroups[0].Rows.Count;
        for (var columnIndex = 0; columnIndex < values.Length; columnIndex++)
        {
            row.Cells.Add(CreateCell(values[columnIndex], false, rowIndex, columnIndex));
        }

        table.RowGroups[0].Rows.Add(row);
        return row;
    }

    private static TableCell CreateCell(string value, bool header, int rowIndex, int columnIndex) =>
        new(new Paragraph(new Run(value))
        {
            Margin = new Thickness(2),
            TextAlignment = header ? TextAlignment.Center : TextAlignment.Left,
        })
        {
            BorderBrush = PrintTheme.BorderBrush,
            BorderThickness = new Thickness(
                columnIndex == 0 ? PrintTheme.BorderThickness : 0,
                rowIndex == 0 ? PrintTheme.BorderThickness : 0,
                PrintTheme.BorderThickness,
                PrintTheme.BorderThickness),
            Padding = new Thickness(3, 2, 3, 2),
            Background = header
                ? PrintTheme.HeaderBackground
                : rowIndex % 2 == 0 ? PrintTheme.AlternateRowBackground : Brushes.Transparent,
        };

    private sealed record RegistroPrintPersonaleRow(
        string Qualifica,
        string Nominativo,
        string Immersione,
        string Categoria,
        string Tipologia,
        string Profondita,
        string Ore,
        DateOnly? DataDecorrenzaQualifica = null,
        int? PerId = null,
        long? OperatoreEsternoId = null);
}
