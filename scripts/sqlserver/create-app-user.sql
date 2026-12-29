-- Creates a least-privilege SQL Server login and database user for the DietCok runtime app.
-- Grants only DML permissions (SELECT, INSERT, UPDATE, DELETE) on SCHEMA::dbo.
-- Schema migrations must be executed separately using a privileged migration account.
--
-- Usage with sqlcmd (supply the password at runtime; never store secrets in scripts):
--   sqlcmd -S 127.0.0.1,14333 -U sa -C `
--     -v DatabaseName="DietCok" AppLoginName="dietcok_app" AppLoginPassword="<strong-password>" `
--     -i scripts/sqlserver/create-app-user.sql

:on error exit
SET NOCOUNT ON;
SET XACT_ABORT ON;

USE [master];
GO

IF SUSER_ID(N'$(AppLoginName)') IS NULL
BEGIN
    CREATE LOGIN [$(AppLoginName)]
        WITH PASSWORD = N'$(AppLoginPassword)',
             DEFAULT_DATABASE = [$(DatabaseName)],
             CHECK_EXPIRATION = OFF,
             CHECK_POLICY = ON;
END;
GO

USE [$(DatabaseName)];
GO

IF DATABASE_PRINCIPAL_ID(N'$(AppLoginName)') IS NULL
BEGIN
    CREATE USER [$(AppLoginName)] FOR LOGIN [$(AppLoginName)]
        WITH DEFAULT_SCHEMA = [dbo];
END;
GO

GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::[dbo] TO [$(AppLoginName)];
GO
