-- ============================================================================
-- Borrowly Database - Sample & Real Seed Data
-- Target Database: BorrowlyDb (or Test Database)
-- Description: Seeds users, categories, equipment, images, borrowing requests,
--              handover records, and return records with realistic scenarios.
-- Idempotent: Can be run multiple times safely.
-- ============================================================================

USE [BorrowlyDb];
GO

SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
PRINT 'Starting Borrowly database seeding...';
GO

-- ----------------------------------------------------------------------------
-- 1. SEED USERS
-- ----------------------------------------------------------------------------
PRINT 'Seeding Users...';

-- Admin User: Sarah Connor
IF NOT EXISTS (SELECT 1 FROM [USER] WHERE [Email] = 'admin@borrowly.edu')
BEGIN
    INSERT INTO [USER] (
        [FullName], [Email], [PasswordHash], [PhoneNumber],
        [Role], [IsSuspended], [SuspensionReason], [SuspendedAt], [SuspendedByUserId],
        [CreatedAt], [UpdatedAt]
    ) VALUES (
        N'Sarah Connor (Admin)',
        N'admin@borrowly.edu',
        N'$2a$12$e8kZ1qU/g7J3rF9WpT4Yk.uZb5cW9eF6xM1nB2vC3dE4fG5h6i7j8', -- bcrypt hash
        N'96170100001',
        N'Admin',
        0, NULL, NULL, NULL,
        SYSUTCDATETIME(), NULL
    );
END

-- Student User A (Lender): Alice Smith
IF NOT EXISTS (SELECT 1 FROM [USER] WHERE [Email] = 'alice.smith@borrowly.edu')
BEGIN
    INSERT INTO [USER] (
        [FullName], [Email], [PasswordHash], [PhoneNumber],
        [Role], [IsSuspended], [SuspensionReason], [SuspendedAt], [SuspendedByUserId],
        [CreatedAt], [UpdatedAt]
    ) VALUES (
        N'Alice Smith',
        N'alice.smith@borrowly.edu',
        N'$2a$12$e8kZ1qU/g7J3rF9WpT4Yk.uZb5cW9eF6xM1nB2vC3dE4fG5h6i7j8',
        N'96170100002',
        N'Student',
        0, NULL, NULL, NULL,
        SYSUTCDATETIME(), NULL
    );
END

-- Student User B (Borrower): Bob Jones
IF NOT EXISTS (SELECT 1 FROM [USER] WHERE [Email] = 'bob.jones@borrowly.edu')
BEGIN
    INSERT INTO [USER] (
        [FullName], [Email], [PasswordHash], [PhoneNumber],
        [Role], [IsSuspended], [SuspensionReason], [SuspendedAt], [SuspendedByUserId],
        [CreatedAt], [UpdatedAt]
    ) VALUES (
        N'Bob Jones',
        N'bob.jones@borrowly.edu',
        N'$2a$12$e8kZ1qU/g7J3rF9WpT4Yk.uZb5cW9eF6xM1nB2vC3dE4fG5h6i7j8',
        N'96170100003',
        N'Student',
        0, NULL, NULL, NULL,
        SYSUTCDATETIME(), NULL
    );
END

-- Student User C (Peer Borrower): Charlie Brown
IF NOT EXISTS (SELECT 1 FROM [USER] WHERE [Email] = 'charlie.brown@borrowly.edu')
BEGIN
    INSERT INTO [USER] (
        [FullName], [Email], [PasswordHash], [PhoneNumber],
        [Role], [IsSuspended], [SuspensionReason], [SuspendedAt], [SuspendedByUserId],
        [CreatedAt], [UpdatedAt]
    ) VALUES (
        N'Charlie Brown',
        N'charlie.brown@borrowly.edu',
        N'$2a$12$e8kZ1qU/g7J3rF9WpT4Yk.uZb5cW9eF6xM1nB2vC3dE4fG5h6i7j8',
        N'96170100004',
        N'Student',
        0, NULL, NULL, NULL,
        SYSUTCDATETIME(), NULL
    );
END

