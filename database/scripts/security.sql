USE HarnessCommerce;
GO
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
BEGIN TRANSACTION;
DECLARE @lock int;
EXEC @lock = sys.sp_getapplock @Resource = 'HarnessCommerce/security-v1',
    @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
IF @lock < 0 THROW 51306, 'Security setup busy.', 1;

IF OBJECT_ID(N'report.VisibleTenant', 'IF') IS NULL
    EXEC(N'CREATE FUNCTION report.VisibleTenant(@TenantId int)
        RETURNS TABLE WITH SCHEMABINDING AS RETURN
        SELECT 1 AS Visible WHERE USER_NAME() = N''dbo'' OR EXISTS (
            SELECT 1 FROM report.Principals AS p
            WHERE p.PrincipalName = USER_NAME() AND p.TenantId = @TenantId
        )');

IF NOT EXISTS (SELECT 1 FROM sys.security_policies
               WHERE schema_id = SCHEMA_ID(N'report') AND name = N'TenantIsolation')
    EXEC(N'CREATE SECURITY POLICY report.TenantIsolation
        ADD FILTER PREDICATE report.VisibleTenant(TenantId) ON dbo.Tenants,
        ADD FILTER PREDICATE report.VisibleTenant(TenantId) ON dbo.Users,
        ADD FILTER PREDICATE report.VisibleTenant(TenantId) ON dbo.Roles,
        ADD FILTER PREDICATE report.VisibleTenant(TenantId) ON dbo.UserRoles,
        ADD FILTER PREDICATE report.VisibleTenant(TenantId) ON dbo.Customers,
        ADD FILTER PREDICATE report.VisibleTenant(TenantId) ON dbo.Suppliers,
        ADD FILTER PREDICATE report.VisibleTenant(TenantId) ON dbo.Categories,
        ADD FILTER PREDICATE report.VisibleTenant(TenantId) ON dbo.Products,
        ADD FILTER PREDICATE report.VisibleTenant(TenantId) ON dbo.ProductVariants,
        ADD FILTER PREDICATE report.VisibleTenant(TenantId) ON dbo.Warehouses,
        ADD FILTER PREDICATE report.VisibleTenant(TenantId) ON dbo.Inventory,
        ADD FILTER PREDICATE report.VisibleTenant(TenantId) ON dbo.Discounts,
        ADD FILTER PREDICATE report.VisibleTenant(TenantId) ON dbo.Orders,
        ADD FILTER PREDICATE report.VisibleTenant(TenantId) ON dbo.OrderItems,
        ADD FILTER PREDICATE report.VisibleTenant(TenantId) ON dbo.Payments,
        ADD FILTER PREDICATE report.VisibleTenant(TenantId) ON dbo.Refunds,
        ADD FILTER PREDICATE report.VisibleTenant(TenantId) ON dbo.Shipments,
        ADD FILTER PREDICATE report.VisibleTenant(TenantId) ON dbo.Returns
        WITH (STATE = ON, SCHEMABINDING = ON)');

IF NOT EXISTS (SELECT 1 FROM sys.masked_columns
               WHERE object_id = OBJECT_ID(N'dbo.Customers') AND name = N'Email' AND is_masked = 1)
    ALTER TABLE dbo.Customers ALTER COLUMN Email ADD MASKED WITH (FUNCTION = 'default()');

COMMIT;
