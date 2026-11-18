using System.IO;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OtoYedekParca.Data;
using OtoYedekParca.Data.Context;
using OtoYedekParca.Service;
using OtoYedekParca.Service.Interfaces;
using OtoYedekParca.UI.Services;
using OtoYedekParca.UI.ViewModels;
using OtoYedekParca.UI.Views;

namespace OtoYedekParca.UI;

public partial class App : Application
{
    public static IServiceProvider ServiceProvider { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        this.ShutdownMode = ShutdownMode.OnExplicitShutdown;

        this.DispatcherUnhandledException += (s, ev) =>
        {
            var msg = ev.Exception?.Message ?? "Bilinmeyen hata";
            
            MessageBox.Show(
                $"İşlem sırasında beklenmedik bir durum oluştu.\n\nSebep: {msg}\n\n(Uygulama güvenli bir şekilde çalışmaya devam ediyor.)",
                "Bilgi",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
                
            ev.Handled = true;
        };

        AppDomain.CurrentDomain.UnhandledException += (s, ev) =>
        {
            var ex = ev.ExceptionObject as Exception;
            var msg = ex?.Message ?? "Bilinmeyen kritik hata";
            
            MessageBox.Show(
                $"Sistemde beklenmedik bir ağ veya veritabanı kesintisi yaşandı.\n\nDetay: {msg}\n\nUygulama bütünlüğünü korumak için yeniden başlatmanız gerekebilir.",
                "Sistem Uyarısı",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        };

        TaskScheduler.UnobservedTaskException += (s, ev) =>
        {
            ev.SetObserved(); // Arka plan görev hataları çökmeye sebep olmasın
        };

        try
        {
            var serviceCollection = new ServiceCollection();
            ConfigureServices(serviceCollection);
            ServiceProvider = serviceCollection.BuildServiceProvider();

            var mainWindow = ServiceProvider.GetRequiredService<MainWindow>();
            
            // Arka planda DB dinleme servisini başlat
            var notificationService = ServiceProvider.GetRequiredService<IDatabaseNotificationService>();
            _ = notificationService.StartListeningAsync();

            this.ShutdownMode = ShutdownMode.OnMainWindowClose;
            this.MainWindow = mainWindow;
            mainWindow.Show();

            // Veritabanı Migration ve Seed işlemlerini tamamen arka planda çalıştır
            _ = Task.Run(async () =>
            {
                try
                {
                    using (var scope = ServiceProvider.CreateScope())
                    {
                        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                        try
                        {
                            await context.Database.OpenConnectionAsync();
                        }
                        catch
                        {
                            // İlk kurulumda veritabanı henüz oluşturulmamışsa MigrateAsync ile oluşturup bağlantıyı aç
                            await context.Database.MigrateAsync();
                            await context.Database.OpenConnectionAsync();
                        }

                        try
                        {
                            await context.Database.ExecuteSqlRawAsync("SELECT pg_advisory_lock(84729103);");
                            try
                            {
                                await context.Database.MigrateAsync();

                                // PostgreSQL Trigger ve Fonksiyonlarının Kesin Varlığını Sağla (Urunler ve Markalar - Lock-safe)
                                var sql = @"
                                    CREATE OR REPLACE FUNCTION notify_urun_degisiklik()
                                    RETURNS trigger AS $$
                                    BEGIN
                                        PERFORM pg_notify('parca_degisim_kanali', COALESCE(NEW.""Id"", OLD.""Id"")::text);
                                        RETURN NEW;
                                    END;
                                    $$ LANGUAGE plpgsql;

                                    CREATE OR REPLACE FUNCTION notify_marka_degisiklik()
                                    RETURNS trigger AS $$
                                    BEGIN
                                        PERFORM pg_notify('parca_degisim_kanali', 'marka');
                                        RETURN NULL;
                                    END;
                                    $$ LANGUAGE plpgsql;

                                    DO $$
                                    BEGIN
                                        IF NOT EXISTS (SELECT 1 FROM pg_trigger WHERE tgname = 'trg_urun_degisiklik') THEN
                                            CREATE TRIGGER trg_urun_degisiklik
                                            AFTER INSERT OR UPDATE OR DELETE ON ""Urunler""
                                            FOR EACH ROW EXECUTE FUNCTION notify_urun_degisiklik();
                                        END IF;

                                        IF NOT EXISTS (SELECT 1 FROM pg_trigger WHERE tgname = 'trg_marka_degisiklik') THEN
                                            CREATE TRIGGER trg_marka_degisiklik
                                            AFTER INSERT OR UPDATE OR DELETE ON ""Markalar""
                                            FOR EACH STATEMENT EXECUTE FUNCTION notify_marka_degisiklik();
                                        END IF;
                                    END $$;

                                    CREATE INDEX IF NOT EXISTS ""IX_StokHareketleri_IslemTarihi_HareketTipi""
                                    ON ""StokHareketleri"" (""IslemTarihi"", ""HareketTipi"");

                                    CREATE INDEX IF NOT EXISTS ""IX_StokHareketleri_UrunId_HareketTipi_IslemTarihi""
                                    ON ""StokHareketleri"" (""UrunId"", ""HareketTipi"", ""IslemTarihi"");
                                ";
                                await context.Database.ExecuteSqlRawAsync(sql);

                                // Eksik varsayılan binek araç markalarını tamamla (özel markalara dokunmaz)
                                var seeder = scope.ServiceProvider.GetRequiredService<ITestDataSeeder>();
                                await seeder.SyncBrandsAsync();

                                // Canlı yayın (production) için örnek veri üretimi kapatıldı
                                // await DatabaseSeeder.SeedAsync(context);

                                // Dummy data seeder kapatıldı (Üretim sürümü için temiz veritabanı)
                                // await seeder.ClearDummyProductsAsync();
                                // await seeder.SeedDummyProductsAsync(10000);
                            }
                            finally
                            {
                                await context.Database.ExecuteSqlRawAsync("SELECT pg_advisory_unlock(84729103);");
                            }
                        }
                        finally
                        {
                            await context.Database.CloseConnectionAsync();
                        }
                    }

                    // İşlemler bitince önbelleği sıfırlayarak UI'da Markaları taze yükle
                    var vm = ServiceProvider.GetService<MarkalarViewModel>();
                    if (vm != null)
                    {
                        await vm.YenileAsync();
                    }
                }
                catch (Exception ex)
                {
                    if (Application.Current?.Dispatcher != null && !Application.Current.Dispatcher.HasShutdownStarted)
                    {
                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            MessageBox.Show(
                                $"Veritabanı sunucusuna bağlanılamadı veya veritabanı hazırlığı başarısız oldu.\n\nLütfen PostgreSQL servisinin çalıştığından ve 'appsettings.json' içindeki bağlantı ayarlarının doğru olduğundan emin olun.\n\nDetay: {ex.Message}",
                                "Veritabanı Bağlantı Hatası",
                                MessageBoxButton.OK,
                                MessageBoxImage.Error);
                            this.Shutdown();
                        });
                    }
                }
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.ToString(), "Başlatma Hatası");
            this.Shutdown();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (ServiceProvider is IDisposable disposableProvider)
        {
            disposableProvider.Dispose();
        }
        base.OnExit(e);
    }

    private void ConfigureServices(IServiceCollection services)
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .Build();

        var connectionString = configuration.GetConnectionString("DefaultConnection") 
                               ?? throw new InvalidOperationException("Connection string not found.");

        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddServiceDependencies(connectionString);

        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MarkalarViewModel>();
        services.AddTransient<ParcaListeViewModel>();
        services.AddTransient<YeniParcaViewModel>();
        services.AddTransient<SatisRaporViewModel>();

        services.AddTransient<MainWindow>();
        services.AddSingleton<MarkalarView>();
        services.AddTransient<ParcaListeView>();
        services.AddTransient<SatisRaporView>();
        services.AddTransient<YeniParcaWindow>();
        services.AddTransient<YeniMarkaWindow>();
        
        services.AddSingleton<IServiceProvider>(provider => provider);
    }
}
