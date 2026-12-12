USE master;
GO
DECLARE @result int;
EXEC @result = sys.sp_getapplock @Resource='HarnessMetadata/bootstrap', @LockMode='Exclusive', @LockOwner='Session', @LockTimeout=60000;
IF @result < 0 THROW 51302, 'Metadata setup busy.', 1;
IF DB_ID('HarnessMetadata') IS NULL EXEC('CREATE DATABASE HarnessMetadata');
GO
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF SUSER_ID('harness_catalog') IS NULL CREATE LOGIN harness_catalog WITH PASSWORD='$(HARNESS_CATALOG_PASSWORD)', CHECK_POLICY=ON;
USE HarnessCommerce;
IF USER_ID('harness_catalog') IS NULL CREATE USER harness_catalog FOR LOGIN harness_catalog;
GRANT VIEW DEFINITION TO harness_catalog;
USE HarnessMetadata;
IF OBJECT_ID('dbo.CatalogVersions','U') IS NULL
BEGIN
    IF EXISTS(SELECT 1 FROM sys.tables WHERE is_ms_shipped=0) THROW 51303, 'Metadata database name is occupied.', 1;
    CREATE TABLE dbo.CatalogVersions (
        Version int NOT NULL PRIMARY KEY,
        Document nvarchar(max) NOT NULL CHECK (ISJSON(Document)=1)
    );
END;
IF USER_ID('harness_catalog') IS NULL CREATE USER harness_catalog FOR LOGIN harness_catalog;
GRANT SELECT, INSERT ON dbo.CatalogVersions TO harness_catalog;
COMMIT;
GO