-- Suspended Student User: Dave Miller
IF NOT EXISTS (SELECT 1 FROM [USER] WHERE [Email] = 'dave.suspended@borrowly.edu')
BEGIN
    DECLARE @AdminId INT = (SELECT TOP 1 [UserId] FROM [USER] WHERE [Role] = N'Admin');
    INSERT INTO [USER] (
        [FullName], [Email], [PasswordHash], [PhoneNumber],
        [Role], [IsSuspended], [SuspensionReason], [SuspendedAt], [SuspendedByUserId],
        [CreatedAt], [UpdatedAt]
    ) VALUES (
        N'Dave Miller',
        N'dave.suspended@borrowly.edu',
        N'$2a$12$e8kZ1qU/g7J3rF9WpT4Yk.uZb5cW9eF6xM1nB2vC3dE4fG5h6i7j8',
        N'96170100005',
        N'Student',
        1, N'Repeated failure to return borrowed equipment on time', SYSUTCDATETIME(), @AdminId,
        SYSUTCDATETIME(), SYSUTCDATETIME()
    );
END
GO

-- ----------------------------------------------------------------------------
-- 2. SEED CATEGORIES
-- ----------------------------------------------------------------------------
PRINT 'Seeding Categories...';

IF NOT EXISTS (SELECT 1 FROM [CATEGORY] WHERE [Name] = N'Laptops & Computing')
    INSERT INTO [CATEGORY] ([Name]) VALUES (N'Laptops & Computing');

IF NOT EXISTS (SELECT 1 FROM [CATEGORY] WHERE [Name] = N'Cameras & Photography')
    INSERT INTO [CATEGORY] ([Name]) VALUES (N'Cameras & Photography');

IF NOT EXISTS (SELECT 1 FROM [CATEGORY] WHERE [Name] = N'Audio & Microphones')
    INSERT INTO [CATEGORY] ([Name]) VALUES (N'Audio & Microphones');

IF NOT EXISTS (SELECT 1 FROM [CATEGORY] WHERE [Name] = N'Lab & Measuring Tools')
    INSERT INTO [CATEGORY] ([Name]) VALUES (N'Lab & Measuring Tools');

IF NOT EXISTS (SELECT 1 FROM [CATEGORY] WHERE [Name] = N'Projectors & Displays')
    INSERT INTO [CATEGORY] ([Name]) VALUES (N'Projectors & Displays');
GO

-- ----------------------------------------------------------------------------
-- 3. SEED EQUIPMENT
-- ----------------------------------------------------------------------------
PRINT 'Seeding Equipment...';

DECLARE @AliceId INT = (SELECT TOP 1 [UserId] FROM [USER] WHERE [Email] = N'alice.smith@borrowly.edu');
DECLARE @BobId INT = (SELECT TOP 1 [UserId] FROM [USER] WHERE [Email] = N'bob.jones@borrowly.edu');
DECLARE @AdminId INT = (SELECT TOP 1 [UserId] FROM [USER] WHERE [Role] = N'Admin');

DECLARE @CatLaptop INT = (SELECT TOP 1 [CategoryId] FROM [CATEGORY] WHERE [Name] = N'Laptops & Computing');
DECLARE @CatCamera INT = (SELECT TOP 1 [CategoryId] FROM [CATEGORY] WHERE [Name] = N'Cameras & Photography');
DECLARE @CatAudio INT = (SELECT TOP 1 [CategoryId] FROM [CATEGORY] WHERE [Name] = N'Audio & Microphones');
DECLARE @CatLab INT = (SELECT TOP 1 [CategoryId] FROM [CATEGORY] WHERE [Name] = N'Lab & Measuring Tools');

-- Item 1: Dell XPS 15 (Available)
IF NOT EXISTS (SELECT 1 FROM [EQUIPMENT] WHERE [Title] = N'Dell XPS 15 9520 (i7, 32GB RAM)')
BEGIN
    INSERT INTO [EQUIPMENT] (
        [OwnerId], [CategoryId], [Title], [Description],
        [AvailabilityStatus], [IsRemoved], [RemovedByUserId], [RemovedAt], [RemovalReason],
        [CreatedAt], [UpdatedAt]
    ) VALUES (
        @AliceId, @CatLaptop,
        N'Dell XPS 15 9520 (i7, 32GB RAM)',
        N'High-performance laptop for coding, CAD, and machine learning development. Includes 130W USB-C charger and protective sleeve.',
        N'Available', 0, NULL, NULL, NULL,
        SYSUTCDATETIME(), NULL
    );
