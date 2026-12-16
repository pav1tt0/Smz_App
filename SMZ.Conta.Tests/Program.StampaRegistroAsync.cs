using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Threading;
using SMZ.Conta.App.Models;
using SMZ.Conta.App.Printing;
using SMZ.Conta.App.ViewModels;

namespace SMZ.Conta.Tests;

internal static partial class Program
{
    private static void TestStampaRegistroAsincrona() => ConDatabaseServiziIsolato(repository =>
    {
        PreparaRegistro(repository);
        var oldContext = SynchronizationContext.Current;
        var dispatcher = Dispatcher.CurrentDispatcher;
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(dispatcher));
        var shell = new SMZ.Conta.App.MainWindow(new AccessSession(0, "Verifica stampa", AccessRole.Administrator, false));
        try
        {
            var vm = (MainWindowViewModel)shell.DataContext;
            var service = new RegistroImmersioniMensilePrintService(repository);
            var workerMethod = typeof(RegistroImmersioniMensilePrintService).GetMethod("PrepareAndPrintAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var vmMethod = typeof(MainWindowViewModel).GetMethod("EseguiStampaRegistroAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var uiThread = Environment.CurrentManagedThreadId;
            var output = Path.GetFullPath("artifacts/verifica-registro-2026-12-16");
            Directory.CreateDirectory(output);
            Task Esegui(Func<IProgress<string>, Task<bool>> action) => (Task)vmMethod.Invoke(vm, [action])!;
            Task Worker(RegistroImmersioniMensilePrintLayout layout, Action<DocumentPaginator> submit, IProgress<string> progress) =>
                (Task)workerMethod.Invoke(service, [new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), layout, submit, progress])!;

            foreach (var layout in Enum.GetValues<RegistroImmersioniMensilePrintLayout>())
            {
                using var entered = new ManualResetEventSlim();
                using var release = new ManualResetEventSlim();
                var responsive = false;
                List<string>? texts = null;
                var task = Esegui(async progress =>
                {
                    await Worker(layout, paginator =>
                    {
                        AssertTrue(Environment.CurrentManagedThreadId != uiThread, "Impaginazione e invio sul thread della finestra.");
                        AssertEqual(ApartmentState.STA, Thread.CurrentThread.GetApartmentState(), "Thread WPF STA");
                        entered.Set();
                        if (!release.Wait(TimeSpan.FromSeconds(15))) throw new TimeoutException("La finestra non risponde durante la stampa.");
                        texts = EsportaPagine(paginator, Path.Combine(output, $"registro-asincrono-{layout}"));
                    }, progress);
                    return true;
                });
                AssertTrue(vm.IsStampaRegistroInCorso && !task.IsCompleted, "La stampa deve restituire il controllo alla finestra.");
                AssertTrue(!vm.PrintRegistroImmersioniMensileCommand.CanExecute(null) && !vm.PrintRegistroImmersioniMensileCompattoCommand.CanExecute(null), "Entrambi i pulsanti disabilitati durante il lavoro.");
                var duplicate = false;
                AttendiConInterfaccia(Esegui(_ => { duplicate = true; return Task.FromResult(true); }));
                AssertTrue(!duplicate, "Avviata una seconda stampa sovrapposta.");

                Exception? navigationError = null;
                var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(20) };
                timer.Tick += (_, _) =>
                {
                    if (!entered.IsSet) return;
                    timer.Stop();
                    try
                    {
                        vm.SezioneAttivaIndex = 0;
                        vm.Stato = "Navigazione dashboard durante la stampa";
                        shell.Measure(new Size(1200, 850));
                        shell.Arrange(new Rect(0, 0, 1200, 850));
                        shell.UpdateLayout();
                        AssertEqual(Visibility.Visible, ((ProgressBar)shell.FindName("RegistroPrintProgress")).Visibility, "Attesa visibile anche dalla dashboard");
                        AssertEqual(vm.StampaRegistroMessaggio, ((TextBlock)shell.FindName("FooterStatusText")).Text, "La navigazione non nasconde il messaggio di stampa");
                        AssertTrue(vm.StampaRegistroMessaggio.Contains("stampante"), "Avanzamento fino all'invio alla stampante.");
                        responsive = true;
                    }
                    catch (Exception ex) { navigationError = ex; }
                    finally { release.Set(); }
                };
                timer.Start();
                try { AttendiConInterfaccia(task); }
                finally { timer.Stop(); release.Set(); }
                if (navigationError is not null) throw navigationError;
                AssertTrue(responsive, "Dashboard non utilizzabile durante la stampa.");
                AssertTrue(!vm.IsStampaRegistroInCorso && vm.PrintRegistroImmersioniMensileCommand.CanExecute(null)
                    && vm.PrintRegistroImmersioniMensileCompattoCommand.CanExecute(null), "Pulsanti riabilitati a fine stampa.");
                AssertTrue(vm.Stato.Contains("inviata"), "Esito stampa assente.");
                AssertEqual(3, texts!.Count, "Frontespizio, servizio e riepilogo anche dal thread separato");
                AssertTrue(texts[0].Contains("Mese di Novembre 2026") && texts[1].Contains("IMMERSIONE 2") && texts[1].Contains("ORD"), "Contenuti persi nella stampa asincrona.");
            }

            AttendiConInterfaccia(Esegui(async progress =>
            {
                await Worker(RegistroImmersioniMensilePrintLayout.Normale, _ => throw new InvalidOperationException("STAMPANTE-NON-DISPONIBILE"), progress);
                return true;
            }));
            AssertTrue(!vm.IsStampaRegistroInCorso && vm.Stato.Contains("STAMPANTE-NON-DISPONIBILE"), "Errore worker non propagato o attesa non rimossa.");
            AttendiConInterfaccia(Esegui(_ => Task.FromResult(false)));
            AssertTrue(!vm.IsStampaRegistroInCorso && vm.Stato.Contains("annullata") && !vm.Stato.Contains("inviata"), "Chiusura della scelta stampante segnalata come stampa inviata.");

            var baseVm = new MainWindowViewModel(new AccessSession(0, "Base", AccessRole.Base, false));
            var unauthorized = false;
            Func<IProgress<string>, Task<bool>> forbidden = _ => { unauthorized = true; return Task.FromResult(true); };
            AttendiConInterfaccia((Task)vmMethod.Invoke(baseVm, [forbidden])!);
            AssertTrue(!unauthorized && !baseVm.PrintRegistroImmersioniMensileCommand.CanExecute(null), "Stampa asincrona accessibile al ruolo base.");
        }
        finally
        {
            shell.Close();
            SynchronizationContext.SetSynchronizationContext(oldContext);
        }
    });

    private static void AttendiConInterfaccia(Task task)
    {
        if (!task.IsCompleted)
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            var frame = new DispatcherFrame();
            var timeout = new DispatcherTimer { Interval = TimeSpan.FromSeconds(45) };
            timeout.Tick += (_, _) => frame.Continue = false;
            _ = task.ContinueWith(_ => dispatcher.BeginInvoke(() => frame.Continue = false), TaskScheduler.Default);
            timeout.Start();
            try { Dispatcher.PushFrame(frame); }
            finally { timeout.Stop(); }
            AssertTrue(task.IsCompleted, "Timeout del lavoro di stampa asincrono.");
        }
        task.GetAwaiter().GetResult();
    }
}
