USE HarnessCommerce;
SET NOCOUNT ON;
IF (SELECT COUNT(*) FROM dbo.Tenants) <> 2 OR (SELECT COUNT(*) FROM dbo.Orders) <> 6
    THROW 51101, 'Unexpected tenant or order seed count.', 1;
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE is_disabled = 1 OR is_not_trusted = 1)
    THROW 51102, 'Untrusted source relationship.', 1;
IF EXISTS (
    SELECT 1 FROM sys.foreign_keys fk
    WHERE NOT EXISTS (
        SELECT 1 FROM sys.foreign_key_columns fc
        WHERE fc.constraint_object_id = fk.object_id
          AND COL_NAME(fc.parent_object_id, fc.parent_column_id) = 'TenantId'
          AND COL_NAME(fc.referenced_object_id, fc.referenced_column_id) = 'TenantId'
    )
)
    THROW 51103, 'A relationship is missing its tenant key.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.MonthlyCashflow WHERE TenantId = 1 AND CashMonth = '20261101'
    AND Captured = 130 AND Refunded = 20 AND RefundPercent = 15.38)
    THROW 51104, 'Northline November cashflow mismatch.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.MonthlyCashflow WHERE TenantId = 2 AND CashMonth = '20261101'
    AND Captured = 100 AND Refunded = 10 AND RefundPercent = 10)
    THROW 51105, 'Paperfield November cashflow mismatch.', 1;
IF (SELECT COUNT(*) FROM dbo.LowStock) <> 2
    THROW 51106, 'Low stock threshold mismatch.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.CategorySales WHERE TenantId = 1 AND SalesMonth = '20261101'
    AND CategoryName = 'Field equipment' AND NetLineSales = 72)
    THROW 51107, 'Fulfilled line sales mismatch.', 1;
PRINT 'Commerce seed, relationships and metrics verified.';
