CREATE TABLE dbo.Tenants (
    TenantId int NOT NULL,
    Slug varchar(48) NOT NULL,
    DisplayName nvarchar(100) NOT NULL,
    CONSTRAINT PK_Tenants PRIMARY KEY (TenantId),
    CONSTRAINT UQ_Tenants_Slug UNIQUE (Slug)
);

CREATE TABLE dbo.Users (
    TenantId int NOT NULL,
    UserId int NOT NULL,
    Email nvarchar(254) NOT NULL,
    DisplayName nvarchar(100) NOT NULL,
    CONSTRAINT PK_Users PRIMARY KEY (TenantId, UserId),
    CONSTRAINT FK_Users_Tenants FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (TenantId),
    CONSTRAINT UQ_Users_Email UNIQUE (TenantId, Email)
);

CREATE TABLE dbo.Roles (
    TenantId int NOT NULL,
    RoleId int NOT NULL,
    Name nvarchar(50) NOT NULL,
    CONSTRAINT PK_Roles PRIMARY KEY (TenantId, RoleId),
    CONSTRAINT FK_Roles_Tenants FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (TenantId),
    CONSTRAINT UQ_Roles_Name UNIQUE (TenantId, Name)
);

CREATE TABLE dbo.UserRoles (
    TenantId int NOT NULL,
    UserId int NOT NULL,
    RoleId int NOT NULL,
    CONSTRAINT PK_UserRoles PRIMARY KEY (TenantId, UserId, RoleId),
    CONSTRAINT FK_UserRoles_Users FOREIGN KEY (TenantId, UserId) REFERENCES dbo.Users (TenantId, UserId),
    CONSTRAINT FK_UserRoles_Roles FOREIGN KEY (TenantId, RoleId) REFERENCES dbo.Roles (TenantId, RoleId)
);

CREATE TABLE dbo.Customers (
    TenantId int NOT NULL,
    CustomerId int NOT NULL,
    Name nvarchar(100) NOT NULL,
    Email nvarchar(254) NULL,
    JoinedAt datetime2(0) NOT NULL,
    CONSTRAINT PK_Customers PRIMARY KEY (TenantId, CustomerId),
    CONSTRAINT FK_Customers_Tenants FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (TenantId)
);

CREATE TABLE dbo.Suppliers (
    TenantId int NOT NULL,
    SupplierId int NOT NULL,
    Name nvarchar(100) NOT NULL,
    CONSTRAINT PK_Suppliers PRIMARY KEY (TenantId, SupplierId),
    CONSTRAINT FK_Suppliers_Tenants FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (TenantId)
);

CREATE TABLE dbo.Categories (
    TenantId int NOT NULL,
    CategoryId int NOT NULL,
    ParentCategoryId int NULL,
    Name nvarchar(80) NOT NULL,
    CONSTRAINT PK_Categories PRIMARY KEY (TenantId, CategoryId),
    CONSTRAINT FK_Categories_Tenants FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (TenantId),
    CONSTRAINT FK_Categories_Categories FOREIGN KEY (TenantId, ParentCategoryId) REFERENCES dbo.Categories (TenantId, CategoryId),
    CONSTRAINT CK_Categories CHECK (ParentCategoryId <> CategoryId)
);

CREATE TABLE dbo.Products (
    TenantId int NOT NULL,
    ProductId int NOT NULL,
    CategoryId int NOT NULL,
    SupplierId int NOT NULL,
    Name nvarchar(120) NOT NULL,
    IsActive bit NOT NULL,
    CONSTRAINT PK_Products PRIMARY KEY (TenantId, ProductId),
    CONSTRAINT FK_Products_Categories FOREIGN KEY (TenantId, CategoryId) REFERENCES dbo.Categories (TenantId, CategoryId),
    CONSTRAINT FK_Products_Suppliers FOREIGN KEY (TenantId, SupplierId) REFERENCES dbo.Suppliers (TenantId, SupplierId)
);

CREATE TABLE dbo.ProductVariants (
    TenantId int NOT NULL,
    VariantId int NOT NULL,
    ProductId int NOT NULL,
    Sku varchar(40) NOT NULL,
    OptionName nvarchar(60) NOT NULL,
    ListPrice decimal(12,2) NOT NULL,
    CONSTRAINT PK_ProductVariants PRIMARY KEY (TenantId, VariantId),
    CONSTRAINT FK_ProductVariants_Products FOREIGN KEY (TenantId, ProductId) REFERENCES dbo.Products (TenantId, ProductId),
    CONSTRAINT UQ_ProductVariants_Sku UNIQUE (TenantId, Sku),
    CONSTRAINT CK_ProductVariants CHECK (ListPrice >= 0)
);

CREATE TABLE dbo.Warehouses (
    TenantId int NOT NULL,
    WarehouseId int NOT NULL,
    Name nvarchar(80) NOT NULL,
    CONSTRAINT PK_Warehouses PRIMARY KEY (TenantId, WarehouseId),
    CONSTRAINT FK_Warehouses_Tenants FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (TenantId)
);

CREATE TABLE dbo.Inventory (
    TenantId int NOT NULL,
    WarehouseId int NOT NULL,
    VariantId int NOT NULL,
    OnHand int NOT NULL,
    ReorderPoint int NOT NULL,
    CONSTRAINT PK_Inventory PRIMARY KEY (TenantId, WarehouseId, VariantId),
    CONSTRAINT FK_Inventory_Warehouses FOREIGN KEY (TenantId, WarehouseId) REFERENCES dbo.Warehouses (TenantId, WarehouseId),
    CONSTRAINT FK_Inventory_ProductVariants FOREIGN KEY (TenantId, VariantId) REFERENCES dbo.ProductVariants (TenantId, VariantId),
    CONSTRAINT CK_Inventory CHECK (OnHand >= 0 AND ReorderPoint >= 0)
);

