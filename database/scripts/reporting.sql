USE HarnessCommerce;
GO
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @lock int;
EXEC @lock=sys.sp_getapplock @Resource='HarnessCommerce/reporting', @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000;
IF @lock < 0 THROW 51305, 'Reporting setup busy.', 1;
IF SCHEMA_ID(N'report') IS NULL EXEC('CREATE SCHEMA report AUTHORIZATION dbo');
IF OBJECT_ID(N'report.Principals','U') IS NULL
    CREATE TABLE report.Principals (PrincipalName sysname PRIMARY KEY, TenantId int NOT NULL REFERENCES dbo.Tenants(TenantId));
EXEC(N'CREATE OR ALTER VIEW report.CategorySales AS
    SELECT v.SalesMonth, v.CategoryName, v.NetLineSales FROM dbo.CategorySales v JOIN report.Principals p
    ON p.TenantId=v.TenantId WHERE p.PrincipalName=USER_NAME()');
EXEC(N'CREATE OR ALTER VIEW report.MonthlyCashflow AS
    SELECT v.CashMonth, v.Captured, v.Refunded, v.RefundPercent FROM dbo.MonthlyCashflow v JOIN report.Principals p
    ON p.TenantId=v.TenantId WHERE p.PrincipalName=USER_NAME()');
EXEC(N'CREATE OR ALTER VIEW report.LowStock AS
    SELECT v.WarehouseId, v.Sku, v.OnHand, v.ReorderPoint FROM dbo.LowStock v JOIN report.Principals p
    ON p.TenantId=v.TenantId WHERE p.PrincipalName=USER_NAME()');
USE master;
IF SUSER_ID('harness_tenant1') IS NULL CREATE LOGIN harness_tenant1 WITH PASSWORD='$(HARNESS_TENANT1_PASSWORD)', CHECK_POLICY=ON;
USE HarnessCommerce;
IF USER_ID('harness_tenant1') IS NULL CREATE USER harness_tenant1 FOR LOGIN harness_tenant1;
IF NOT EXISTS(SELECT 1 FROM report.Principals WHERE PrincipalName='harness_tenant1')
    INSERT report.Principals VALUES ('harness_tenant1',1);
GRANT SELECT ON OBJECT::report.CategorySales TO harness_tenant1;
GRANT SELECT ON OBJECT::report.MonthlyCashflow TO harness_tenant1;
GRANT SELECT ON OBJECT::report.LowStock TO harness_tenant1;
USE HarnessMetadata;
IF USER_ID('harness_tenant1') IS NULL CREATE USER harness_tenant1 FOR LOGIN harness_tenant1;
GRANT SELECT ON OBJECT::dbo.CatalogVersions TO harness_tenant1;
USE master;
IF SUSER_ID('harness_tenant2') IS NULL CREATE LOGIN harness_tenant2 WITH PASSWORD='$(HARNESS_TENANT2_PASSWORD)', CHECK_POLICY=ON;
USE HarnessCommerce;
IF USER_ID('harness_tenant2') IS NULL CREATE USER harness_tenant2 FOR LOGIN harness_tenant2;
IF NOT EXISTS(SELECT 1 FROM report.Principals WHERE PrincipalName='harness_tenant2')
    INSERT report.Principals VALUES ('harness_tenant2',2);
GRANT SELECT ON OBJECT::report.CategorySales TO harness_tenant2;
GRANT SELECT ON OBJECT::report.MonthlyCashflow TO harness_tenant2;
GRANT SELECT ON OBJECT::report.LowStock TO harness_tenant2;
USE HarnessMetadata;
IF USER_ID('harness_tenant2') IS NULL CREATE USER harness_tenant2 FOR LOGIN harness_tenant2;
GRANT SELECT ON OBJECT::dbo.CatalogVersions TO harness_tenant2;
COMMIT;
