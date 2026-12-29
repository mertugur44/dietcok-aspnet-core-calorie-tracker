-- Extended Events session to capture slow SQL Server queries (> 200 ms) into a ring buffer.
-- Requires ALTER ANY EVENT SESSION (for example, a DBA/sysadmin account).

IF EXISTS (SELECT 1 FROM sys.server_event_sessions WHERE name = N'DietCok_SlowQueries')
BEGIN
    DROP EVENT SESSION [DietCok_SlowQueries] ON SERVER;
END;
GO

CREATE EVENT SESSION [DietCok_SlowQueries] ON SERVER
ADD EVENT sqlserver.rpc_completed (
    ACTION (
        sqlserver.database_name,
        sqlserver.client_app_name,
        sqlserver.username,
        sqlserver.sql_text
    )
    WHERE (duration > 200000 AND sqlserver.is_system = 0)
),
ADD EVENT sqlserver.sql_batch_completed (
    ACTION (
        sqlserver.database_name,
        sqlserver.client_app_name,
        sqlserver.username,
        sqlserver.sql_text
    )
    WHERE (duration > 200000 AND sqlserver.is_system = 0)
)
ADD TARGET package0.ring_buffer (SET max_memory = 4096)
WITH (
    MAX_DISPATCH_LATENCY = 2 SECONDS,
    TRACK_CAUSALITY = OFF
);
GO

ALTER EVENT SESSION [DietCok_SlowQueries] ON SERVER STATE = START;
GO

/*
-- Inspect captured slow queries:
WITH RawEvents AS (
    SELECT CAST(xet.target_data AS xml) AS TargetXml
    FROM sys.dm_xe_session_targets AS xet
    INNER JOIN sys.dm_xe_sessions AS xes ON xes.address = xet.event_session_address
    WHERE xes.name = N'DietCok_SlowQueries'
      AND xet.target_name = N'ring_buffer'
)
SELECT
    e.value('(@name)[1]', 'nvarchar(100)') AS EventName,
    e.value('(@timestamp)[1]', 'datetime2(3)') AS EventUtc,
    e.value('(action[@name="database_name"]/value)[1]', 'nvarchar(128)') AS DatabaseName,
    e.value('(data[@name="duration"]/value)[1]', 'bigint') / 1000.0 AS DurationMs,
    e.value('(data[@name="cpu_time"]/value)[1]', 'bigint') / 1000.0 AS CpuMs,
    e.value('(data[@name="logical_reads"]/value)[1]', 'bigint') AS LogicalReads,
    COALESCE(
        e.value('(data[@name="statement"]/value)[1]', 'nvarchar(max)'),
        e.value('(data[@name="batch_text"]/value)[1]', 'nvarchar(max)'),
        e.value('(action[@name="sql_text"]/value)[1]', 'nvarchar(max)')
    ) AS QueryText
FROM RawEvents
CROSS APPLY TargetXml.nodes('//RingBufferTarget/event') AS t(e)
ORDER BY EventUtc DESC;

-- Stop and remove the session after troubleshooting:
ALTER EVENT SESSION [DietCok_SlowQueries] ON SERVER STATE = STOP;
DROP EVENT SESSION [DietCok_SlowQueries] ON SERVER;
*/
