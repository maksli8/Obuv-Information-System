USE MyDatabase;
GO

SELECT TOP (100)
    q.query_id AS IDЗапроса,
    rs.last_execution_time AS ВремяВыполнения,
    qt.query_sql_text AS ТекстЗапроса
FROM sys.query_store_query q
JOIN sys.query_store_query_text qt
    ON q.query_text_id = qt.query_text_id
JOIN sys.query_store_plan p
    ON q.query_id = p.query_id
JOIN sys.query_store_runtime_stats rs
    ON p.plan_id = rs.plan_id
ORDER BY rs.last_execution_time DESC;