END

-- Item 2: Sony Alpha A7 IV (Available)
IF NOT EXISTS (SELECT 1 FROM [EQUIPMENT] WHERE [Title] = N'Sony Alpha A7 IV Mirrorless Camera')
BEGIN
    INSERT INTO [EQUIPMENT] (
        [OwnerId], [CategoryId], [Title], [Description],
        [AvailabilityStatus], [IsRemoved], [RemovedByUserId], [RemovedAt], [RemovalReason],
        [CreatedAt], [UpdatedAt]
    ) VALUES (
        @AliceId, @CatCamera,
        N'Sony Alpha A7 IV Mirrorless Camera',
        N'Full-frame 33MP hybrid camera with 28-70mm lens, 2 rechargeable batteries, 128GB V90 SD card, and camera bag.',
        N'Available', 0, NULL, NULL, NULL,
        SYSUTCDATETIME(), NULL
    );
END

-- Item 3: Rode Wireless GO II (OnLoan)
IF NOT EXISTS (SELECT 1 FROM [EQUIPMENT] WHERE [Title] = N'Rode Wireless GO II Dual Mic Kit')
BEGIN
    INSERT INTO [EQUIPMENT] (
        [OwnerId], [CategoryId], [Title], [Description],
        [AvailabilityStatus], [IsRemoved], [RemovedByUserId], [RemovedAt], [RemovalReason],
        [CreatedAt], [UpdatedAt]
    ) VALUES (
        @AliceId, @CatAudio,
        N'Rode Wireless GO II Dual Mic Kit',
        N'Dual-channel compact wireless microphone system with transmitters, receiver, lavaliers, and 3.5mm TRS output cables.',
        N'OnLoan', 0, NULL, NULL, NULL,
        SYSUTCDATETIME(), NULL
    );
END

-- Item 4: Rigol Digital Oscilloscope (Available, Owned by Bob)
IF NOT EXISTS (SELECT 1 FROM [EQUIPMENT] WHERE [Title] = N'Rigol DS1054Z 50MHz 4-Channel Oscilloscope')
BEGIN
    INSERT INTO [EQUIPMENT] (
        [OwnerId], [CategoryId], [Title], [Description],
        [AvailabilityStatus], [IsRemoved], [RemovedByUserId], [RemovedAt], [RemovalReason],
        [CreatedAt], [UpdatedAt]
    ) VALUES (
        @BobId, @CatLab,
        N'Rigol DS1054Z 50MHz 4-Channel Oscilloscope',
        N'Benchtop 4-channel digital oscilloscope with passive probes and power cable, ideal for embedded systems and EE lab assignments.',
        N'Available', 0, NULL, NULL, NULL,
        SYSUTCDATETIME(), NULL
    );
END

-- Item 5: Defective/Recalled Projector (Soft-deleted by Admin)
IF NOT EXISTS (SELECT 1 FROM [EQUIPMENT] WHERE [Title] = N'Epson EB-X06 XGA Projector (Decommissioned)')
BEGIN
    INSERT INTO [EQUIPMENT] (
        [OwnerId], [CategoryId], [Title], [Description],
        [AvailabilityStatus], [IsRemoved], [RemovedByUserId], [RemovedAt], [RemovalReason],
        [CreatedAt], [UpdatedAt]
    ) VALUES (
        @AliceId, @CatLaptop,
        N'Epson EB-X06 XGA Projector (Decommissioned)',
        N'Projector unit that suffered lamp burnout and physical damage during lab demonstration.',
        N'Available', 1, @AdminId, SYSUTCDATETIME(), N'Hardware lamp damaged and returned inoperable; listing retired.',
        SYSUTCDATETIME(), SYSUTCDATETIME()
    );
END
GO

