using System.IO;
using System.IO.Compression;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Data.Sqlite;
using SMZ.Conta.App.Data;
using SMZ.Conta.App.Models;
using SMZ.Conta.App.ViewModels;
using SMZ.Conta.App.Views;

namespace SMZ.Conta.Tests;

internal static partial class Program
{
    private static void TestCorrezioneIdentitaCompleta() => ConDatabaseServiziIsolato(repository =>
    {
        var person = CreaPersonale(811, "Prova", "Cecilia 234473", "IDENTITA811", "prova@example.test");
        person.Attagliamento = [new() { Voce = "Muta", TagliaMisura = "M", Note = "Conservare" }];
        person.VisiteMediche = [new() { TipoVisita = "Annuale", Note = "Storico visita" }];
        person.Abilitazioni = [new() { TipoAbilitazioneId = repository.GetTipiAbilitazione().First().TipoAbilitazioneId, Note = "Storico abilitazione" }];
        repository.SavePersonale(person, true);
        repository.SavePersonale(CreaPersonale(812, "Altro", "Admin", "IDENTITA812", ""), true);
        var access = new AccessService();
        access.CreateFirstAdministrator(812, "AdminIdentita!2026");
        access.CreateUser(812, 811, AccessRole.Advanced, "PersonaIdentita!2026");
        var admin = access.Authenticate(812, "AdminIdentita!2026");
        var accountBefore = IdentityScalar("SELECT PasswordHash || PasswordSalt || Iterazioni || Ruolo || Attivo || CambioPasswordRichiesto || CreatoIl || AggiornatoIl FROM UtentiAccesso WHERE PerId=811;");
        var service = ServizioPeriodo(repository, new DateOnly(2026, 11, 20), "IDENTITA");
        service.ResponsabileServizioPerId = 811;
        service.Partecipanti = [new() { PerId = 811, GruppoOperativoId = 1, Presente = true }];
        service.Immersioni = [new() { NumeroImmersione = 1, DirettoreImmersionePerId = 811, OperatoreSoccorsoPerId = 811,
            AssistenteBlsdPerId = 811, AssistenteSanitarioPerId = 811 }];
        service.OperatoriSubEsterni = [new() { PerId = 811, Nominativo = "Esterno diverso", Reparto = "Altro reparto", GruppoOperativoId = 1 }];
        repository.SaveServizioGiornaliero(service);
        IdentitySql("""
            INSERT INTO ElaborazioniMensili (ElaborazioneMensileId, Anno, Mese) VALUES (900,2026,11);
            INSERT INTO ElaborazioneMensileRighe (ElaborazioneMensileId, TipoRiga, PerId, Cognome, Nome, Tariffa, OreOrd, Importo)
            VALUES (900,'SMZ',811,'Prova','Cecilia 234473',27.5,2,55),
                   (900,'SANITARIO',811,'Prova','Cecilia 234473',0,0,0),
                   (900,'SMZ',811,'Esterno diverso','Altro reparto',12,3,36);
            """);
        var participantId = IdentityScalar("SELECT ServizioPartecipanteId FROM ServizioPartecipanti WHERE PerId=811;");
        var backup = new PersonaleIdentityService().Correct(admin, 811, 234473, " Prova ", " Cecilia ");
        AssertTrue(File.Exists(backup), "Backup precedente obbligatorio");
        AssertTrue(!repository.ExistsPersonale(811) && repository.ExistsPersonale(234473), "Chiave corretta senza duplicare la scheda");
        var corrected = repository.GetPersonaleById(234473)!;
        AssertEqual("Cecilia", corrected.Nome, "Nome ripulito");
        AssertEqual("prova@example.test", corrected.Mail1Utente, "Recapiti conservati");
        AssertEqual("Storico visita", corrected.VisiteMediche.Single().Note, "Visite conservate");
        AssertEqual("Storico abilitazione", corrected.Abilitazioni.Single().Note, "Abilitazioni conservate");
        AssertEqual("M", corrected.Attagliamento.Single().TagliaMisura, "Attagliamento conservato");
        AssertEqual(participantId, IdentityScalar("SELECT ServizioPartecipanteId FROM ServizioPartecipanti WHERE PerId=234473;"), "Partecipazioni conservano la propria chiave");
        AssertEqual("234473", IdentityScalar("SELECT ResponsabileServizioPerId FROM ServiziGiornalieri WHERE NumeroOrdineServizio='IDENTITA';"), "Responsabile servizio corretto");
        AssertEqual("1", IdentityScalar("SELECT COUNT(*) FROM ServizioImmersioni WHERE DirettoreImmersionePerId=234473 AND OperatoreSoccorsoPerId=234473 AND AssistenteBlsdPerId=234473 AND AssistenteSanitarioPerId=234473;"), "Tutti gli incarichi corretti");
        AssertEqual("1", IdentityScalar("SELECT COUNT(*) FROM ServizioOperatoriSubEsterni WHERE PerId=811 AND Nominativo='Esterno diverso';"), "Esterno omonumero conservato");
        AssertEqual("2", IdentityScalar("SELECT COUNT(*) FROM ElaborazioneMensileRighe WHERE PerId=234473 AND Nome='Cecilia';"), "Chiusure interne corrette");
        AssertEqual("1", IdentityScalar("SELECT COUNT(*) FROM ElaborazioneMensileRighe WHERE PerId=811 AND Cognome='Esterno diverso' AND Importo=36;"), "Chiusura esterno conservata");
        AssertEqual("1", IdentityScalar("SELECT COUNT(*) FROM ElaborazioneMensileRighe WHERE PerId=234473 AND TipoRiga='SMZ' AND Importo=55 AND Tariffa=27.5 AND OreOrd=2;"), "Importi e ore chiusi conservati");
        AssertEqual(accountBefore, IdentityScalar("SELECT PasswordHash || PasswordSalt || Iterazioni || Ruolo || Attivo || CambioPasswordRichiesto || CreatoIl || AggiornatoIl FROM UtentiAccesso WHERE PerId=234473;"), "Credenziali e metadati conservati");
        AssertEqual(AccessRole.Advanced, access.Authenticate(234473, "PersonaIdentita!2026").Role, "Login con nuovo PerID e vecchia password");
        AssertThrows(() => access.Authenticate(811, "PersonaIdentita!2026"), "Vecchio login ancora valido");
        using (var zip = ZipFile.OpenRead(backup))
        {
            var path = Path.Combine(DatabasePaths.AppDataDirectory, "prima-correzione.db");
            zip.GetEntry("smz-conta.db")!.ExtractToFile(path);
            using var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Mode = SqliteOpenMode.ReadOnly }.ToString());
            db.Open();
            using var command = db.CreateCommand();
            command.CommandText = "SELECT Nome FROM Personale WHERE PerId=811;";
            AssertEqual("Cecilia 234473", (string)command.ExecuteScalar()!, "Backup contiene dati prima della correzione");
        }
        // The administrator may also correct their own ID without losing the only admin account.
        new PersonaleIdentityService().Correct(admin, 812, 234474, "Altro", "Admin");
        AssertTrue(access.Authenticate(234474, "AdminIdentita!2026").IsAdministrator, "Admin resta disponibile dopo la propria correzione");
        AssertThrows(() => new PersonaleIdentityService().Correct(admin, 234473, 234475, "Prova", "Cecilia"), "Sessione precedente admin ancora valida");
    });

    private static void TestCorrezioneIdentitaRifiuti() => ConDatabaseServiziIsolato(repository =>
    {
        foreach (var id in new[] { 821, 822, 823 })
            repository.SavePersonale(CreaPersonale(id, "Prova", "Nome", $"IDENTITA{id}", ""), true);
        var access = new AccessService();
        access.CreateFirstAdministrator(821, "AdminIdentita!2026");
        access.CreateUser(821, 822, AccessRole.Advanced, "AvanzatoIdentita!2026");
        access.CreateUser(821, 823, AccessRole.Base, "BaseIdentita!2026");
        var admin = access.Authenticate(821, "AdminIdentita!2026");
        var service = new PersonaleIdentityService();
        var before = IdentitySnapshot();
        foreach (var role in new[] { AccessRole.Base, AccessRole.Advanced })
            AssertThrows(() => service.Correct(new AccessSession(822, "Nome", role, false), 823, 824, "Prova", "Nome"), "Ruolo non admin accettato");
        AssertThrows(() => service.Correct(new AccessSession(822, "Admin falso", AccessRole.Administrator, false), 823, 824, "Prova", "Nome"), "Ruolo falsificato accettato dal backend");
#if !DEBUG
        AssertThrows(() => service.Correct(new AccessSession(0, "Sistema", AccessRole.Administrator, false), 823, 824, "Prova", "Nome"), "Sessione senza autenticazione accettata in Release");
#endif
        AssertThrows(() => service.Correct(admin, 823, 822, "Prova", "Nome"), "PerID duplicato accettato");
        AssertThrows(() => service.Correct(admin, 823, 0, "Prova", "Nome"), "PerID zero accettato");
        AssertThrows(() => service.Correct(admin, 999, 824, "Prova", "Nome"), "Scheda inesistente accettata");
        AssertThrows(() => service.Correct(admin, 823, 824, "Prova", "Cecilia 234473"), "Numero nel nome accettato");
        AssertEqual(before, IdentitySnapshot(), "Rifiuti non cambiano alcun dato");

        // Backup destination failure must prevent the first database write.
        var blocked = Path.Combine(DatabasePaths.AppDataDirectory, "backup-non-scrivibile");
        File.WriteAllText(blocked, "file al posto della cartella");
        File.WriteAllText(DatabasePaths.BackupSettingsPath, JsonSerializer.Serialize(new BackupSettings { LocalBackupDirectory = blocked }));
        AssertThrows(() => service.Correct(admin, 823, 824, "Prova", "Nome"), "Correzione senza backup consentita");
        AssertEqual(before, IdentitySnapshot(), "Backup fallito conserva tutti i dati");
        File.Delete(DatabasePaths.BackupSettingsPath);

        // Inject a failure at the last update, after personnel and links were changed.
        IdentitySql("CREATE TRIGGER fail_identity BEFORE UPDATE OF PerId ON UtentiAccesso WHEN OLD.PerId=823 BEGIN SELECT RAISE(ABORT, 'errore simulato'); END;");
        AssertThrows(() => service.Correct(admin, 823, 824, "Prova", "Nome corretto"), "Errore finale ignorato");
        AssertEqual(before, IdentitySnapshot(), "Rollback completo, inclusi account e nomi");
        IdentitySql("DROP TRIGGER fail_identity;");
        service.Correct(admin, 823, 823, "Corretto", "Nome");
        AssertEqual("Corretto", repository.GetPersonaleById(823)!.Cognome, "Sola correzione nominativo con PerID invariato");
        IdentitySql("""
            INSERT INTO ElaborazioniMensili (ElaborazioneMensileId, Anno, Mese) VALUES (901,2026,11);
            INSERT INTO ElaborazioneMensileRighe (ElaborazioneMensileId, TipoRiga, PerId, Cognome, Nome)
            VALUES (901,'SMZ',823,'Identita non riconosciuta','Nome');
            """);
        var ambiguousBefore = IdentitySnapshot();
        AssertThrows(() => service.Correct(admin, 823, 824, "Corretto", "Nome"), "Chiusura con identita ambigua spostata");
        AssertEqual(ambiguousBefore, IdentitySnapshot(), "Chiusure ambigue e altri dati conservati");
    });

    private static void TestCorrezioneIdentitaInterfaccia() => ConDatabaseServiziIsolato(repository =>
    {
        Application.Current.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        Application.Current.Resources["BoolToVisibilityConverter"] = new BooleanToVisibilityConverter();
        foreach (var role in new[] { AccessRole.Base, AccessRole.Advanced, AccessRole.Administrator })
        {
            var vm = new MainWindowViewModel(new AccessSession(0, "Prova", role, false));
            AssertTrue(!vm.CorrectPersonaleIdentityCommand.CanExecute(null), "Nessuna scheda: correzione disabilitata");
            vm.PerId = 830;
            AssertEqual(role == AccessRole.Administrator, vm.CorrectPersonaleIdentityCommand.CanExecute(null), "Solo admin corregge scheda esistente");
            if (role != AccessRole.Administrator) vm.CorrectPersonaleIdentityCommand.Execute(null);
            vm.Nome = "Cecilia 234473";
            vm.Cognome = "Turturiello";
            vm.PerIdInput = "830";
            vm.CodiceFiscale = "IDENTITA830";
            var build = typeof(MainWindowViewModel).GetMethod("BuildModelFromEditor", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            var error = CaptureException(() => build.Invoke(vm, null), "Editor salva numeri nel nome");
            AssertTrue(error.InnerException?.Message.Contains("numeri") == true, "Editor segnala il numero nel nome");
            vm.Nome = "Cecilia";
            AssertTrue(build.Invoke(vm, null) is Personale, "Nome corretto salvabile dall'editor");
        }
        PersonaleIdentityService.ValidateNames("D'Angelo", "Anna Maria");
        AssertThrows(() => PersonaleIdentityService.ValidateNames("Prova12345", "Nome"), "Cognome numerico accettato");
        var dialog = new CorrectPersonaleIdentityWindow(new AccessSession(0, "Prova", AccessRole.Administrator, false),
            CreaPersonale(830, "Turturiello", "Cecilia 234473", "IDENTITA830", ""));
        dialog.Measure(new Size(600, 610)); dialog.Arrange(new Rect(0, 0, 600, 610)); dialog.UpdateLayout();
        AssertEqual("830", ((TextBox)dialog.FindName("NewPerIdInput")).Text, "Dialogo mostra PerID attuale");
        AssertEqual("Cecilia 234473", ((TextBox)dialog.FindName("NameInput")).Text, "Nome da correggere visibile");
        AssertEqual(false, ((CheckBox)dialog.FindName("ConfirmationInput")).IsChecked ?? false, "Conferma mai preselezionata");
        var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap(600, 610, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
        var background = new System.Windows.Media.DrawingVisual();
        using (var drawing = background.RenderOpen())
            drawing.DrawRectangle((System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString("#F3F6FA")!, null, new Rect(0, 0, 600, 610));
        bitmap.Render(background);
        var visual = (FrameworkElement)dialog.Content;
        visual.Measure(new Size(600, 610)); visual.Arrange(new Rect(0, 0, 600, 610)); visual.UpdateLayout();
        bitmap.Render(visual);
        var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
        encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
        var artifacts = Path.Combine(Directory.GetCurrentDirectory(), "artifacts", "correzione-perid-2026-11-25");
        Directory.CreateDirectory(artifacts);
        using (var output = File.Create(Path.Combine(artifacts, "dialogo.png"))) encoder.Save(output);
        dialog.Close();
    });

    private static string IdentityScalar(string sql)
    {
        using var db = new SqliteConnection(DatabasePaths.ConnectionString); db.Open();
        using var command = db.CreateCommand(); command.CommandText = sql;
        return Convert.ToString(command.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture) ?? "";
    }
    private static void IdentitySql(string sql)
    {
        using var db = new SqliteConnection(DatabasePaths.ConnectionString); db.Open();
        using var command = db.CreateCommand(); command.CommandText = sql; command.ExecuteNonQuery();
    }
    private static string IdentitySnapshot()
    {
        using var db = new SqliteConnection(DatabasePaths.ConnectionString); db.Open();
        using var tables = db.CreateCommand(); tables.CommandText = "SELECT name FROM sqlite_schema WHERE type='table' ORDER BY name;";
        var names = new List<string>(); using (var r = tables.ExecuteReader()) while (r.Read()) names.Add(r.GetString(0));
        var snapshot = new Dictionary<string, List<object[]>>();
        foreach (var name in names)
        {
            using var command = db.CreateCommand(); command.CommandText = $"SELECT * FROM \"{name.Replace("\"", "\"\"")}\" ORDER BY rowid;";
            using var reader = command.ExecuteReader(); var rows = new List<object[]>();
            while (reader.Read()) { var values = new object[reader.FieldCount]; reader.GetValues(values); rows.Add(values); }
            snapshot[name] = rows;
        }
        return JsonSerializer.Serialize(snapshot);
    }
}