CREATE TABLE dbo.Discounts (
    TenantId int NOT NULL,
    DiscountId int NOT NULL,
    Code varchar(32) NOT NULL,
    PercentOff decimal(5,2) NOT NULL,
    CONSTRAINT PK_Discounts PRIMARY KEY (TenantId, DiscountId),
    CONSTRAINT FK_Discounts_Tenants FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (TenantId),
    CONSTRAINT UQ_Discounts_Code UNIQUE (TenantId, Code),
    CONSTRAINT CK_Discounts CHECK (PercentOff > 0 AND PercentOff <= 100)
);

CREATE TABLE dbo.Orders (
    TenantId int NOT NULL,
    OrderId int NOT NULL,
    CustomerId int NOT NULL,
    DiscountId int NULL,
    OrderedAt datetime2(0) NOT NULL,
    Status varchar(16) NOT NULL,
    CONSTRAINT PK_Orders PRIMARY KEY (TenantId, OrderId),
    CONSTRAINT FK_Orders_Customers FOREIGN KEY (TenantId, CustomerId) REFERENCES dbo.Customers (TenantId, CustomerId),
    CONSTRAINT FK_Orders_Discounts FOREIGN KEY (TenantId, DiscountId) REFERENCES dbo.Discounts (TenantId, DiscountId),
    CONSTRAINT CK_Orders CHECK (Status IN ('Pending', 'Fulfilled', 'Cancelled'))
);

CREATE TABLE dbo.OrderItems (
    TenantId int NOT NULL,
    OrderId int NOT NULL,
    LineNumber int NOT NULL,
    VariantId int NOT NULL,
    Quantity int NOT NULL,
    UnitPrice decimal(12,2) NOT NULL,
    DiscountAmount decimal(12,2) NOT NULL,
    LineNet AS (Quantity * UnitPrice - DiscountAmount) PERSISTED,
    CONSTRAINT PK_OrderItems PRIMARY KEY (TenantId, OrderId, LineNumber),
    CONSTRAINT FK_OrderItems_Orders FOREIGN KEY (TenantId, OrderId) REFERENCES dbo.Orders (TenantId, OrderId),
    CONSTRAINT FK_OrderItems_ProductVariants FOREIGN KEY (TenantId, VariantId) REFERENCES dbo.ProductVariants (TenantId, VariantId),
    CONSTRAINT CK_OrderItems CHECK (Quantity > 0 AND UnitPrice >= 0 AND DiscountAmount BETWEEN 0 AND Quantity * UnitPrice)
);

CREATE TABLE dbo.Payments (
    TenantId int NOT NULL,
    PaymentId int NOT NULL,
    OrderId int NOT NULL,
    Amount decimal(12,2) NOT NULL,
    CapturedAt datetime2(0) NOT NULL,
    CONSTRAINT PK_Payments PRIMARY KEY (TenantId, PaymentId),
    CONSTRAINT FK_Payments_Orders FOREIGN KEY (TenantId, OrderId) REFERENCES dbo.Orders (TenantId, OrderId),
    CONSTRAINT CK_Payments CHECK (Amount > 0)
);

CREATE TABLE dbo.Refunds (
    TenantId int NOT NULL,
    RefundId int NOT NULL,
    PaymentId int NOT NULL,
    Amount decimal(12,2) NOT NULL,
    RefundedAt datetime2(0) NOT NULL,
    CONSTRAINT PK_Refunds PRIMARY KEY (TenantId, RefundId),
    CONSTRAINT FK_Refunds_Payments FOREIGN KEY (TenantId, PaymentId) REFERENCES dbo.Payments (TenantId, PaymentId),
    CONSTRAINT CK_Refunds CHECK (Amount > 0)
);

CREATE TABLE dbo.Shipments (
    TenantId int NOT NULL,
    OrderId int NOT NULL,
    ShippedAt datetime2(0) NOT NULL,
    DeliveredAt datetime2(0) NULL,
    CONSTRAINT PK_Shipments PRIMARY KEY (TenantId, OrderId),
    CONSTRAINT FK_Shipments_Orders FOREIGN KEY (TenantId, OrderId) REFERENCES dbo.Orders (TenantId, OrderId),
    CONSTRAINT CK_Shipments CHECK (DeliveredAt >= ShippedAt)
);

CREATE TABLE dbo.Returns (
    TenantId int NOT NULL,
    ReturnId int NOT NULL,
    OrderId int NOT NULL,
    LineNumber int NOT NULL,
    Quantity int NOT NULL,
    RequestedAt datetime2(0) NOT NULL,
    Reason nvarchar(160) NULL,
    CONSTRAINT PK_Returns PRIMARY KEY (TenantId, ReturnId),
    CONSTRAINT FK_Returns_OrderItems FOREIGN KEY (TenantId, OrderId, LineNumber) REFERENCES dbo.OrderItems (TenantId, OrderId, LineNumber),
    CONSTRAINT CK_Returns CHECK (Quantity > 0)
);

CREATE INDEX IX_Orders_Tenant_Date ON dbo.Orders (TenantId, OrderedAt) INCLUDE (CustomerId, Status);
CREATE INDEX IX_OrderItems_Tenant_Variant ON dbo.OrderItems (TenantId, VariantId) INCLUDE (LineNet);
CREATE INDEX IX_Payments_Tenant_Date ON dbo.Payments (TenantId, CapturedAt) INCLUDE (Amount);
CREATE INDEX IX_Refunds_Tenant_Date ON dbo.Refunds (TenantId, RefundedAt) INCLUDE (Amount);
