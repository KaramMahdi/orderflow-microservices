-- Creates the database and the SQL login of Keycloak (ADR-0025). Safe to run again.
-- Run by the sqlserver-init service in docker-compose.yml as sa.
-- Scripting variables (sqlcmd reads them from environment variables of the same name):
--   KeycloakDatabase  database name (KEYCLOAK_DATABASE in .env)
--   KeycloakLogin     login name (KEYCLOAK_DB_LOGIN in .env)
--   KeycloakPassword  login password (KEYCLOAK_DB_PASSWORD in .env); must not contain a single quote
--
-- Permissions: the login owns its database and has no server role, so it cannot reach the OrderFlow database.

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @database sysname = N'$(KeycloakDatabase)';
DECLARE @login sysname = N'$(KeycloakLogin)';
DECLARE @password nvarchar(128) = N'$(KeycloakPassword)';
DECLARE @statement nvarchar(max);

IF SUSER_ID(@login) IS NULL
BEGIN
    SET @statement = N'CREATE LOGIN ' + QUOTENAME(@login)
        + N' WITH PASSWORD = ' + QUOTENAME(@password, N'''')
        + N', DEFAULT_DATABASE = [master], CHECK_POLICY = ON, CHECK_EXPIRATION = OFF;';
    EXEC sys.sp_executesql @statement;
    PRINT N'Login ' + @login + N' created.';
END
ELSE
BEGIN
    -- Keep the password in line with .env.
    SET @statement = N'ALTER LOGIN ' + QUOTENAME(@login)
        + N' WITH PASSWORD = ' + QUOTENAME(@password, N'''') + N';';
    EXEC sys.sp_executesql @statement;
    PRINT N'Login ' + @login + N' already exists; password updated.';
END;

IF DB_ID(@database) IS NULL
BEGIN
    -- The UTF-8 collation is the one the Keycloak documentation recommends; names can be Arabic.
    SET @statement = N'CREATE DATABASE ' + QUOTENAME(@database) + N' COLLATE Latin1_General_100_CI_AS_SC_UTF8;';
    EXEC sys.sp_executesql @statement;

    -- The Keycloak documentation asks for it: the default isolation can end in deadlocks.
    SET @statement = N'ALTER DATABASE ' + QUOTENAME(@database) + N' SET READ_COMMITTED_SNAPSHOT ON;';
    EXEC sys.sp_executesql @statement;

    SET @statement = N'ALTER AUTHORIZATION ON DATABASE::' + QUOTENAME(@database) + N' TO ' + QUOTENAME(@login) + N';';
    EXEC sys.sp_executesql @statement;
    PRINT N'Database ' + @database + N' created.';
END;