-- ----------------------------------------------------------------------------
-- 4. SEED EQUIPMENT IMAGES
-- ----------------------------------------------------------------------------
PRINT 'Seeding Equipment Images...';

DECLARE @EqDell INT = (SELECT TOP 1 [EquipmentId] FROM [EQUIPMENT] WHERE [Title] LIKE N'Dell XPS 15%');
DECLARE @EqSony INT = (SELECT TOP 1 [EquipmentId] FROM [EQUIPMENT] WHERE [Title] LIKE N'Sony Alpha%');
DECLARE @EqRode INT = (SELECT TOP 1 [EquipmentId] FROM [EQUIPMENT] WHERE [Title] LIKE N'Rode Wireless%');

IF @EqDell IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [EQUIPMENT_IMAGE] WHERE [EquipmentId] = @EqDell AND [DisplayOrder] = 0)
    INSERT INTO [EQUIPMENT_IMAGE] ([EquipmentId], [ImageUrl], [DisplayOrder], [UploadedAt])
    VALUES (@EqDell, N'https://images.borrowly.test/equipment/dell-xps-15-front.webp', 0, SYSUTCDATETIME());

IF @EqDell IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [EQUIPMENT_IMAGE] WHERE [EquipmentId] = @EqDell AND [DisplayOrder] = 1)
    INSERT INTO [EQUIPMENT_IMAGE] ([EquipmentId], [ImageUrl], [DisplayOrder], [UploadedAt])
    VALUES (@EqDell, N'https://images.borrowly.test/equipment/dell-xps-15-ports.webp', 1, SYSUTCDATETIME());

IF @EqSony IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [EQUIPMENT_IMAGE] WHERE [EquipmentId] = @EqSony AND [DisplayOrder] = 0)
    INSERT INTO [EQUIPMENT_IMAGE] ([EquipmentId], [ImageUrl], [DisplayOrder], [UploadedAt])
    VALUES (@EqSony, N'https://images.borrowly.test/equipment/sony-a7iv-body.webp', 0, SYSUTCDATETIME());

IF @EqRode IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [EQUIPMENT_IMAGE] WHERE [EquipmentId] = @EqRode AND [DisplayOrder] = 0)
    INSERT INTO [EQUIPMENT_IMAGE] ([EquipmentId], [ImageUrl], [DisplayOrder], [UploadedAt])
    VALUES (@EqRode, N'https://images.borrowly.test/equipment/rode-go-ii-kit.webp', 0, SYSUTCDATETIME());
GO

-- ----------------------------------------------------------------------------
-- 5. SEED BORROWING TRANSACTIONS & RECORDS
-- ----------------------------------------------------------------------------
PRINT 'Seeding Borrowing Requests, Handovers, and Returns...';
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @BobId INT = (SELECT TOP 1 [UserId] FROM [USER] WHERE [Email] = N'bob.jones@borrowly.edu');
DECLARE @CharlieId INT = (SELECT TOP 1 [UserId] FROM [USER] WHERE [Email] = N'charlie.brown@borrowly.edu');
DECLARE @AdminId INT = (SELECT TOP 1 [UserId] FROM [USER] WHERE [Role] = N'Admin');

DECLARE @EqRode INT = (SELECT TOP 1 [EquipmentId] FROM [EQUIPMENT] WHERE [Title] LIKE N'Rode Wireless%');
DECLARE @EqDell INT = (SELECT TOP 1 [EquipmentId] FROM [EQUIPMENT] WHERE [Title] LIKE N'Dell XPS 15%');
DECLARE @EqSony INT = (SELECT TOP 1 [EquipmentId] FROM [EQUIPMENT] WHERE [Title] LIKE N'Sony Alpha%');

