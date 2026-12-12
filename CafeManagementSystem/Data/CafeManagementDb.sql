-- ============================================================================
-- CAFE MANAGEMENT SYSTEM (2 PHÂN HỆ: NHÂN VIÊN & CHỦ QUÁN)
-- File: Data/CafeManagementDb.sql
-- Mô tả: Script khởi tạo Cơ sở dữ liệu SQL Server (8 bảng chuẩn hóa + Seed Data)
-- Tương thích: SQL Server 2016+ / SSMS / Microsoft.Data.SqlClient
-- ============================================================================

IF DB_ID(N'CafeManagementDB') IS NULL
BEGIN
    CREATE DATABASE CafeManagementDB;
END;
GO

USE CafeManagementDB;
GO

-- ============================================================================
-- PHẦN 1: TẠO 8 BẢNG DỮ LIỆU CHUẨN HÓA
-- ============================================================================

-- 1. Bảng Tài khoản & Nhân sự (Account)
IF OBJECT_ID(N'dbo.Account', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Account (
        AccountId    INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Account PRIMARY KEY,
        Username     NVARCHAR(100)     NOT NULL CONSTRAINT UQ_Account_Username UNIQUE,
        Email        NVARCHAR(100)     NOT NULL CONSTRAINT UQ_Account_Email UNIQUE,
        PasswordHash NVARCHAR(256)     NOT NULL,
        DisplayName  NVARCHAR(100)     NOT NULL,
        Phone        NVARCHAR(20)      NULL,
        HourlyRate   DECIMAL(18,2)     NOT NULL CONSTRAINT DF_Account_HourlyRate DEFAULT (25000)
                                                CONSTRAINT CK_Account_HourlyRate CHECK (HourlyRate >= 0),
        Role         NVARCHAR(20)      NOT NULL CONSTRAINT CK_Account_Role CHECK (Role IN (N'Staff', N'Owner')),
        IsActive     BIT               NOT NULL CONSTRAINT DF_Account_IsActive DEFAULT (1),
        CreatedAt    DATETIME2         NOT NULL CONSTRAINT DF_Account_CreatedAt DEFAULT (SYSDATETIME())
    );
END;
GO

-- 2. Bảng Danh mục Thực đơn (Category)
IF OBJECT_ID(N'dbo.Category', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Category (
        CategoryId   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Category PRIMARY KEY,
        CategoryName NVARCHAR(100)     NOT NULL,
        Description  NVARCHAR(255)     NULL,
        IsDeleted    BIT               NOT NULL CONSTRAINT DF_Category_IsDeleted DEFAULT (0)
    );
END;
GO

-- 3. Bảng Sản phẩm / Món (Product)
IF OBJECT_ID(N'dbo.Product', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Product (
        ProductId   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Product PRIMARY KEY,
        CategoryId  INT               NOT NULL CONSTRAINT FK_Product_Category FOREIGN KEY REFERENCES dbo.Category(CategoryId),
        ProductName NVARCHAR(150)     NOT NULL,
        Price       DECIMAL(18,2)     NOT NULL CONSTRAINT CK_Product_Price CHECK (Price >= 0),
        CostPrice   DECIMAL(18,2)     NOT NULL CONSTRAINT DF_Product_CostPrice DEFAULT (0)
                                               CONSTRAINT CK_Product_CostPrice CHECK (CostPrice >= 0),
        IsAvailable BIT               NOT NULL CONSTRAINT DF_Product_IsAvailable DEFAULT (1),
        IsDeleted   BIT               NOT NULL CONSTRAINT DF_Product_IsDeleted DEFAULT (0)
    );
END;
GO

-- 4. Bảng Bàn cà phê (CoffeeTable)
IF OBJECT_ID(N'dbo.CoffeeTable', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CoffeeTable (
        CoffeeTableId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CoffeeTable PRIMARY KEY,
        TableName     NVARCHAR(50)      NOT NULL CONSTRAINT UQ_CoffeeTable_TableName UNIQUE,
        Status        NVARCHAR(20)      NOT NULL CONSTRAINT DF_CoffeeTable_Status DEFAULT (N'Available')
                                                 CONSTRAINT CK_CoffeeTable_Status CHECK (Status IN (N'Available', N'Occupied')),
        IsActive      BIT               NOT NULL CONSTRAINT DF_CoffeeTable_IsActive DEFAULT (1)
    );
END;
GO

-- 5. Bảng Đơn hàng / Hóa đơn (Orders)
IF OBJECT_ID(N'dbo.Orders', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Orders (
        OrderId        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Orders PRIMARY KEY,
        OrderCode      NVARCHAR(30)      NOT NULL CONSTRAINT UQ_Orders_OrderCode UNIQUE,
        CoffeeTableId  INT               NOT NULL CONSTRAINT FK_Orders_CoffeeTable FOREIGN KEY REFERENCES dbo.CoffeeTable(CoffeeTableId),
        AccountId      INT               NOT NULL CONSTRAINT FK_Orders_Account FOREIGN KEY REFERENCES dbo.Account(AccountId),
        CreatedAt      DATETIME2         NOT NULL CONSTRAINT DF_Orders_CreatedAt DEFAULT (SYSDATETIME()),
        PaidAt         DATETIME2         NULL,
        Status         NVARCHAR(20)      NOT NULL CONSTRAINT DF_Orders_Status DEFAULT (N'Pending')
                                                  CONSTRAINT CK_Orders_Status CHECK (Status IN (N'Pending', N'Completed', N'Cancelled')),
        SubTotal       DECIMAL(18,2)     NOT NULL CONSTRAINT DF_Orders_SubTotal DEFAULT (0)
                                                  CONSTRAINT CK_Orders_SubTotal CHECK (SubTotal >= 0),
        DiscountAmount DECIMAL(18,2)     NOT NULL CONSTRAINT DF_Orders_DiscountAmount DEFAULT (0)
                                                  CONSTRAINT CK_Orders_DiscountAmount CHECK (DiscountAmount >= 0),
        TotalAmount    DECIMAL(18,2)     NOT NULL CONSTRAINT DF_Orders_TotalAmount DEFAULT (0)
                                                  CONSTRAINT CK_Orders_TotalAmount CHECK (TotalAmount >= 0),
        CONSTRAINT CK_Orders_Discount CHECK (DiscountAmount <= SubTotal)
    );
END;
GO

-- 6. Bảng Chi tiết Đơn hàng (OrderDetail)
IF OBJECT_ID(N'dbo.OrderDetail', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OrderDetail (
        OrderDetailId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_OrderDetail PRIMARY KEY,
        OrderId       INT               NOT NULL CONSTRAINT FK_OrderDetail_Orders FOREIGN KEY REFERENCES dbo.Orders(OrderId),
        ProductId     INT               NOT NULL CONSTRAINT FK_OrderDetail_Product FOREIGN KEY REFERENCES dbo.Product(ProductId),
        Quantity      INT               NOT NULL CONSTRAINT CK_OrderDetail_Quantity CHECK (Quantity > 0),
        UnitPrice     DECIMAL(18,2)     NOT NULL CONSTRAINT CK_OrderDetail_UnitPrice CHECK (UnitPrice >= 0),
        UnitCost      DECIMAL(18,2)     NOT NULL CONSTRAINT DF_OrderDetail_UnitCost DEFAULT (0)
                                                 CONSTRAINT CK_OrderDetail_UnitCost CHECK (UnitCost >= 0),
        LineTotal     DECIMAL(18,2)     NOT NULL CONSTRAINT CK_OrderDetail_LineTotal CHECK (LineTotal >= 0)
    );
END;
GO

-- 7. Bảng Lịch phân ca làm việc (WorkShift)
IF OBJECT_ID(N'dbo.WorkShift', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WorkShift (
        WorkShiftId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_WorkShift PRIMARY KEY,
        AccountId   INT               NOT NULL CONSTRAINT FK_WorkShift_Account FOREIGN KEY REFERENCES dbo.Account(AccountId),
        ShiftName   NVARCHAR(50)      NOT NULL,
        ShiftDate   DATE              NOT NULL,
        StartTime   TIME              NOT NULL,
        EndTime     TIME              NOT NULL,
        Status      NVARCHAR(20)      NOT NULL CONSTRAINT DF_WorkShift_Status DEFAULT (N'Scheduled')
                                               CONSTRAINT CK_WorkShift_Status CHECK (Status IN (N'Scheduled', N'Completed', N'Absent')),
        CONSTRAINT CK_WorkShift_Time CHECK (EndTime > StartTime)
    );
END;
GO

-- 8. Bảng Chấm công thực tế (Attendance)
IF OBJECT_ID(N'dbo.Attendance', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Attendance (
        AttendanceId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Attendance PRIMARY KEY,
        AccountId    INT               NOT NULL CONSTRAINT FK_Attendance_Account FOREIGN KEY REFERENCES dbo.Account(AccountId),
        WorkShiftId  INT               NULL     CONSTRAINT FK_Attendance_WorkShift FOREIGN KEY REFERENCES dbo.WorkShift(WorkShiftId),
        CheckInTime  DATETIME2         NOT NULL CONSTRAINT DF_Attendance_CheckInTime DEFAULT (SYSDATETIME()),
        CheckOutTime DATETIME2         NULL,
        WorkHours    DECIMAL(5,2)      NOT NULL CONSTRAINT DF_Attendance_WorkHours DEFAULT (0),
        Note         NVARCHAR(255)     NULL
    );
END;
GO

-- 9. Ràng buộc & Index tối ưu truy vấn (chống Check-in trùng đồng thời + tăng tốc Dashboard/Phân ca)
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Attendance_OpenPerAccount' AND object_id = OBJECT_ID(N'dbo.Attendance'))
    CREATE UNIQUE NONCLUSTERED INDEX UX_Attendance_OpenPerAccount
    ON dbo.Attendance (AccountId)
    WHERE CheckOutTime IS NULL;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Orders_PaidAt' AND object_id = OBJECT_ID(N'dbo.Orders'))
    CREATE NONCLUSTERED INDEX IX_Orders_PaidAt
    ON dbo.Orders (Status, PaidAt) INCLUDE (TotalAmount);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Attendance_Account_CheckIn' AND object_id = OBJECT_ID(N'dbo.Attendance'))
    CREATE NONCLUSTERED INDEX IX_Attendance_Account_CheckIn
    ON dbo.Attendance (AccountId, CheckInTime DESC);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WorkShift_Account_Date' AND object_id = OBJECT_ID(N'dbo.WorkShift'))
    CREATE NONCLUSTERED INDEX IX_WorkShift_Account_Date
    ON dbo.WorkShift (AccountId, ShiftDate, StartTime);
GO

-- ============================================================================
-- PHẦN 2: DỮ LIỆU MẪU (SEED DATA) ĐỂ CHẠY THỬ NGAY
-- ============================================================================

-- 1. Tài khoản mẫu (Mật khẩu mặc định: 123456 -> SHA-256)
IF NOT EXISTS (SELECT 1 FROM dbo.Account WHERE Username = N'owner')
    INSERT INTO dbo.Account (Username, Email, PasswordHash, DisplayName, Phone, HourlyRate, Role, IsActive)
    VALUES (N'owner', N'owner@cafepos.vn', N'8d969eef6ecad3c29a3a629280e686cf0c3f5d5a86aff3ca12020c923adc6c92', N'Trần Chủ Quán', N'0901000001', 0, N'Owner', 1);

IF NOT EXISTS (SELECT 1 FROM dbo.Account WHERE Username = N'staff')
    INSERT INTO dbo.Account (Username, Email, PasswordHash, DisplayName, Phone, HourlyRate, Role, IsActive)
    VALUES (N'staff', N'staff@cafepos.vn', N'8d969eef6ecad3c29a3a629280e686cf0c3f5d5a86aff3ca12020c923adc6c92', N'Nguyễn Thu Ngân', N'0901000002', 28000, N'Staff', 1);

IF NOT EXISTS (SELECT 1 FROM dbo.Account WHERE Username = N'phache')
    INSERT INTO dbo.Account (Username, Email, PasswordHash, DisplayName, Phone, HourlyRate, Role, IsActive)
    VALUES (N'phache', N'phache@cafepos.vn', N'8d969eef6ecad3c29a3a629280e686cf0c3f5d5a86aff3ca12020c923adc6c92', N'Lê Pha Chế', N'0901000003', 30000, N'Staff', 1);

IF NOT EXISTS (SELECT 1 FROM dbo.Account WHERE Username = N'phucvu')
    INSERT INTO dbo.Account (Username, Email, PasswordHash, DisplayName, Phone, HourlyRate, Role, IsActive)
    VALUES (N'phucvu', N'phucvu@cafepos.vn', N'8d969eef6ecad3c29a3a629280e686cf0c3f5d5a86aff3ca12020c923adc6c92', N'Phạm Phục Vụ', N'0901000004', 25000, N'Staff', 1);
GO

-- 2. Danh mục thực đơn
IF NOT EXISTS (SELECT 1 FROM dbo.Category WHERE CategoryName = N'Cà phê')
    INSERT INTO dbo.Category (CategoryName, Description, IsDeleted)
    VALUES (N'Cà phê', N'Cà phê truyền thống và cà phê máy', 0);

IF NOT EXISTS (SELECT 1 FROM dbo.Category WHERE CategoryName = N'Trà & Trà sữa')
    INSERT INTO dbo.Category (CategoryName, Description, IsDeleted)
    VALUES (N'Trà & Trà sữa', N'Các loại trà trái cây và trà sữa', 0);

IF NOT EXISTS (SELECT 1 FROM dbo.Category WHERE CategoryName = N'Đá xay & Sinh tố')
    INSERT INTO dbo.Category (CategoryName, Description, IsDeleted)
    VALUES (N'Đá xay & Sinh tố', N'Thức uống đá xay mát lạnh và sinh tố', 0);

IF NOT EXISTS (SELECT 1 FROM dbo.Category WHERE CategoryName = N'Bánh ngọt')
    INSERT INTO dbo.Category (CategoryName, Description, IsDeleted)
    VALUES (N'Bánh ngọt', N'Bánh ngọt ăn kèm tại quán', 0);
GO

-- 3. Sản phẩm (có Price và CostPrice)
DECLARE @CatCafeId INT = (SELECT TOP 1 CategoryId FROM dbo.Category WHERE CategoryName = N'Cà phê');
DECLARE @CatTeaId  INT = (SELECT TOP 1 CategoryId FROM dbo.Category WHERE CategoryName = N'Trà & Trà sữa');
DECLARE @CatIceId  INT = (SELECT TOP 1 CategoryId FROM dbo.Category WHERE CategoryName = N'Đá xay & Sinh tố');
DECLARE @CatCakeId INT = (SELECT TOP 1 CategoryId FROM dbo.Category WHERE CategoryName = N'Bánh ngọt');

IF @CatCafeId IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.Product WHERE ProductName = N'Cà phê đen đá')
        INSERT INTO dbo.Product (CategoryId, ProductName, Price, CostPrice, IsAvailable, IsDeleted) VALUES (@CatCafeId, N'Cà phê đen đá', 25000, 9000, 1, 0);
    IF NOT EXISTS (SELECT 1 FROM dbo.Product WHERE ProductName = N'Cà phê sữa đá')
        INSERT INTO dbo.Product (CategoryId, ProductName, Price, CostPrice, IsAvailable, IsDeleted) VALUES (@CatCafeId, N'Cà phê sữa đá', 29000, 11000, 1, 0);
    IF NOT EXISTS (SELECT 1 FROM dbo.Product WHERE ProductName = N'Bạc xỉu')
        INSERT INTO dbo.Product (CategoryId, ProductName, Price, CostPrice, IsAvailable, IsDeleted) VALUES (@CatCafeId, N'Bạc xỉu', 32000, 13000, 1, 0);
    IF NOT EXISTS (SELECT 1 FROM dbo.Product WHERE ProductName = N'Espresso')
        INSERT INTO dbo.Product (CategoryId, ProductName, Price, CostPrice, IsAvailable, IsDeleted) VALUES (@CatCafeId, N'Espresso', 35000, 14000, 1, 0);
END;

IF @CatTeaId IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.Product WHERE ProductName = N'Trà đào cam sả')
        INSERT INTO dbo.Product (CategoryId, ProductName, Price, CostPrice, IsAvailable, IsDeleted) VALUES (@CatTeaId, N'Trà đào cam sả', 42000, 16000, 1, 0);
    IF NOT EXISTS (SELECT 1 FROM dbo.Product WHERE ProductName = N'Trà vải hoa hồng')
        INSERT INTO dbo.Product (CategoryId, ProductName, Price, CostPrice, IsAvailable, IsDeleted) VALUES (@CatTeaId, N'Trà vải hoa hồng', 40000, 15000, 1, 0);
    IF NOT EXISTS (SELECT 1 FROM dbo.Product WHERE ProductName = N'Trà sữa trân châu đường đen')
        INSERT INTO dbo.Product (CategoryId, ProductName, Price, CostPrice, IsAvailable, IsDeleted) VALUES (@CatTeaId, N'Trà sữa trân châu đường đen', 45000, 18000, 1, 0);
END;

IF @CatIceId IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.Product WHERE ProductName = N'Matcha đá xay')
        INSERT INTO dbo.Product (CategoryId, ProductName, Price, CostPrice, IsAvailable, IsDeleted) VALUES (@CatIceId, N'Matcha đá xay', 48000, 19000, 1, 0);
    IF NOT EXISTS (SELECT 1 FROM dbo.Product WHERE ProductName = N'Sinh tố xoài')
        INSERT INTO dbo.Product (CategoryId, ProductName, Price, CostPrice, IsAvailable, IsDeleted) VALUES (@CatIceId, N'Sinh tố xoài', 45000, 18000, 0, 0);
END;

IF @CatCakeId IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.Product WHERE ProductName = N'Bánh Tiramisu')
        INSERT INTO dbo.Product (CategoryId, ProductName, Price, CostPrice, IsAvailable, IsDeleted) VALUES (@CatCakeId, N'Bánh Tiramisu', 38000, 16000, 1, 0);
    IF NOT EXISTS (SELECT 1 FROM dbo.Product WHERE ProductName = N'Bánh Croissant')
        INSERT INTO dbo.Product (CategoryId, ProductName, Price, CostPrice, IsAvailable, IsDeleted) VALUES (@CatCakeId, N'Bánh Croissant', 30000, 12000, 1, 0);
END;
GO

-- 4. Bàn cà phê (12 bàn)
IF NOT EXISTS (SELECT 1 FROM dbo.CoffeeTable WHERE TableName = N'Bàn 01') INSERT INTO dbo.CoffeeTable (TableName, Status, IsActive) VALUES (N'Bàn 01', N'Available', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.CoffeeTable WHERE TableName = N'Bàn 02') INSERT INTO dbo.CoffeeTable (TableName, Status, IsActive) VALUES (N'Bàn 02', N'Available', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.CoffeeTable WHERE TableName = N'Bàn 03') INSERT INTO dbo.CoffeeTable (TableName, Status, IsActive) VALUES (N'Bàn 03', N'Available', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.CoffeeTable WHERE TableName = N'Bàn 04') INSERT INTO dbo.CoffeeTable (TableName, Status, IsActive) VALUES (N'Bàn 04', N'Available', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.CoffeeTable WHERE TableName = N'Bàn 05') INSERT INTO dbo.CoffeeTable (TableName, Status, IsActive) VALUES (N'Bàn 05', N'Available', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.CoffeeTable WHERE TableName = N'Bàn 06') INSERT INTO dbo.CoffeeTable (TableName, Status, IsActive) VALUES (N'Bàn 06', N'Available', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.CoffeeTable WHERE TableName = N'Bàn 07') INSERT INTO dbo.CoffeeTable (TableName, Status, IsActive) VALUES (N'Bàn 07', N'Available', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.CoffeeTable WHERE TableName = N'Bàn 08') INSERT INTO dbo.CoffeeTable (TableName, Status, IsActive) VALUES (N'Bàn 08', N'Available', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.CoffeeTable WHERE TableName = N'Bàn 09') INSERT INTO dbo.CoffeeTable (TableName, Status, IsActive) VALUES (N'Bàn 09', N'Available', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.CoffeeTable WHERE TableName = N'Bàn 10') INSERT INTO dbo.CoffeeTable (TableName, Status, IsActive) VALUES (N'Bàn 10', N'Available', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.CoffeeTable WHERE TableName = N'Bàn 11') INSERT INTO dbo.CoffeeTable (TableName, Status, IsActive) VALUES (N'Bàn 11', N'Available', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.CoffeeTable WHERE TableName = N'Bàn 12') INSERT INTO dbo.CoffeeTable (TableName, Status, IsActive) VALUES (N'Bàn 12', N'Available', 1);
GO

-- 5. Đơn hàng & Chi tiết đơn hàng mẫu (Completed, Pending, Cancelled)
IF NOT EXISTS (SELECT 1 FROM dbo.Orders)
BEGIN
    DECLARE @StaffId   INT = (SELECT TOP 1 AccountId FROM dbo.Account WHERE Username = N'staff');
    DECLARE @PhaCheId  INT = (SELECT TOP 1 AccountId FROM dbo.Account WHERE Username = N'phache');
    DECLARE @Table1Id  INT = (SELECT TOP 1 CoffeeTableId FROM dbo.CoffeeTable WHERE TableName = N'Bàn 01');
    DECLARE @Table2Id  INT = (SELECT TOP 1 CoffeeTableId FROM dbo.CoffeeTable WHERE TableName = N'Bàn 02');
    DECLARE @Table3Id  INT = (SELECT TOP 1 CoffeeTableId FROM dbo.CoffeeTable WHERE TableName = N'Bàn 03');
    DECLARE @Table4Id  INT = (SELECT TOP 1 CoffeeTableId FROM dbo.CoffeeTable WHERE TableName = N'Bàn 04');
    DECLARE @Table5Id  INT = (SELECT TOP 1 CoffeeTableId FROM dbo.CoffeeTable WHERE TableName = N'Bàn 05');

    DECLARE @ProdDenDaId    INT = (SELECT TOP 1 ProductId FROM dbo.Product WHERE ProductName = N'Cà phê đen đá');
    DECLARE @ProdSuaDaId    INT = (SELECT TOP 1 ProductId FROM dbo.Product WHERE ProductName = N'Cà phê sữa đá');
    DECLARE @ProdBacXiuId   INT = (SELECT TOP 1 ProductId FROM dbo.Product WHERE ProductName = N'Bạc xỉu');
    DECLARE @ProdTraDaoId   INT = (SELECT TOP 1 ProductId FROM dbo.Product WHERE ProductName = N'Trà đào cam sả');
    DECLARE @ProdTraSuaId   INT = (SELECT TOP 1 ProductId FROM dbo.Product WHERE ProductName = N'Trà sữa trân châu đường đen');
    DECLARE @ProdTiramisuId INT = (SELECT TOP 1 ProductId FROM dbo.Product WHERE ProductName = N'Bánh Tiramisu');
    DECLARE @ProdCroissId   INT = (SELECT TOP 1 ProductId FROM dbo.Product WHERE ProductName = N'Bánh Croissant');

    -- Đơn 1: Đã thanh toán hôm qua
    INSERT INTO dbo.Orders (OrderCode, CoffeeTableId, AccountId, CreatedAt, PaidAt, Status, SubTotal, DiscountAmount, TotalAmount)
    VALUES (N'ORD-SAMPLE-001', @Table1Id, @StaffId, DATEADD(DAY, -1, SYSDATETIME()), DATEADD(DAY, -1, SYSDATETIME()), N'Completed', 96000, 6000, 90000);
    DECLARE @Order1Id INT = SCOPE_IDENTITY();

    INSERT INTO dbo.OrderDetail (OrderId, ProductId, Quantity, UnitPrice, UnitCost, LineTotal)
    VALUES
        (@Order1Id, @ProdSuaDaId,    2, 29000, 11000, 58000),
        (@Order1Id, @ProdTiramisuId, 1, 38000, 16000, 38000);

    -- Đơn 2: Đã thanh toán hôm nay
    INSERT INTO dbo.Orders (OrderCode, CoffeeTableId, AccountId, CreatedAt, PaidAt, Status, SubTotal, DiscountAmount, TotalAmount)
    VALUES (N'ORD-SAMPLE-002', @Table3Id, @StaffId, DATEADD(HOUR, -2, SYSDATETIME()), DATEADD(HOUR, -1, SYSDATETIME()), N'Completed', 84000, 0, 84000);
    DECLARE @Order2Id INT = SCOPE_IDENTITY();

    INSERT INTO dbo.OrderDetail (OrderId, ProductId, Quantity, UnitPrice, UnitCost, LineTotal)
    VALUES
        (@Order2Id, @ProdTraDaoId, 2, 42000, 16000, 84000);

    -- Đơn 3: Đang phục vụ tại Bàn 02 (Occupied)
    INSERT INTO dbo.Orders (OrderCode, CoffeeTableId, AccountId, CreatedAt, PaidAt, Status, SubTotal, DiscountAmount, TotalAmount)
    VALUES (N'ORD-SAMPLE-003', @Table2Id, @StaffId, DATEADD(MINUTE, -20, SYSDATETIME()), NULL, N'Pending', 62000, 0, 62000);
    DECLARE @Order3Id INT = SCOPE_IDENTITY();

    INSERT INTO dbo.OrderDetail (OrderId, ProductId, Quantity, UnitPrice, UnitCost, LineTotal)
    VALUES
        (@Order3Id, @ProdBacXiuId, 1, 32000, 13000, 32000),
        (@Order3Id, @ProdCroissId, 1, 30000, 12000, 30000);

    UPDATE dbo.CoffeeTable SET Status = N'Occupied' WHERE CoffeeTableId = @Table2Id;

    -- Đơn 4: Đang phục vụ tại Bàn 05 (Occupied)
    INSERT INTO dbo.Orders (OrderCode, CoffeeTableId, AccountId, CreatedAt, PaidAt, Status, SubTotal, DiscountAmount, TotalAmount)
    VALUES (N'ORD-SAMPLE-004', @Table5Id, @PhaCheId, DATEADD(MINUTE, -10, SYSDATETIME()), NULL, N'Pending', 90000, 10000, 80000);
    DECLARE @Order4Id INT = SCOPE_IDENTITY();

    INSERT INTO dbo.OrderDetail (OrderId, ProductId, Quantity, UnitPrice, UnitCost, LineTotal)
    VALUES
        (@Order4Id, @ProdTraSuaId, 2, 45000, 18000, 90000);

    UPDATE dbo.CoffeeTable SET Status = N'Occupied' WHERE CoffeeTableId = @Table5Id;

    -- Đơn 5: Đã hủy trước khi thanh toán
    INSERT INTO dbo.Orders (OrderCode, CoffeeTableId, AccountId, CreatedAt, PaidAt, Status, SubTotal, DiscountAmount, TotalAmount)
    VALUES (N'ORD-SAMPLE-005', @Table4Id, @StaffId, DATEADD(HOUR, -3, SYSDATETIME()), NULL, N'Cancelled', 25000, 0, 25000);
    DECLARE @Order5Id INT = SCOPE_IDENTITY();

    INSERT INTO dbo.OrderDetail (OrderId, ProductId, Quantity, UnitPrice, UnitCost, LineTotal)
    VALUES
        (@Order5Id, @ProdDenDaId, 1, 25000, 9000, 25000);
END;
GO

-- 6. Lịch phân ca & Chấm công mẫu (WorkShift & Attendance)
IF NOT EXISTS (SELECT 1 FROM dbo.WorkShift)
BEGIN
    DECLARE @Today     DATE = CAST(GETDATE() AS DATE);
    DECLARE @Yesterday DATE = DATEADD(DAY, -1, @Today);

    DECLARE @AccStaffId  INT = (SELECT TOP 1 AccountId FROM dbo.Account WHERE Username = N'staff');
    DECLARE @AccPhaCheId INT = (SELECT TOP 1 AccountId FROM dbo.Account WHERE Username = N'phache');
    DECLARE @AccPhucVuId INT = (SELECT TOP 1 AccountId FROM dbo.Account WHERE Username = N'phucvu');

    -- Ca hôm qua (đã hoàn thành)
    INSERT INTO dbo.WorkShift (AccountId, ShiftName, ShiftDate, StartTime, EndTime, Status)
    VALUES (@AccStaffId, N'Ca Sáng', @Yesterday, '07:00:00', '15:00:00', N'Completed');
    DECLARE @YesterdayShiftId INT = SCOPE_IDENTITY();

    -- Ca hôm nay (để test WorkShiftDao.GetTodayShiftByAccount và AttendanceDao.CheckIn)
    INSERT INTO dbo.WorkShift (AccountId, ShiftName, ShiftDate, StartTime, EndTime, Status)
    VALUES
        (@AccStaffId,  N'Ca Sáng',  @Today, '07:00:00', '15:00:00', N'Scheduled'),
        (@AccPhaCheId, N'Ca Chiều', @Today, '15:00:00', '23:00:00', N'Scheduled'),
        (@AccPhucVuId, N'Ca Tối',   @Today, '18:00:00', '23:00:00', N'Scheduled');

    -- Lịch sử chấm công hôm qua
    IF NOT EXISTS (SELECT 1 FROM dbo.Attendance)
    BEGIN
        INSERT INTO dbo.Attendance (AccountId, WorkShiftId, CheckInTime, CheckOutTime, WorkHours, Note)
        VALUES (
            @AccStaffId,
            @YesterdayShiftId,
            DATEADD(HOUR, 7,  CAST(@Yesterday AS DATETIME2)),
            DATEADD(HOUR, 15, CAST(@Yesterday AS DATETIME2)),
            8.00,
            N'Hoàn thành đúng giờ ca sáng'
        );
    END;
END;
GO