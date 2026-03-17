USE PerfumeStore;
GO

UPDATE Perfumes 
SET StockQuantity = 50 
WHERE StockQuantity IS NULL OR StockQuantity = 0;
GO

USE [PerfumeStore]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

USE [PerfumeStore]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO


ALTER   PROCEDURE [dbo].[sp_AddOrder]
    @PerfumeId INT,
    @CustomerName NVARCHAR(100),
    @Quantity INT
AS
BEGIN
    DECLARE @CurrentPrice DECIMAL(18,2);
    
    SELECT @CurrentPrice = Price FROM Perfumes WHERE PerfumeId = @PerfumeId;

    INSERT INTO Orders (PerfumeId, CustomerName, Quantity, TotalPrice, OrderDate)
    VALUES (@PerfumeId, @CustomerName, @Quantity, @CurrentPrice * @Quantity, GETDATE());
END;


ALTER   TRIGGER [dbo].[trg_DecreaseStock]
ON [dbo].[Orders]
AFTER INSERT
AS
BEGIN
    UPDATE p
    SET p.StockQuantity = p.StockQuantity - i.Quantity
    FROM Perfumes p
    INNER JOIN inserted i ON p.PerfumeId = i.PerfumeId;
END;

USE PerfumeStore;
GO

INSERT INTO Categories (Name) 
VALUES (N'Чоловічі'), (N'Жіночі'), (N'Унісекс');
GO

INSERT INTO Brands (Name) 
VALUES (N'Chanel'), (N'Dior'), (N'Versace');
GO

INSERT INTO Perfumes (Name, BrandId, CategoryId, Price, Volume)
VALUES 
(N'Sauvage', 2, 1, 4500.00, 100),
(N'Chanel No. 5', 1, 2, 5200.00, 50),
(N'Eros', 3, 1, 3800.00, 100);
GO

SELECT p.Name, b.Name AS Brand, c.Name AS Category, p.Price 
FROM Perfumes p
JOIN Brands b ON p.BrandId = b.BrandId
JOIN Categories c ON p.CategoryId = c.CategoryId;

USE PerfumeStore;
GO

INSERT INTO AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
VALUES (NEWID(), N'Admin', N'ADMIN', NEWID());
GO

DECLARE @UserEmail NVARCHAR(256) = 'ipz231_soyu@student.ztu.edu.ua';

DECLARE @UserId NVARCHAR(450) = (SELECT Id FROM AspNetUsers WHERE NormalizedEmail = UPPER(@UserEmail));
DECLARE @RoleId NVARCHAR(450) = (SELECT Id FROM AspNetRoles WHERE Name = 'Admin');

INSERT INTO AspNetUserRoles (UserId, RoleId)
VALUES (@UserId, @RoleId);
GO

USE PerfumeStore;
GO

DECLARE @BrandId INT = (SELECT TOP 1 BrandId FROM Brands);
DECLARE @CategoryId INT = (SELECT TOP 1 CategoryId FROM Categories);

INSERT INTO Perfumes (Name, BrandId, CategoryId, Price, Volume, StockQuantity)
VALUES 
(N'Tom Ford Lost Cherry', @BrandId, @CategoryId, 12500.00, 50, 50),
(N'Baccarat Rouge 540', @BrandId, @CategoryId, 9800.00, 70, 30),
(N'Creed Aventus', @BrandId, @CategoryId, 11200.00, 100, 40),
(N'YSL Libre', @BrandId, @CategoryId, 4500.00, 90, 80),
(N'Chanel Bleu de Chanel', @BrandId, @CategoryId, 5200.00, 100, 60),
(N'Kilian Angels Share', @BrandId, @CategoryId, 8900.00, 50, 25);
GO

USE PerfumeStore;
GO

CREATE TRIGGER trg_CheckPositiveStock
ON Perfumes
AFTER UPDATE
AS
BEGIN
    IF EXISTS (SELECT 1 FROM inserted WHERE StockQuantity < 0)
    BEGIN
        RAISERROR ('Помилка: Кількість парфумів на складі не може бути від''ємною!', 16, 1);
        ROLLBACK TRANSACTION;
    END
END;
GO

CREATE TRIGGER trg_CheckValidPrice
ON Perfumes
AFTER INSERT, UPDATE
AS
BEGIN
    IF EXISTS (SELECT 1 FROM inserted WHERE Price <= 0)
    BEGIN
        RAISERROR ('Помилка: Ціна парфуму повинна бути більшою за нуль.', 16, 1);
        ROLLBACK TRANSACTION;
    END
END;
GO

CREATE TRIGGER trg_ValidateReviewRating
ON Reviews
AFTER INSERT, UPDATE
AS
BEGIN
    IF EXISTS (SELECT 1 FROM inserted WHERE Rating < 1 OR Rating > 5)
    BEGIN
        RAISERROR ('Помилка: Оцінка у відгуку повинна бути строго від 1 до 5 зірок.', 16, 1);
        ROLLBACK TRANSACTION;
    END
END;
GO

CREATE PROCEDURE sp_GetTopRatedPerfumes
AS
BEGIN
    SELECT TOP 5
        p.Name AS PerfumeName,
        AVG(CAST(r.Rating AS FLOAT)) AS AverageRating,
        COUNT(r.ReviewId) AS TotalReviews
    FROM Perfumes p
    INNER JOIN Reviews r ON p.PerfumeId = r.PerfumeId
    GROUP BY p.PerfumeId, p.Name
    ORDER BY AverageRating DESC, TotalReviews DESC;
END;
GO

CREATE PROCEDURE sp_UpdatePriceByBrand
    @BrandId INT,
    @Percentage DECIMAL(5,2)
AS
BEGIN
    UPDATE Perfumes
    SET Price = Price * @Percentage
    WHERE BrandId = @BrandId;
END;
GO

CREATE PROCEDURE sp_GetCustomerStats
    @CustomerEmail NVARCHAR(256)
AS
BEGIN
    SELECT 
        CustomerName,
        COUNT(OrderId) AS TotalOrdersMade,
        SUM(Quantity) AS TotalItemsBought,
        SUM(Quantity * p.Price) AS TotalMoneySpent
    FROM Orders o
    INNER JOIN Perfumes p ON o.PerfumeId = p.PerfumeId
    WHERE CustomerName = @CustomerEmail
    GROUP BY CustomerName;
END;
GO

CREATE PROCEDURE sp_RestockPerfume
    @PerfumeId INT,
    @AddedQuantity INT
AS
BEGIN
    UPDATE Perfumes
    SET StockQuantity = StockQuantity + @AddedQuantity
    WHERE PerfumeId = @PerfumeId;
END;
GO

CREATE PROCEDURE sp_GetRevenueByDateRange
    @StartDate DATETIME2,
    @EndDate DATETIME2
AS
BEGIN
    SELECT 
        COUNT(OrderId) AS TotalTransactions,
        SUM(Quantity) AS ProductsSold,
        SUM(Quantity * p.Price) AS TotalRevenue
    FROM Orders o
    INNER JOIN Perfumes p ON o.PerfumeId = p.PerfumeId
    WHERE OrderDate >= @StartDate AND OrderDate <= @EndDate;
END;
GO