-- Scenario A: Active HandedOver loan for Rode Mic (Bob is borrowing from Alice)
IF @EqRode IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [BORROWING_REQUEST] WHERE [EquipmentId] = @EqRode AND [BorrowerId] = @BobId)
BEGIN
    INSERT INTO [BORROWING_REQUEST] (
        [EquipmentId], [BorrowerId], [Status], [RequestedDurationDays],
        [ApprovedDurationDays], [RequestedAt], [DecidedAt], [CancelledAt]
    ) VALUES (
        @EqRode, @BobId, N'HandedOver', 5,
        5, DATEADD(DAY, -3, SYSUTCDATETIME()), DATEADD(DAY, -3, SYSUTCDATETIME()), NULL
    );

    DECLARE @ReqRode INT = SCOPE_IDENTITY();

    INSERT INTO [HANDOVER_RECORD] ([RequestId], [BorrowerConfirmedAt], [OwnerConfirmedAt], [CompletedAt])
    VALUES (@ReqRode, DATEADD(DAY, -2, SYSUTCDATETIME()), DATEADD(DAY, -2, SYSUTCDATETIME()), DATEADD(DAY, -2, SYSUTCDATETIME()));
END

-- Scenario B: Past fully returned borrowing for Dell XPS (Charlie borrowed from Alice, completed return)
IF @EqDell IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [BORROWING_REQUEST] WHERE [EquipmentId] = @EqDell AND [BorrowerId] = @CharlieId)
BEGIN
    INSERT INTO [BORROWING_REQUEST] (
        [EquipmentId], [BorrowerId], [Status], [RequestedDurationDays],
        [ApprovedDurationDays], [RequestedAt], [DecidedAt], [CancelledAt]
    ) VALUES (
        @EqDell, @CharlieId, N'Returned', 7,
        7, DATEADD(DAY, -20, SYSUTCDATETIME()), DATEADD(DAY, -20, SYSUTCDATETIME()), NULL
    );

    DECLARE @ReqDell INT = SCOPE_IDENTITY();

    INSERT INTO [HANDOVER_RECORD] ([RequestId], [BorrowerConfirmedAt], [OwnerConfirmedAt], [CompletedAt])
    VALUES (@ReqDell, DATEADD(DAY, -19, SYSUTCDATETIME()), DATEADD(DAY, -19, SYSUTCDATETIME()), DATEADD(DAY, -19, SYSUTCDATETIME()));

    INSERT INTO [RETURN_RECORD] (
        [RequestId], [BorrowerConfirmedAt], [OwnerConfirmedAt], [CompletedAt],
        [DisputeStatus], [DisputeReason], [ResolvedByAdminId], [ResolutionNote], [ResolvedAt], [FinalizedByAdminId]
    ) VALUES (
        @ReqDell, DATEADD(DAY, -12, SYSUTCDATETIME()), DATEADD(DAY, -12, SYSUTCDATETIME()), DATEADD(DAY, -12, SYSUTCDATETIME()),
        N'None', NULL, NULL, NULL, NULL, NULL
    );
END

-- Scenario C: Pending Request for Sony Camera (Charlie requesting from Alice)
IF @EqSony IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [BORROWING_REQUEST] WHERE [EquipmentId] = @EqSony AND [BorrowerId] = @CharlieId AND [Status] = N'Pending')
BEGIN
    INSERT INTO [BORROWING_REQUEST] (
        [EquipmentId], [BorrowerId], [Status], [RequestedDurationDays],
        [ApprovedDurationDays], [RequestedAt], [DecidedAt], [CancelledAt]
    ) VALUES (
        @EqSony, @CharlieId, N'Pending', 3,
        NULL, DATEADD(HOUR, -2, SYSUTCDATETIME()), NULL, NULL
    );
END
GO

PRINT '=======================================================';
PRINT 'Borrowly database seeding completed successfully!';
PRINT '=======================================================';
SELECT 'Users' AS [Entity], COUNT(*) AS [TotalCount] FROM [USER]
UNION ALL
SELECT 'Categories', COUNT(*) FROM [CATEGORY]
UNION ALL
SELECT 'Equipment', COUNT(*) FROM [EQUIPMENT]
UNION ALL
SELECT 'EquipmentImages', COUNT(*) FROM [EQUIPMENT_IMAGE]
UNION ALL
SELECT 'BorrowingRequests', COUNT(*) FROM [BORROWING_REQUEST]
UNION ALL
SELECT 'HandoverRecords', COUNT(*) FROM [HANDOVER_RECORD]
UNION ALL
SELECT 'ReturnRecords', COUNT(*) FROM [RETURN_RECORD];
GO
