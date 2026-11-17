
IF DB_ID(N'BorrowlyDb') IS NULL
BEGIN
    CREATE DATABASE [BorrowlyDb];

    PRINT 'BorrowlyDb created successfully.';
END
ELSE
BEGIN
    PRINT 'BorrowlyDb already exists.';
END;
GO

SELECT
    name AS DatabaseName,
    state_desc AS DatabaseStatus
FROM sys.databases
WHERE name = N'BorrowlyDb';
GO
