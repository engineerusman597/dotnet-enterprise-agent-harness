:On Error exit
USE master;
GO
DECLARE @lock int;
EXEC @lock = sys.sp_getapplock @Resource = 'HarnessCommerce/provision',
    @LockMode = 'Exclusive', @LockOwner = 'Session', @LockTimeout = 60000;
IF @lock < 0 THROW 51001, 'Sample provisioning lock unavailable.', 1;
IF DB_ID(N'HarnessCommerce') IS NULL EXEC(N'CREATE DATABASE HarnessCommerce');
GO
USE HarnessCommerce;
GO
SET ANSI_NULLS, ANSI_PADDING, ANSI_WARNINGS, ARITHABORT, CONCAT_NULL_YIELDS_NULL, QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID('dbo.SampleVersion', 'U') IS NULL
BEGIN
    IF EXISTS (SELECT 1 FROM sys.tables WHERE is_ms_shipped = 0)
        THROW 51002, 'An existing database occupies the sample name.', 1;
    CREATE TABLE dbo.SampleVersion (Version int NOT NULL CONSTRAINT PK_SampleVersion PRIMARY KEY);
END;
GO
IF NOT EXISTS (SELECT 1 FROM dbo.SampleVersion WHERE Version = 1)
BEGIN
:r schema/001-commerce.sql
:r schema/002-views.sql
:r seeds/001-commerce.sql
    INSERT dbo.SampleVersion (Version) VALUES (1);
END;
COMMIT;
GO
USE master;
EXEC sys.sp_releaseapplock @Resource = 'HarnessCommerce/provision', @LockOwner = 'Session';
GO
