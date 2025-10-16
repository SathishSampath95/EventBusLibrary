using System.Text;
using DotNetCore.CAP;
using DotNetCore.CAP.SqlServer;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EventBusLibrary;

internal class CustomSqlServerStorageInitializer(
    ILogger<SqlServerStorageInitializer> logger,
    IOptions<SqlServerOptions> options,
    IOptions<CapOptions> capOptions)
    : SqlServerStorageInitializer(logger, options, capOptions)
{
    protected override string CreateDbTablesScript(string schema)
    {
        StringBuilder sql = new(base.CreateDbTablesScript(schema));

        sql.Append(@"
                    IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[cap].[failed]') AND type in (N'U'))
                    BEGIN
                        CREATE TABLE [cap].[failed]
                        (
                            [Id] BIGINT PRIMARY KEY NOT NULL,
                            [Key] NVARCHAR(200) NOT NULL,
                            [Timestamp] BIGINT NOT NULL,
                            [ExpiresAt] DATETIME2 NOT NULL
                        );
                    END;

                    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'failed_key_timestamp_idx')
                    BEGIN
                        CREATE UNIQUE INDEX [failed_key_timestamp_idx] ON [cap].[failed] ([Key], [Timestamp]);
                    END;

                    IF EXISTS (SELECT * FROM sys.indexes WHERE name = N'failed_expiresat_idx' AND is_unique = 1)
                    BEGIN
                        DROP INDEX [failed_expiresat_idx] ON [cap].[failed];
                    END;

                    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'failed_expiresat_idx')
                    BEGIN
                        CREATE INDEX [failed_expiresat_idx] ON [cap].[failed] ([ExpiresAt]);
                    END;

                    IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[cap].[successful]') AND type in (N'U'))
                    BEGIN
                        CREATE TABLE [cap].[successful]
                        (
                            [Id] BIGINT PRIMARY KEY NOT NULL,
                            [IdempotencyKey] NVARCHAR(200) NOT NULL,
                            [ExpiresAt] DATETIME2 NOT NULL
                        );
                    END;

                    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'successful_idempotencykey_idx')
                    BEGIN
                        CREATE UNIQUE INDEX [successful_idempotencykey_idx] ON [cap].[successful] ([IdempotencyKey]);
                    END;

                    IF EXISTS (SELECT * FROM sys.indexes WHERE name = N'successful_expiresat_idx' AND is_unique = 1)
                    BEGIN
                        DROP INDEX [successful_expiresat_idx] ON [cap].[successful];
                    END;

                    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'successful_expiresat_idx')
                    BEGIN
                        CREATE INDEX [successful_expiresat_idx] ON [cap].[successful] ([ExpiresAt]);
                    END;

                    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'received_expiresat_idx')
                    BEGIN
                        CREATE INDEX [received_expiresat_idx] ON [cap].[received] ([ExpiresAt]);
                    END;

                    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'published_expiresat_idx')
                    BEGIN
                        CREATE INDEX [published_expiresat_idx] ON [cap].[published] ([ExpiresAt]);
                    END;"
            );
        return sql.ToString();
    }
}