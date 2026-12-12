USE master;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @lock int;
EXEC @lock = sys.sp_getapplock @Resource = 'HarnessCommerce/probe', @LockMode = 'Exclusive',
    @LockOwner = 'Transaction', @LockTimeout = 60000;
IF @lock < 0 THROW 51111, 'Probe setup lock unavailable.', 1;
IF SUSER_ID(N'harness_probe') IS NULL
    CREATE LOGIN harness_probe WITH PASSWORD = '$(HARNESS_PROBE_PASSWORD)', CHECK_POLICY = ON;
USE HarnessCommerce;
IF USER_ID(N'harness_probe') IS NULL CREATE USER harness_probe FOR LOGIN harness_probe;
GRANT SELECT ON OBJECT::dbo.SampleVersion TO harness_probe;
COMMIT;
