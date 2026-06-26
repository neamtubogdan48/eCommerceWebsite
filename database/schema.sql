CREATE TABLE dbo.[Users] (
    Id INT IDENTITY(1,1) NOT NULL
        CONSTRAINT PK_Users PRIMARY KEY,
    FirstName NVARCHAR(100) NOT NULL,
    LastName NVARCHAR(100) NOT NULL,
    Email NVARCHAR(255) NOT NULL,
    PasswordHash NVARCHAR(255) NOT NULL,
    PhoneNumber NVARCHAR(20) NOT NULL,
    Role NVARCHAR(50) NOT NULL
        CONSTRAINT DF_Users_Role DEFAULT ('Client'),
    CONSTRAINT UQ_Users_Email UNIQUE (Email)
);
GO

CREATE TABLE dbo.[Products] (
    Id INT IDENTITY(1,1) NOT NULL
        CONSTRAINT PK_Products PRIMARY KEY,
    SerialNumber NVARCHAR(100) NOT NULL,
    Name NVARCHAR(200) NOT NULL,
    Brand NVARCHAR(100) NOT NULL,
    Category NVARCHAR(100) NOT NULL,
    Description NVARCHAR(4000) NOT NULL,
    Price DECIMAL(18,2) NOT NULL,
    DiscountPercentage INT NOT NULL
        CONSTRAINT DF_Products_DiscountPercentage DEFAULT (0),
    StockQuantity INT NOT NULL,
    ImagePath NVARCHAR(500) NOT NULL,
    IsActive BIT NOT NULL
        CONSTRAINT DF_Products_IsActive DEFAULT (1),
    CONSTRAINT UQ_Products_SerialNumber UNIQUE (SerialNumber),
    CONSTRAINT CK_Products_Price_NonNegative CHECK (Price >= 0),
    CONSTRAINT CK_Products_DiscountPercentage_Range CHECK (DiscountPercentage BETWEEN 0 AND 100),
    CONSTRAINT CK_Products_StockQuantity_NonNegative CHECK (StockQuantity >= 0)
);
GO

CREATE TABLE dbo.[DiscountCodes] (
    Id INT IDENTITY(1,1) NOT NULL
        CONSTRAINT PK_DiscountCodes PRIMARY KEY,
    Code NVARCHAR(50) NOT NULL,
    DiscountPercentage INT NOT NULL,
    ExpiryDate DATETIME NULL,
    IsActive BIT NOT NULL
        CONSTRAINT DF_DiscountCodes_IsActive DEFAULT (1),
    CanCumulate BIT NOT NULL
        CONSTRAINT DF_DiscountCodes_CanCumulate DEFAULT (1),
    CONSTRAINT UQ_DiscountCodes_Code UNIQUE (Code)
);
GO

CREATE TABLE dbo.[Orders] (
    Id INT IDENTITY(1,1) NOT NULL
        CONSTRAINT PK_Orders PRIMARY KEY,
    UserId INT NOT NULL,
    OrderDate DATETIME NOT NULL,
    TotalAmount DECIMAL(18,2) NOT NULL,
    ShippingCost DECIMAL(18,2) NOT NULL
        CONSTRAINT DF_Orders_ShippingCost DEFAULT (0),
    ShippingAddress NVARCHAR(500) NOT NULL,
    PaymentMethod NVARCHAR(50) NOT NULL
        CONSTRAINT DF_Orders_PaymentMethod DEFAULT ('Ramburs'),
    CustomerName NVARCHAR(200) NOT NULL,
    CustomerPhone NVARCHAR(20) NOT NULL,
    PromoCodeApplied NVARCHAR(50) NULL,
    CONSTRAINT FK_Orders_Users_UserId FOREIGN KEY (UserId)
        REFERENCES dbo.[Users](Id),
    CONSTRAINT CK_Orders_TotalAmount_NonNegative CHECK (TotalAmount >= 0),
    CONSTRAINT CK_Orders_ShippingCost_NonNegative CHECK (ShippingCost >= 0)
);
GO

