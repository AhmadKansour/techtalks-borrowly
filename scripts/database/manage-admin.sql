USE BorrowlyDb;


GO
-- 1. Show all current users
SELECT *
FROM   dbo.Users;

-- 2. Promote an existing user to Admin (adjust column/email if your schema differs)
IF EXISTS (SELECT 1
           FROM   dbo.Users
           WHERE  Email = 'admin@borrowly.local')
    BEGIN
        UPDATE dbo.Users
        SET    Role = 'Admin'
        WHERE  Email = 'admin@borrowly.local';
    END
ELSE
    BEGIN
        -- 3. Or insert a new Admin user (adjust columns & PasswordHash to match your EF Core entity)
        INSERT  INTO dbo.Users (
            Id,
            FullName,
            Email,
            PasswordHash,
            Role
        )
        VALUES                 (NEWID(), 'System Admin', 'admin@borrowly.local', 'REPLACE_WITH_HASHED_PASSWORD_FROM_APP', 'Admin');
    END


GO
-- 4. Verify final users list
SELECT *
FROM   dbo.Users;