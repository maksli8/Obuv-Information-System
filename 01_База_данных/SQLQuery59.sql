SELECT
    t.name AS Таблица,
    SUM(p.rows) AS КоличествоЗаписей
FROM sys.tables t
JOIN sys.partitions p ON t.object_id = p.object_id
WHERE p.index_id IN (0, 1)
  AND t.name <> 'sysdiagrams'
GROUP BY t.name
ORDER BY t.name;