IF ISNULL(HAS_PERMS_BY_NAME(DB_NAME(), 'DATABASE', 'VIEW DEFINITION'), 0) <> 1
    THROW 51304, 'Catalog discovery requires database metadata visibility.', 1;
SELECT QUOTENAME(s.name) + '.' + QUOTENAME(o.name) AS Name, o.name AS Label,
       CASE o.type WHEN 'U' THEN 'Table' ELSE 'View' END AS Kind,
       CONVERT(varchar(64), HASHBYTES('SHA2_256', OBJECT_DEFINITION(o.object_id)), 2) AS DefinitionHash,
       JSON_QUERY((SELECT c.name AS Name, c.column_id AS Position,
           QUOTENAME(SCHEMA_NAME(t.schema_id)) + '.' + QUOTENAME(t.name) AS Type,
           c.max_length AS Length, c.precision AS Precision, c.scale AS Scale, c.is_nullable AS Nullable,
           c.is_computed AS Computed, c.is_identity AS [Identity], c.collation_name AS Collation, c.is_masked AS Masked,
           CONVERT(varchar(64), HASHBYTES('SHA2_256', COALESCE(cc.definition, dc.definition)), 2) AS ExpressionHash
           FROM sys.columns c JOIN sys.types t ON t.user_type_id = c.user_type_id
           LEFT JOIN sys.computed_columns cc ON cc.object_id=c.object_id AND cc.column_id=c.column_id
           LEFT JOIN sys.default_constraints dc ON dc.object_id=c.default_object_id
           WHERE c.object_id=o.object_id ORDER BY c.column_id FOR JSON PATH)) AS Columns,
       JSON_QUERY(COALESCE((SELECT k.Name, k.Kind, k.Target, k.Rules, JSON_QUERY(k.Parts) AS Parts
           FROM (
               SELECT i.name AS Name, CASE WHEN i.is_primary_key=1 THEN 'Primary' ELSE 'Unique' END AS Kind,
                   NULL AS Target, i.filter_definition AS Rules,
                   (SELECT COL_NAME(ic.object_id,ic.column_id) AS [Column]
                    FROM sys.index_columns ic WHERE ic.object_id=i.object_id AND ic.index_id=i.index_id AND ic.key_ordinal>0
                    ORDER BY ic.key_ordinal FOR JSON PATH) AS Parts
               FROM sys.indexes i WHERE i.object_id=o.object_id AND i.is_unique=1 AND i.is_hypothetical=0
               UNION ALL
               SELECT f.name, 'Foreign', QUOTENAME(OBJECT_SCHEMA_NAME(f.referenced_object_id))+'.'+QUOTENAME(OBJECT_NAME(f.referenced_object_id)),
                   CONCAT(f.delete_referential_action_desc,'/',f.update_referential_action_desc,'/',f.is_disabled,'/',f.is_not_trusted),
                   (SELECT COL_NAME(fc.parent_object_id,fc.parent_column_id) AS [Column],
                       COL_NAME(fc.referenced_object_id,fc.referenced_column_id) AS TargetColumn
                    FROM sys.foreign_key_columns fc WHERE fc.constraint_object_id=f.object_id
                    ORDER BY fc.constraint_column_id FOR JSON PATH)
               FROM sys.foreign_keys f WHERE f.parent_object_id=o.object_id
           ) k ORDER BY k.Kind,k.Name FOR JSON PATH), N'[]')) AS Keys
FROM sys.objects o JOIN sys.schemas s ON s.schema_id=o.schema_id
WHERE o.type IN ('U','V') AND o.is_ms_shipped=0
ORDER BY s.name,o.name FOR JSON PATH;
