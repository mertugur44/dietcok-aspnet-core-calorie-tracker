USE DietCokPerf;
EXEC sys.sp_query_store_flush_db;

-- Aggregate all runtime rows for each plan, including the active interval.
SELECT q.query_id, p.plan_id, q.context_settings_id, p.query_plan_hash,
       p.is_parallel_plan, SUM(rs.count_executions) AS executions,
       SUM(rs.avg_cpu_time * rs.count_executions) AS cpu_us,
       SUM(rs.avg_duration * rs.count_executions) AS duration_us,
       SUM(rs.avg_logical_io_reads * rs.count_executions) AS logical_reads,
       SUM(rs.avg_rowcount * rs.count_executions) AS rows_returned
FROM sys.query_store_query_text AS t
JOIN sys.query_store_query AS q ON q.query_text_id = t.query_text_id
JOIN sys.query_store_plan AS p ON p.query_id = q.query_id
JOIN sys.query_store_runtime_stats AS rs ON rs.plan_id = p.plan_id
WHERE t.query_sql_text LIKE '%FROM [[]Consumptions] AS [[]c]%'
  AND t.query_sql_text NOT LIKE '%sys.query_store%'
  AND rs.execution_type = 0
GROUP BY q.query_id, p.plan_id, q.context_settings_id, p.query_plan_hash, p.is_parallel_plan
ORDER BY q.query_id, p.plan_id;
