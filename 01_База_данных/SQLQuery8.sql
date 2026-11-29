SELECT TOP (100)
    qs.last_execution_time AS ВремяВыполнения,
    st.text AS SQLЗапрос
FROM sys.dm_exec_query_stats qs
CROSS APPLY sys.dm_exec_sql_text(qs.sql_handle) st
WHERE st.dbid = DB_ID('MyDatabase')
ORDER BY qs.last_execution_time DESC;