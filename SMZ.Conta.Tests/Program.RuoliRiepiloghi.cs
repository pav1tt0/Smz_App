using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Xml.Linq;
using Microsoft.Data.Sqlite;
using SMZ.Conta.App.Data;
using SMZ.Conta.App.Models;
using SMZ.Conta.App.Printing;
using SMZ.Conta.App.ViewModels;
using SMZ.Conta.App.Views;

namespace SMZ.Conta.Tests;

internal static partial class Program
{
    private static void TestTreLivelliAccesso() => ConDatabaseServiziIsolato(repository =>
    {
        foreach (var id in new[] { 991, 992, 993 })
            repository.SavePersonale(CreaPersonale(id, "Livello", id.ToString(), $"RUOLI{id}", ""), true);
        var access = new AccessService();
        access.CreateFirstAdministrator(991, "AdminRuoli!2026");
        access.CreateUser(991, 992, AccessRole.Base, "BaseRuoli!2026");

        // Reproduce the old two-role constraint with existing password hashes and metadata.
        using (var connection = new SqliteConnection(DatabasePaths.ConnectionString))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT sql FROM sqlite_schema WHERE name = 'UtentiAccesso';";
            var legacy = ((string)command.ExecuteScalar()!).Replace("UtentiAccesso", "UtentiAccesso_Legacy")
                .Replace("'Base', 'Avanzato', 'Amministratore'", "'Base', 'Amministratore'");
            command.CommandText = legacy + "; INSERT INTO UtentiAccesso_Legacy SELECT * FROM UtentiAccesso; " +
                "DROP TABLE UtentiAccesso; ALTER TABLE UtentiAccesso_Legacy RENAME TO UtentiAccesso;";
            command.ExecuteNonQuery();
        }
        var accountsBefore = SnapshotAccounts();
        DatabaseInitializer.EnsureDatabase();
        DatabaseInitializer.EnsureDatabase();
        AssertEqual(accountsBefore, SnapshotAccounts(), "Migrazione idempotente conserva tutti i campi degli account");
        AssertTrue(access.Authenticate(991, "AdminRuoli!2026").IsAdministrator, "Password admin conservata");
        AssertEqual(AccessRole.Base, access.Authenticate(992, "BaseRuoli!2026").Role, "Account Base legacy conservato");
        access.CreateUser(991, 993, AccessRole.Advanced, "AvanzatoRuoli!2026");
        AssertEqual(AccessRole.Advanced, access.Authenticate(993, "AvanzatoRuoli!2026").Role, "Login nuovo livello avanzato");
        access.SetUserRole(991, 992, AccessRole.Advanced);
        AssertEqual(AccessRole.Advanced, access.Authenticate(992, "BaseRuoli!2026").Role, "Passaggio da Base ad Avanzato");
        AssertThrows(() => access.SetUserRole(993, 992, AccessRole.Administrator), "Avanzato puo amministrare gli utenti");
        AssertThrows(() => access.SetUserRole(991, 991, AccessRole.Advanced), "Admin puo declassare il proprio account");
        AssertEqual("Utente base", AccessRole.Base.ToDisplayName(), "Nome livello Base");
        AssertEqual("Utente avanzato", AccessRole.Advanced.ToDisplayName(), "Nome livello Avanzato");
        AssertEqual("Admin", AccessRole.Administrator.ToDisplayName(), "Nome livello Admin");

        Application.Current.Resources["BoolToVisibilityConverter"] = new BooleanToVisibilityConverter();
        foreach (var role in new[] { AccessRole.Base, AccessRole.Advanced, AccessRole.Administrator })
        {
            var vm = new MainWindowViewModel(new AccessSession(0, "Prova permessi", role, false));
            var operational = role != AccessRole.Base;
            for (var section = 0; section < 7; section++)
            {
                var allowed = section is 1 or 5 || (section == 6 ? role == AccessRole.Administrator : operational);
                AssertEqual(allowed, vm.CanAccessSection(section), $"Sezione {section} per {role}");
                var previous = vm.SezioneAttivaIndex;
                vm.NavigateSectionCommand.Execute(section);
                AssertEqual(allowed ? section : previous, vm.SezioneAttivaIndex, "Navigazione rispetta permessi");
            }
            AssertEqual(operational, vm.SaveCommand.CanExecute(null), "Salvataggio anagrafica");
            AssertEqual(operational, vm.RestoreBackupCommand.CanExecute(null), "Ripristino backup");
            AssertEqual(operational, vm.ConfigureLocalBackupDirectoryCommand.CanExecute(null), "Cambio cartella backup locale");
            AssertEqual(operational, vm.ImportServizioPackageCommand.CanExecute(null), "Importazione servizi");
            AssertEqual(operational, vm.PrintContabilitaMensileCommand.CanExecute(null), "Stampa contabile");
            AssertEqual(operational, vm.PrintAssistenzaSmzMensileCommand.CanExecute(null), "Stampa assistenza");
            AssertEqual(role == AccessRole.Administrator, vm.CreateAccessUserCommand.CanExecute(null), "Gestione utenti");
            AssertEqual(role == AccessRole.Administrator, vm.SaveTipiAbilitazioneCommand.CanExecute(null), "Cataloghi amministrativi");
            AssertTrue(vm.NewServizioCommand.CanExecute(null) && vm.SaveServizioCommand.CanExecute(null)
                && vm.PrintServizioCommand.CanExecute(null) && vm.StampaLibrettoCommand.CanExecute(null), "Servizi e libretto disponibili");
            if (!operational)
            {
                vm.PerIdInput = "999";
                vm.SaveCommand.Execute(null);
                AssertTrue(!repository.ExistsPersonale(999), "Comando disabilitato non scrive dati");
            }

            var reports = new ReportsView { DataContext = vm };
            reports.Measure(new Size(1100, 850));
            reports.Arrange(new Rect(0, 0, 1100, 850));
            reports.UpdateLayout();
            var tabs = ((Grid)reports.Content).Children.OfType<TabControl>().Single();
            var visibleHeaders = tabs.Items.Cast<TabItem>().Where(tab => tab.Visibility == Visibility.Visible)
                .Select(tab => tab.Header.ToString()).ToArray();
            if (!operational)
                AssertTrue(visibleHeaders.SequenceEqual(new[] { "Servizi", "Libretto del sommozzatore" }), "Base vede solo stampe servizio e libretto");
            else
                AssertTrue(visibleHeaders.Contains("Assistenza SMZ") && visibleHeaders.Contains("Indennità fuori sede"), "Riepiloghi mensili visibili");
        }

        static string SnapshotAccounts()
        {
            using var connection = new SqliteConnection(DatabasePaths.ConnectionString);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT * FROM UtentiAccesso ORDER BY PerId;";
            using var reader = command.ExecuteReader();
            var rows = new List<object[]>();
            while (reader.Read()) { var row = new object[reader.FieldCount]; reader.GetValues(row); rows.Add(row); }
            return JsonSerializer.Serialize(rows);
        }
    });

    private static void TestRiepiloghiMensili() => ConDatabaseServiziIsolato(repository =>
    {
        var persona = CreaPersonale(995, "Prova", "Sanitario", "MENSILE995", "");
        persona.ProfiloPersonale = ProfiliPersonaleCatalogo.Sanitario;
        persona.RuoloSanitario = "Medico";
        persona.Qualifica = "Ispettore";
        repository.SavePersonale(persona, true);
        var numero = 0;
        foreach (var date in new[] { new DateOnly(2026, 11, 18), new DateOnly(2026, 11, 4), new DateOnly(2026, 11, 4), new DateOnly(2026, 10, 31), new DateOnly(2026, 12, 1) })
        {
            var servizio = ServizioPeriodo(repository, date, (++numero).ToString());
            servizio.FuoriSede = true;
            servizio.Partecipanti = [new() { PerId = 995, Presente = true, GruppoOperativoId = 3 }];
            servizio.SupportiOccasionali = [new() { Nominativo = numero == 3 ? " SUPPORTO PROVA " : "Supporto Prova", Qualifica = "Agente", Presente = true }];
            repository.SaveServizioGiornaliero(servizio);
        }
        var assente = ServizioPeriodo(repository, new DateOnly(2026, 11, 20), "assente");
        assente.Partecipanti = [new() { PerId = 995, Presente = false, GruppoOperativoId = 3 }];
        assente.SupportiOccasionali = [new() { Nominativo = "Supporto Prova", Qualifica = "Agente", Presente = false }];
        repository.SaveServizioGiornaliero(assente);
        var vm = new MainWindowViewModel();
        vm.ContabilitaAnnoSelezionato = 2026;
        vm.ContabilitaMeseSelezionato = vm.ContabilitaMesiDisponibili.Single(m => m.NumeroMese == 11);
        AssertEqual(2, vm.AssistenzaMensileItems.Count, "Sanitario e assistenza presenti una volta ciascuno");
        AssertTrue(vm.AssistenzaMensileItems.All(row => row.GiornateImpiego == 2), "Giornate distinte del solo mese selezionato");
        AssertTrue(vm.AssistenzaMensileItems.All(row => row.DateServizioDescrizione == "04/11/2026, 18/11/2026"), "Tutte le date in ordine, senza duplicati e senza assenti");
        AssertEqual("Prova Sanitario", vm.AssistenzaMensileItems[0].Nominativo, "Nome separato dalla qualifica e ordinamento per qualifica");
        AssertEqual("Ispettore", vm.AssistenzaMensileItems[0].QualificaDisplay, "Qualifica nella colonna dedicata");
        AssertEqual(2, vm.IndennitaFuoriSedeTotaleGiornate, "Fuori sede del solo mese selezionato");
        var output = Path.GetFullPath("artifacts/verifica-assistenza-2026-11-27");
        Directory.CreateDirectory(output);
        foreach (var method in new[] { "BuildAssistenzaMensilePrintDocument", "BuildFuoriSedeMensilePrintDocument" })
        {
            var document = (FixedDocument)typeof(MainWindowViewModel).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(vm, null)!;
            var paginator = document.DocumentPaginator;
            paginator.ComputePageCount();
            AssertEqual(1, paginator.PageCount, "Riepilogo breve in una pagina A4");
            var text = string.Join(" ", EsportaPagine(paginator, Path.Combine(output, method)));
            AssertTrue(text.Contains("2026") && text.Contains("OGGETTO:") && text.Contains("Circolare ministeriale"), "Periodo e testo del facsimile in stampa");
            AssertTrue(text.Contains("Il Responsabile Nucleo SMZ") && text.Contains("Il DIRETTORE"), "Entrambe le firme del facsimile");
            AssertTrue(text.Contains("Prova"), "Operatore incluso nella stampa");
            AssertTrue(text.Contains("04/11/2026") && text.Contains("18/11/2026") && !text.Contains("31/10/2026") && !text.Contains("01/12/2026") && !text.Contains("20/11/2026"), "Date corrette nei due riepiloghi");
            if (method.Contains("Assistenza"))
                AssertTrue(new[] { "Qualifica", "Nome", "Giornate svolte", "Totale" }.All(text.Contains), "Quattro colonne richieste nella stampa assistenza");
        }
        // The dated report must not change a saved accounting closure.
        var snapshot = repository.GetContabilitaGiornateImpiego(2026, 11);
        snapshot.Sanitari.Single().GiornateImpiego = 9;
        repository.SaveElaborazioneMensile(2026, 11, snapshot);
        vm.ReloadContabilitaCommand.Execute(null);
        AssertEqual(9, vm.ContabilitaSanitariItems.Single().GiornateImpiego, "Chiusura contabile conservata");
        AssertTrue(vm.AssistenzaMensileItems.All(row => row.GiornateImpiego == 2), "Come il fuori sede, il riepilogo elenca le date dei servizi");
        AssertEqual(9, repository.GetElaborazioneMensileSnapshot(2026, 11)!.Sanitari.Single().GiornateImpiego, "Stampa senza modifiche alla chiusura salvata");
        var changed = false;
        vm.PropertyChanged += (_, e) => changed |= e.PropertyName == nameof(vm.AssistenzaMensileItems);
        vm.ContabilitaMeseSelezionato = vm.ContabilitaMesiDisponibili.Single(m => m.NumeroMese == 9);
        AssertTrue(changed && vm.AssistenzaMensileItems.Count == 0 && vm.IndennitaFuoriSedeItems.Count == 0, "Cambio mese aggiorna anche i riepiloghi vuoti");
        var empty = (FixedDocument)typeof(MainWindowViewModel).GetMethod("BuildAssistenzaMensilePrintDocument", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(vm, null)!;
        AssertTrue(string.Join(" ", EsportaPagine(empty.DocumentPaginator, Path.Combine(output, "assistenza-vuota"))).Contains("Nessuna assistenza"), "Mese vuoto esplicito in stampa");
    });

    private static void TestFacsimiliMensili()
    {
        var output = Path.GetFullPath("artifacts/facsimili-2026-11-27");
        Directory.CreateDirectory(output);
        var assistance = MonthlyFacsimile.Assistenza("Marzo 2027", [new("Ispettore", "Esempio Assistenza", [new(2027, 3, 5), new(2027, 3, 2), new(2027, 3, 5)])]);
        var offsite = MonthlyFacsimile.FuoriSede("Marzo 2027", [new()
        {
            PerId = 99999, Qualifica = "Ispettore", Cognome = "Esempio", Nome = "Fuori sede",
            DateServizio = [new(2027, 3, 2), new(2027, 3, 5)],
        }]);
        XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
        foreach (var (name, model) in new[] { ("assistenza-compilata", assistance), ("fuori-sede-compilato", offsite) })
        {
            File.WriteAllBytes(Path.Combine(output, name + ".docx"), model.Docx);
            using var archive = new ZipArchive(new MemoryStream(model.Docx), ZipArchiveMode.Read);
            AssertTrue(archive.GetEntry("word/media/image1.png") is not null, "Stemma conservato nel Word");
            var xml = XDocument.Load(archive.GetEntry("word/document.xml")!.Open());
            var paragraphs = xml.Descendants(w + "p").Select(p => string.Concat(p.Descendants(w + "t").Select(t => t.Value))).ToArray();
            AssertTrue(paragraphs.Count(p => p.Contains("MARZO 2027")) == 2, "Mese e anno compilati in oggetto e dichiarazione, anche tra piu run Word");
            AssertTrue(paragraphs.Any(p => p.Contains("Il sottoscritto ___")) && paragraphs.Any(p => p.Contains("La Spezia, ___")), "Spazi manuali del dichiarante e data conservati");
            AssertTrue(xml.Descendants(w + "tbl").Count() == 1, "Nessuna seconda tabella vuota del facsimile");
            AssertEqual(4, xml.Descendants(w + "tbl").Single().Elements(w + "tr").First().Elements(w + "tc").Count(), "Quattro colonne del modello originale");
            AssertTrue(xml.Descendants(w + "tblHeader").Any(), "Intestazione Word ripetibile sulle pagine successive");
            AssertTrue(!archive.Entries.Any(e => e.FullName.StartsWith("word/embeddings/")), "Solo stemma come immagine nel modello");
            AssertTrue(!xml.Descendants(w + "t").Any(t => t.Value.Contains("99999")), "Il modello non aggiunge una colonna PerID");
            if (model.IsAssistenza)
            {
                AssertTrue(model.Headers.SequenceEqual(new[] { "Qualifica", "Nome", "Giornate svolte", "Totale" }), "Colonne assistenza aggiornate anche nel Word");
                var data = xml.Descendants(w + "tbl").Single().Elements(w + "tr").Skip(1).Single()
                    .Elements(w + "tc").Select(c => string.Concat(c.Descendants(w + "t").Select(t => t.Value))).ToArray();
                AssertTrue(data.SequenceEqual(new[] { "Isp.", "Esempio Assistenza", "02/03/2027, 05/03/2027", "2" }), "Word: qualifica abbreviata, nome, date distinte ordinate e totale coerente");
                using var offsiteArchive = new ZipArchive(new MemoryStream(offsite.Docx), ZipArchiveMode.Read);
                var offsiteXml = XDocument.Load(offsiteArchive.GetEntry("word/document.xml")!.Open());
                AssertEqual(offsiteXml.Descendants(w + "tblGrid").Single().ToString(), xml.Descendants(w + "tblGrid").Single().ToString(), "Larghezze delle colonne come nel fuori sede");
            }
            var print = MonthlyFacsimilePrintService.Build(model);
            var text = string.Join(" ", EsportaPagine(print.DocumentPaginator, Path.Combine(output, name)));
            AssertTrue(text.Contains("MARZO 2027") && text.Contains("Esempio"), "Stampa e Word usano gli stessi dati");
        }
        var many = MonthlyFacsimile.FuoriSede("Marzo 2027", Enumerable.Range(1, 30).Select(i => new IndennitaFuoriSedeSummary
        {
            Cognome = $"Operatore{i:00}", Nome = "Esempio", Qualifica = "Assistente Capo",
            DateServizio = Enumerable.Range(1, 28).Select(day => new DateOnly(2027, 3, day)).ToList(),
        }));
        var manyAssistance = MonthlyFacsimile.Assistenza("Marzo 2027", Enumerable.Range(1, 30)
            .Select(i => new AssistenzaSmzRiepilogo("Assistente Capo", $"Operatore{i:00} Esempio",
                Enumerable.Range(1, 28).Select(day => new DateOnly(2027, 3, day)).ToArray())).ToArray());
        foreach (var model in new[] { many, manyAssistance })
        foreach (var size in new[] { new Size(793.7, 1122.5), new Size(760, 1080) })
        {
            var document = MonthlyFacsimilePrintService.Build(model, size);
            var pages = EsportaPagine(document.DocumentPaginator, Path.Combine(output, $"{(model.IsAssistenza ? "assistenza" : "fuori-sede")}-esteso-{size.Width:0}"));
            AssertTrue(pages.Count > 1 && pages.All(p => p.Contains(model.IsAssistenza ? "Giornate svolte" : "COGNOME NOME")), "Intestazioni ripetute nelle pagine di continuazione");
            AssertTrue(pages.Last().Contains("Operatore30") && pages.Last().Contains("Il DIRETTORE"), "Ultima riga e firme nella stessa pagina");
            AssertTrue(pages.Take(pages.Count - 1).All(p => !p.Contains("Il DIRETTORE")), "Firme solo a fine elenco");
            var all = string.Join(" ", pages);
            AssertTrue(Enumerable.Range(1, 30).All(i => all.Contains($"Operatore{i:00}")), "Nessun operatore perso nelle continuazioni");
        }
    }
}
