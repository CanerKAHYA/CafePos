using Dapper;

namespace CafePos.DataAccess;

public class DatabaseInitializer
{
    private readonly DbConnectionFactory _factory;

    public DatabaseInitializer(DbConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        // 1. Veritabanı yoksa oluştur
        using (var masterConn = _factory.CreateMasterConnection())
        {
            masterConn.Open();
            var dbExists = await masterConn.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM sys.databases WHERE name = @DbName",
                new { DbName = _factory.DatabaseName });

            if (dbExists == 0)
            {
                await masterConn.ExecuteAsync($"CREATE DATABASE [{_factory.DatabaseName}]");
            }
        }

        // 2. Tabloları oluştur
        using var conn = _factory.CreateConnection();
        conn.Open();

        const string schemaSql = @"
IF OBJECT_ID('dbo.Categories', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Categories (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Name NVARCHAR(100) NOT NULL,
        Icon NVARCHAR(16) NOT NULL DEFAULT N'☕',
        ColorHex NVARCHAR(16) NOT NULL DEFAULT N'#6F4E37',
        DisplayOrder INT NOT NULL DEFAULT 0
    );
END;

IF OBJECT_ID('dbo.Products', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Products (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        CategoryId INT NOT NULL FOREIGN KEY REFERENCES dbo.Categories(Id),
        Name NVARCHAR(150) NOT NULL,
        Price DECIMAL(10,2) NOT NULL,
        Icon NVARCHAR(16) NOT NULL DEFAULT N'☕',
        IsActive BIT NOT NULL DEFAULT 1,
        SendToKitchen BIT NOT NULL DEFAULT 1
    );
END;

IF OBJECT_ID('dbo.DiningTables', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.DiningTables (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Name NVARCHAR(50) NOT NULL,
        Zone NVARCHAR(50) NOT NULL DEFAULT N'Salon',
        Capacity INT NOT NULL DEFAULT 4,
        Status INT NOT NULL DEFAULT 0
    );
END;

IF OBJECT_ID('dbo.Orders', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Orders (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        TableId INT NOT NULL FOREIGN KEY REFERENCES dbo.DiningTables(Id),
        Status INT NOT NULL DEFAULT 0,
        OpenedAt DATETIME2 NOT NULL DEFAULT GETDATE(),
        ClosedAt DATETIME2 NULL,
        SubTotal DECIMAL(10,2) NOT NULL DEFAULT 0,
        DiscountAmount DECIMAL(10,2) NOT NULL DEFAULT 0,
        TotalAmount DECIMAL(10,2) NOT NULL DEFAULT 0,
        Note NVARCHAR(300) NULL
    );
    CREATE INDEX IX_Orders_Status_ClosedAt ON dbo.Orders(Status, ClosedAt);
END;

IF OBJECT_ID('dbo.OrderItems', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OrderItems (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        OrderId INT NOT NULL FOREIGN KEY REFERENCES dbo.Orders(Id) ON DELETE CASCADE,
        ProductId INT NOT NULL FOREIGN KEY REFERENCES dbo.Products(Id),
        Quantity INT NOT NULL DEFAULT 1,
        UnitPrice DECIMAL(10,2) NOT NULL,
        Note NVARCHAR(200) NULL,
        KitchenStatus INT NOT NULL DEFAULT 0,
        CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE(),
        UpdatedAt DATETIME2 NULL
    );
    CREATE INDEX IX_OrderItems_KitchenStatus ON dbo.OrderItems(KitchenStatus, OrderId);
END;

IF OBJECT_ID('dbo.Payments', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Payments (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        OrderId INT NOT NULL FOREIGN KEY REFERENCES dbo.Orders(Id),
        Method INT NOT NULL,
        CashAmount DECIMAL(10,2) NOT NULL DEFAULT 0,
        CardAmount DECIMAL(10,2) NOT NULL DEFAULT 0,
        TotalPaid DECIMAL(10,2) NOT NULL DEFAULT 0,
        PaidAt DATETIME2 NOT NULL DEFAULT GETDATE()
    );
    CREATE INDEX IX_Payments_PaidAt ON dbo.Payments(PaidAt);
END;";

        await conn.ExecuteAsync(schemaSql);

        // 3. Başlangıç (Seed) verileri yoksa ekle
        var categoryCount = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.Categories");
        if (categoryCount == 0)
        {
            await SeedDataAsync(conn);
        }
    }

    private static async Task SeedDataAsync(System.Data.IDbConnection conn)
    {
        // Kategoriler
        const string insertCategories = @"
INSERT INTO dbo.Categories (Name, Icon, ColorHex, DisplayOrder) VALUES
(N'Sıcak Kahveler', N'☕', N'#6F4E37', 1),
(N'Soğuk Kahveler', N'🧊', N'#8B5E3C', 2),
(N'Çay & Bitki', N'🍵', N'#5A7D5A', 3),
(N'Tatlı & Pasta', N'🍰', N'#C67C4E', 4),
(N'Kahvaltı & Tost', N'🥐', N'#B07D4F', 5);";
        await conn.ExecuteAsync(insertCategories);

        // Ürünler
        const string insertProducts = @"
DECLARE @c1 INT = (SELECT TOP 1 Id FROM dbo.Categories WHERE Name = N'Sıcak Kahveler');
DECLARE @c2 INT = (SELECT TOP 1 Id FROM dbo.Categories WHERE Name = N'Soğuk Kahveler');
DECLARE @c3 INT = (SELECT TOP 1 Id FROM dbo.Categories WHERE Name = N'Çay & Bitki');
DECLARE @c4 INT = (SELECT TOP 1 Id FROM dbo.Categories WHERE Name = N'Tatlı & Pasta');
DECLARE @c5 INT = (SELECT TOP 1 Id FROM dbo.Categories WHERE Name = N'Kahvaltı & Tost');

INSERT INTO dbo.Products (CategoryId, Name, Price, Icon, IsActive, SendToKitchen) VALUES
(@c1, N'Espresso', 75.00, N'☕', 1, 1),
(@c1, N'Americano', 95.00, N'☕', 1, 1),
(@c1, N'Caffe Latte', 115.00, N'🥛', 1, 1),
(@c1, N'Cappuccino', 115.00, N'☕', 1, 1),
(@c1, N'Flat White', 120.00, N'☕', 1, 1),
(@c1, N'Türk Kahvesi', 80.00, N'🫖', 1, 1),
(@c1, N'Caramel Macchiato', 130.00, N'🍮', 1, 1),

(@c2, N'Iced Latte', 125.00, N'🧊', 1, 1),
(@c2, N'Iced Americano', 105.00, N'🧊', 1, 1),
(@c2, N'Cold Brew', 130.00, N'🥤', 1, 1),
(@c2, N'Caramel Frappe', 145.00, N'🧋', 1, 1),

(@c3, N'Demleme Çay', 35.00, N'🍵', 1, 1),
(@c3, N'Fincan Çay', 50.00, N'🍵', 1, 1),
(@c3, N'Matcha Latte', 140.00, N'🍃', 1, 1),
(@c3, N'Ihlamur & Bal', 85.00, N'🍯', 1, 1),

(@c4, N'San Sebastian Cheesecake', 185.00, N'🍰', 1, 1),
(@c4, N'Tiramisu', 175.00, N'🍮', 1, 1),
(@c4, N'Sıcak Brownie', 165.00, N'🍫', 1, 1),
(@c4, N'Havuçlu Tarçınlı Kek', 135.00, N'🧁', 1, 1),

(@c5, N'Tereyağlı Kruvasan', 110.00, N'🥐', 1, 1),
(@c5, N'Kaşarlı Bazlama Tost', 145.00, N'🥪', 1, 1),
(@c5, N'Avokadolu Ekşi Maya', 210.00, N'🥑', 1, 1),
(@c5, N'Serpme Mini Kahvaltı', 320.00, N'🍳', 1, 1);";
        await conn.ExecuteAsync(insertProducts);

        // Masalar (Salon, Bahçe, Teras)
        const string insertTables = @"
INSERT INTO dbo.DiningTables (Name, Zone, Capacity, Status) VALUES
(N'Masa 1', N'Salon', 2, 0),
(N'Masa 2', N'Salon', 4, 0),
(N'Masa 3', N'Salon', 4, 0),
(N'Masa 4', N'Salon', 6, 0),
(N'Masa 5', N'Salon', 2, 0),
(N'Masa 6', N'Salon', 4, 0),
(N'Bahçe 1', N'Bahçe', 4, 0),
(N'Bahçe 2', N'Bahçe', 4, 0),
(N'Bahçe 3', N'Bahçe', 6, 0),
(N'Teras 1', N'Teras', 2, 0),
(N'Teras 2', N'Teras', 4, 0),
(N'Teras 3', N'Teras', 4, 0);";
        await conn.ExecuteAsync(insertTables);

        // İlk açılışta ciro raporu ve mutfak ekranının canlı görünmesi için örnek bugünkü işlemler
        const string seedSampleActivity = @"
-- 1) Bugün kapanmış 2 örnek sipariş (Günlük Ciro ekranı için)
DECLARE @t1 INT = (SELECT TOP 1 Id FROM dbo.DiningTables WHERE Name = N'Masa 1');
DECLARE @t2 INT = (SELECT TOP 1 Id FROM dbo.DiningTables WHERE Name = N'Bahçe 1');
DECLARE @t3 INT = (SELECT TOP 1 Id FROM dbo.DiningTables WHERE Name = N'Masa 2');

DECLARE @pLatte INT = (SELECT TOP 1 Id FROM dbo.Products WHERE Name = N'Caffe Latte');
DECLARE @pSanSeb INT = (SELECT TOP 1 Id FROM dbo.Products WHERE Name = N'San Sebastian Cheesecake');
DECLARE @pKruvasan INT = (SELECT TOP 1 Id FROM dbo.Products WHERE Name = N'Tereyağlı Kruvasan');
DECLARE @pIcedLatte INT = (SELECT TOP 1 Id FROM dbo.Products WHERE Name = N'Iced Latte');
DECLARE @pTiramisu INT = (SELECT TOP 1 Id FROM dbo.Products WHERE Name = N'Tiramisu');

INSERT INTO dbo.Orders (TableId, Status, OpenedAt, ClosedAt, SubTotal, DiscountAmount, TotalAmount)
VALUES (@t1, 1, DATEADD(MINUTE, -95, GETDATE()), DATEADD(MINUTE, -50, GETDATE()), 415.00, 0, 415.00);
DECLARE @o1 INT = SCOPE_IDENTITY();

INSERT INTO dbo.OrderItems (OrderId, ProductId, Quantity, UnitPrice, KitchenStatus, CreatedAt, UpdatedAt) VALUES
(@o1, @pLatte, 2, 115.00, 3, DATEADD(MINUTE, -95, GETDATE()), DATEADD(MINUTE, -85, GETDATE())),
(@o1, @pSanSeb, 1, 185.00, 3, DATEADD(MINUTE, -95, GETDATE()), DATEADD(MINUTE, -85, GETDATE()));

INSERT INTO dbo.Payments (OrderId, Method, CashAmount, CardAmount, TotalPaid, PaidAt)
VALUES (@o1, 1, 0, 415.00, 415.00, DATEADD(MINUTE, -50, GETDATE()));

INSERT INTO dbo.Orders (TableId, Status, OpenedAt, ClosedAt, SubTotal, DiscountAmount, TotalAmount)
VALUES (@t2, 1, DATEADD(MINUTE, -70, GETDATE()), DATEADD(MINUTE, -25, GETDATE()), 360.00, 0, 360.00);
DECLARE @o2 INT = SCOPE_IDENTITY();

INSERT INTO dbo.OrderItems (OrderId, ProductId, Quantity, UnitPrice, KitchenStatus, CreatedAt, UpdatedAt) VALUES
(@o2, @pIcedLatte, 2, 125.00, 3, DATEADD(MINUTE, -70, GETDATE()), DATEADD(MINUTE, -60, GETDATE())),
(@o2, @pKruvasan, 1, 110.00, 3, DATEADD(MINUTE, -70, GETDATE()), DATEADD(MINUTE, -60, GETDATE()));

INSERT INTO dbo.Payments (OrderId, Method, CashAmount, CardAmount, TotalPaid, PaidAt)
VALUES (@o2, 0, 360.00, 0, 360.00, DATEADD(MINUTE, -25, GETDATE()));

-- 2) Şu an açık 1 örnek masa + mutfakta bekleyen sipariş (Masa & KDS demosu için)
INSERT INTO dbo.Orders (TableId, Status, OpenedAt, SubTotal, DiscountAmount, TotalAmount)
VALUES (@t3, 0, DATEADD(MINUTE, -8, GETDATE()), 290.00, 0, 290.00);
DECLARE @o3 INT = SCOPE_IDENTITY();

INSERT INTO dbo.OrderItems (OrderId, ProductId, Quantity, UnitPrice, Note, KitchenStatus, CreatedAt) VALUES
(@o3, @pLatte, 1, 115.00, N'Yulaf sütlü', 1, DATEADD(MINUTE, -8, GETDATE())),
(@o3, @pTiramisu, 1, 175.00, N'Çatal 2 adet', 0, DATEADD(MINUTE, -6, GETDATE()));

UPDATE dbo.DiningTables SET Status = 1 WHERE Id = @t3;";
        await conn.ExecuteAsync(seedSampleActivity);
    }
}