CREATE TABLE dbo.[OrderItems] (
    Id INT IDENTITY(1,1) NOT NULL
        CONSTRAINT PK_OrderItems PRIMARY KEY,
    OrderId INT NOT NULL,
    ProductId INT NOT NULL,
    Quantity INT NOT NULL,
    UnitPriceAtPurchase DECIMAL(18,2) NOT NULL,
    CONSTRAINT FK_OrderItems_Orders_OrderId FOREIGN KEY (OrderId)
        REFERENCES dbo.[Orders](Id),
    CONSTRAINT FK_OrderItems_Products_ProductId FOREIGN KEY (ProductId)
        REFERENCES dbo.[Products](Id),
    CONSTRAINT CK_OrderItems_Quantity_Positive CHECK (Quantity > 0),
    CONSTRAINT CK_OrderItems_UnitPriceAtPurchase_NonNegative CHECK (UnitPriceAtPurchase >= 0)
);
GO

CREATE TABLE dbo.[CartItems] (
    Id INT IDENTITY(1,1) NOT NULL
        CONSTRAINT PK_CartItems PRIMARY KEY,
    UserId INT NOT NULL,
    ProductId INT NOT NULL,
    Quantity INT NOT NULL,
    CONSTRAINT FK_CartItems_Users_UserId FOREIGN KEY (UserId)
        REFERENCES dbo.[Users](Id),
    CONSTRAINT FK_CartItems_Products_ProductId FOREIGN KEY (ProductId)
        REFERENCES dbo.[Products](Id),
    CONSTRAINT CK_CartItems_Quantity_Positive CHECK (Quantity > 0)
);
GO

CREATE TABLE dbo.[ProductSubscriptions] (
    Id INT IDENTITY(1,1) NOT NULL
        CONSTRAINT PK_ProductSubscriptions PRIMARY KEY,
    UserId INT NOT NULL,
    ProductId INT NOT NULL,
    CONSTRAINT UQ_ProductSubscriptions_User_Product UNIQUE (UserId, ProductId),
    CONSTRAINT FK_ProductSubscriptions_Users_UserId FOREIGN KEY (UserId)
        REFERENCES dbo.[Users](Id),
    CONSTRAINT FK_ProductSubscriptions_Products_ProductId FOREIGN KEY (ProductId)
        REFERENCES dbo.[Products](Id)
);
GO

CREATE TABLE dbo.[Notifications] (
    Id INT IDENTITY(1,1) NOT NULL
        CONSTRAINT PK_Notifications PRIMARY KEY,
    UserId INT NOT NULL,
    Message NVARCHAR(500) NOT NULL,
    IsRead BIT NOT NULL
        CONSTRAINT DF_Notifications_IsRead DEFAULT (0),
    CreatedAt DATETIME2 NOT NULL
        CONSTRAINT DF_Notifications_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_Notifications_Users_UserId FOREIGN KEY (UserId)
        REFERENCES dbo.[Users](Id)
);
GO

CREATE INDEX IX_CartItems_UserId ON dbo.[CartItems](UserId);
GO

CREATE INDEX IX_ProductSubscriptions_UserId ON dbo.[ProductSubscriptions](UserId);
GO

CREATE INDEX IX_ProductSubscriptions_ProductId ON dbo.[ProductSubscriptions](ProductId);
GO

CREATE INDEX IX_Notifications_UserId_CreatedAt ON dbo.[Notifications](UserId, CreatedAt DESC);
GO

CREATE INDEX IX_Orders_UserId ON dbo.[Orders](UserId);
GO

CREATE INDEX IX_OrderItems_OrderId ON dbo.[OrderItems](OrderId);
GO

CREATE INDEX IX_Products_IsActive ON dbo.[Products](IsActive);
GO
