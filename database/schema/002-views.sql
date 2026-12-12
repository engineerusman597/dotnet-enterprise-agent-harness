EXEC(N'CREATE VIEW dbo.CategorySales AS
    SELECT o.TenantId, DATEFROMPARTS(YEAR(o.OrderedAt), MONTH(o.OrderedAt), 1) AS SalesMonth,
           c.CategoryId, c.Name AS CategoryName, SUM(i.LineNet) AS NetLineSales
    FROM dbo.Orders o
    JOIN dbo.OrderItems i ON i.TenantId = o.TenantId AND i.OrderId = o.OrderId
    JOIN dbo.ProductVariants v ON v.TenantId = i.TenantId AND v.VariantId = i.VariantId
    JOIN dbo.Products p ON p.TenantId = v.TenantId AND p.ProductId = v.ProductId
    JOIN dbo.Categories c ON c.TenantId = p.TenantId AND c.CategoryId = p.CategoryId
    WHERE o.Status = ''Fulfilled''
    GROUP BY o.TenantId, YEAR(o.OrderedAt), MONTH(o.OrderedAt), c.CategoryId, c.Name');

EXEC(N'CREATE VIEW dbo.LowStock AS
    SELECT i.TenantId, i.WarehouseId, v.Sku, i.OnHand, i.ReorderPoint
    FROM dbo.Inventory i
    JOIN dbo.ProductVariants v ON v.TenantId = i.TenantId AND v.VariantId = i.VariantId
    WHERE i.OnHand <= i.ReorderPoint');

EXEC(N'CREATE VIEW dbo.MonthlyCashflow AS
    WITH movements AS (
        SELECT TenantId, CapturedAt AS PostedAt, Amount AS Captured, CAST(0 AS decimal(12,2)) AS Refunded
        FROM dbo.Payments
        UNION ALL
        SELECT TenantId, RefundedAt, 0, Amount FROM dbo.Refunds
    )
    SELECT TenantId, DATEFROMPARTS(YEAR(PostedAt), MONTH(PostedAt), 1) AS CashMonth,
           SUM(Captured) AS Captured, SUM(Refunded) AS Refunded,
           CAST(100.0 * SUM(Refunded) / NULLIF(SUM(Captured), 0) AS decimal(9,2)) AS RefundPercent
    FROM movements GROUP BY TenantId, YEAR(PostedAt), MONTH(PostedAt)');
