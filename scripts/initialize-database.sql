-- Create ReadInTracker Database and Schema
-- This script initializes the database for the ReadInTracker API

-- Create database if it does not exist
IF DB_ID('ReadInTracker') IS NULL
BEGIN
    CREATE DATABASE ReadInTracker;
END
GO

USE ReadInTracker;
GO

-- Create Personnel table
IF OBJECT_ID('dbo.Personnel', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Personnel
    (
        Id INT PRIMARY KEY IDENTITY(1,1),
        user_id NVARCHAR(450),
        Name NVARCHAR(MAX) NOT NULL,
        Rank NVARCHAR(MAX),
        ClearanceLevel NVARCHAR(MAX) NOT NULL,
        Organization NVARCHAR(MAX) NOT NULL,
        EmailAddress NVARCHAR(450),
        Phone NVARCHAR(MAX),
        CountryCode NVARCHAR(MAX),
        CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        IsActive BIT NOT NULL DEFAULT 1
    );

    -- Create unique index on EmailAddress and user_id combination
    CREATE UNIQUE INDEX IX_Personnel_Email_UserId ON dbo.Personnel(EmailAddress, user_id);
END
GO

-- Create Project table
IF OBJECT_ID('dbo.Project', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Project
    (
        Id INT PRIMARY KEY IDENTITY(1,1),
        Name NVARCHAR(MAX) NOT NULL,
        CodeWord NVARCHAR(MAX) NOT NULL,
        ClassificationLevel NVARCHAR(MAX) NOT NULL,
        Description NVARCHAR(MAX) NOT NULL,
        CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        IsActive BIT NOT NULL DEFAULT 1
    );
END
GO

-- Create ReadIn table
IF OBJECT_ID('dbo.ReadIn', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ReadIn
    (
        Id INT PRIMARY KEY IDENTITY(1,1),
        PersonnelId INT NOT NULL,
        ProjectId INT NOT NULL,
        ReadInDate DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        ReadOutDate DATETIME2,
        AuthorizedBy NVARCHAR(MAX) NOT NULL,
        Notes NVARCHAR(MAX) NOT NULL,
        FOREIGN KEY (PersonnelId) REFERENCES dbo.Personnel(Id) ON DELETE NO ACTION,
        FOREIGN KEY (ProjectId) REFERENCES dbo.Project(Id) ON DELETE NO ACTION
    );
END
GO

-- Create AuditLog table
IF OBJECT_ID('dbo.AuditLog', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.AuditLog
    (
        Id INT PRIMARY KEY IDENTITY(1,1),
        Action NVARCHAR(MAX) NOT NULL,
        EntityType NVARCHAR(MAX) NOT NULL,
        EntityId INT NOT NULL,
        PerformedBy NVARCHAR(MAX) NOT NULL,
        Timestamp DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        Details NVARCHAR(MAX) NOT NULL
    );
END
GO

-- Create ChatMessage table
IF OBJECT_ID('dbo.ChatMessage', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChatMessage
    (
        Id INT PRIMARY KEY IDENTITY(1,1),
        ProjectId INT NOT NULL,
        PersonnelId INT NOT NULL,
        Message NVARCHAR(MAX) NOT NULL,
        SentAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        FOREIGN KEY (ProjectId) REFERENCES dbo.Project(Id) ON DELETE CASCADE,
        FOREIGN KEY (PersonnelId) REFERENCES dbo.Personnel(Id) ON DELETE NO ACTION
    );
END
GO

-- Create indexes for better query performance
IF NOT EXISTS (SELECT *
FROM sys.indexes
WHERE name = 'IX_ReadIn_PersonnelId' AND object_id = OBJECT_ID('dbo.ReadIn'))
BEGIN
    CREATE INDEX IX_ReadIn_PersonnelId ON dbo.ReadIn(PersonnelId);
END
GO

IF NOT EXISTS (SELECT *
FROM sys.indexes
WHERE name = 'IX_ReadIn_ProjectId' AND object_id = OBJECT_ID('dbo.ReadIn'))
BEGIN
    CREATE INDEX IX_ReadIn_ProjectId ON dbo.ReadIn(ProjectId);
END
GO

IF NOT EXISTS (SELECT *
FROM sys.indexes
WHERE name = 'IX_ChatMessage_ProjectId' AND object_id = OBJECT_ID('dbo.ChatMessage'))
BEGIN
    CREATE INDEX IX_ChatMessage_ProjectId ON dbo.ChatMessage(ProjectId);
END
GO

IF NOT EXISTS (SELECT *
FROM sys.indexes
WHERE name = 'IX_ChatMessage_PersonnelId' AND object_id = OBJECT_ID('dbo.ChatMessage'))
BEGIN
    CREATE INDEX IX_ChatMessage_PersonnelId ON dbo.ChatMessage(PersonnelId);
END
GO

PRINT 'Database initialization completed successfully.';
