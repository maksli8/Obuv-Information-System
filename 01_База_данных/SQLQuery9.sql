USE MyDatabase;
GO

SELECT
    actual_state_desc AS Состояние,
    desired_state_desc AS ЖелаемоеСостояние,
    query_capture_mode_desc AS РежимСбора
FROM sys.database_query_store_options;