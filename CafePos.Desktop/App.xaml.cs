using System.Globalization;
using System.Windows;
using CafePos.Business;
using CafePos.DataAccess;
using CafePos.DataAccess.Repositories;

namespace CafePos.Desktop;

public partial class App : Application
{
    public static DbConnectionFactory ConnectionFactory { get; private set; } = null!;
    public static PosService PosService { get; private set; } = null!;
    public static KitchenService KitchenService { get; private set; } = null!;
    public static ReportService ReportService { get; private set; } = null!;
    public static MenuService MenuService { get; private set; } = null!;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var trCulture = new CultureInfo("tr-TR");
        CultureInfo.DefaultThreadCurrentCulture = trCulture;
        CultureInfo.DefaultThreadCurrentUICulture = trCulture;

        ConnectionFactory = new DbConnectionFactory(@".\SQLEXPRESS", "CafePosDb");
        var initializer = new DatabaseInitializer(ConnectionFactory);

        try
        {
            await initializer.InitializeAsync();
        }
        catch (Exception ex)
        {
            try
            {
                System.IO.File.WriteAllText(
                    System.IO.Path.Combine(AppContext.BaseDirectory, "startup_error.log"),
                    ex.ToString());
            }
            catch { }

            MessageBox.Show(
                $"MSSQL veritabanına ({ConnectionFactory.ServerName}) bağlanılırken hata oluştu:\n\n{ex.Message}\n\nLütfen SQL Server Express servisinin çalıştığından emin olun.",
                "Veritabanı Bağlantı Hatası",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(-1);
            return;
        }

        var tableRepo = new TableRepository(ConnectionFactory);
        var productRepo = new ProductRepository(ConnectionFactory);
        var orderRepo = new OrderRepository(ConnectionFactory);
        var reportRepo = new ReportRepository(ConnectionFactory);

        PosService = new PosService(tableRepo, orderRepo);
        KitchenService = new KitchenService(orderRepo, PosService);
        ReportService = new ReportService(reportRepo);
        MenuService = new MenuService(productRepo);

        var mainWindow = new MainWindow();
        MainWindow = mainWindow;
        mainWindow.Show();
    }
}
