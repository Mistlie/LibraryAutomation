IF DB_ID(N'LibraryAutomationDb') IS NOT NULL
BEGIN
    ALTER DATABASE LibraryAutomationDb SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE LibraryAutomationDb;
END
GO

CREATE DATABASE LibraryAutomationDb;
GO

USE LibraryAutomationDb;
GO

CREATE TABLE dbo.Roles
(
    RoleId      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Roles PRIMARY KEY,
    Name        NVARCHAR(50) NOT NULL,
    Description NVARCHAR(200) NULL,
    CONSTRAINT UQ_Roles_Name UNIQUE (Name)
);
GO

CREATE TABLE dbo.Users
(
    UserId        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    Login         NVARCHAR(100) NOT NULL,
    PasswordHash  NVARCHAR(500) NOT NULL,
    Email         NVARCHAR(256) NOT NULL,
    FirstName     NVARCHAR(100) NOT NULL,
    LastName      NVARCHAR(100) NOT NULL,
    MiddleName    NVARCHAR(100) NULL,
    RoleId        INT NOT NULL,
    Status        NVARCHAR(20) NOT NULL CONSTRAINT DF_Users_Status DEFAULT (N'Active'),
    CreatedAt     DATETIME2(0) NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt     DATETIME2(0) NULL,
    LastLoginAt   DATETIME2(0) NULL,
    CONSTRAINT UQ_Users_Login UNIQUE (Login),
    CONSTRAINT UQ_Users_Email UNIQUE (Email),
    CONSTRAINT CK_Users_Status CHECK (Status IN (N'Active', N'Blocked', N'Deleted'))
);
GO

ALTER TABLE dbo.Users
ADD CONSTRAINT FK_Users_Roles
FOREIGN KEY (RoleId) REFERENCES dbo.Roles(RoleId);
GO

CREATE TABLE dbo.Authors
(
    AuthorId   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Authors PRIMARY KEY,
    FullName   NVARCHAR(200) NOT NULL,
    CONSTRAINT UQ_Authors_FullName UNIQUE (FullName)
);
GO

CREATE TABLE dbo.Genres
(
    GenreId    INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Genres PRIMARY KEY,
    Name       NVARCHAR(100) NOT NULL,
    CONSTRAINT UQ_Genres_Name UNIQUE (Name)
);
GO

CREATE TABLE dbo.Books
(
    BookId        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Books PRIMARY KEY,
    Title         NVARCHAR(300) NOT NULL,
    Description   NVARCHAR(MAX) NULL,
    YearPublished  SMALLINT NULL,
    AuthorId      INT NOT NULL,
    GenreId       INT NOT NULL,
    ISBN          NVARCHAR(20) NULL,
    CreatedAt     DATETIME2(0) NOT NULL CONSTRAINT DF_Books_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt     DATETIME2(0) NULL,
    CONSTRAINT CK_Books_YearPublished CHECK (YearPublished IS NULL OR (YearPublished BETWEEN 1000 AND YEAR(GETDATE()) + 1)),
    CONSTRAINT UQ_Books_Title_Author UNIQUE (Title, AuthorId)
);
GO

ALTER TABLE dbo.Books
ADD CONSTRAINT FK_Books_Authors
FOREIGN KEY (AuthorId) REFERENCES dbo.Authors(AuthorId);
GO

ALTER TABLE dbo.Books
ADD CONSTRAINT FK_Books_Genres
FOREIGN KEY (GenreId) REFERENCES dbo.Genres(GenreId);
GO

CREATE TABLE dbo.BookCopies
(
    BookCopyId      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_BookCopies PRIMARY KEY,
    BookId          INT NOT NULL,
    InventoryNumber NVARCHAR(50) NOT NULL,
    Status          NVARCHAR(20) NOT NULL CONSTRAINT DF_BookCopies_Status DEFAULT (N'Available'),
    AcquisitionDate DATE NULL,
    Notes           NVARCHAR(500) NULL,
    CreatedAt       DATETIME2(0) NOT NULL CONSTRAINT DF_BookCopies_CreatedAt DEFAULT (SYSDATETIME()),
    UpdatedAt       DATETIME2(0) NULL,
    CONSTRAINT UQ_BookCopies_InventoryNumber UNIQUE (InventoryNumber),
    CONSTRAINT CK_BookCopies_Status CHECK (Status IN (N'Available', N'Reserved', N'Issued', N'Lost', N'WrittenOff'))
);
GO

ALTER TABLE dbo.BookCopies
ADD CONSTRAINT FK_BookCopies_Books
FOREIGN KEY (BookId) REFERENCES dbo.Books(BookId);
GO

CREATE TABLE dbo.Loans
(
    LoanId             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Loans PRIMARY KEY,
    BookCopyId         INT NOT NULL,
    UserId             INT NOT NULL,
    IssuedByUserId     INT NOT NULL,
    ReturnedByUserId   INT NULL,
    IssuedAt           DATETIME2(0) NOT NULL CONSTRAINT DF_Loans_IssuedAt DEFAULT (SYSDATETIME()),
    DueDate            DATETIME2(0) NOT NULL,
    ReturnedAt         DATETIME2(0) NULL,
    Status             NVARCHAR(20) NOT NULL CONSTRAINT DF_Loans_Status DEFAULT (N'Active'),
    Comment            NVARCHAR(500) NULL,
    CONSTRAINT CK_Loans_Status CHECK (Status IN (N'Active', N'Returned', N'Overdue', N'Cancelled'))
);
GO

ALTER TABLE dbo.Loans
ADD CONSTRAINT FK_Loans_BookCopies
FOREIGN KEY (BookCopyId) REFERENCES dbo.BookCopies(BookCopyId);
GO

ALTER TABLE dbo.Loans
ADD CONSTRAINT FK_Loans_User
FOREIGN KEY (UserId) REFERENCES dbo.Users(UserId);
GO

ALTER TABLE dbo.Loans
ADD CONSTRAINT FK_Loans_IssuedByUser
FOREIGN KEY (IssuedByUserId) REFERENCES dbo.Users(UserId);
GO

ALTER TABLE dbo.Loans
ADD CONSTRAINT FK_Loans_ReturnedByUser
FOREIGN KEY (ReturnedByUserId) REFERENCES dbo.Users(UserId);
GO

CREATE UNIQUE INDEX UX_Loans_ActiveBookCopy
ON dbo.Loans(BookCopyId)
WHERE ReturnedAt IS NULL AND Status IN (N'Active', N'Overdue');
GO

CREATE INDEX IX_Loans_UserId ON dbo.Loans(UserId);
GO
CREATE INDEX IX_Loans_BookCopyId ON dbo.Loans(BookCopyId);
GO

CREATE TABLE dbo.Reservations
(
    ReservationId      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Reservations PRIMARY KEY,
    BookId             INT NOT NULL,
    UserId             INT NOT NULL,
    ReservedAt         DATETIME2(0) NOT NULL CONSTRAINT DF_Reservations_ReservedAt DEFAULT (SYSDATETIME()),
    ExpiresAt          DATETIME2(0) NULL,
    Status             NVARCHAR(20) NOT NULL CONSTRAINT DF_Reservations_Status DEFAULT (N'Active'),
    FulfilledAt        DATETIME2(0) NULL,
    CancelledAt        DATETIME2(0) NULL,
    ProcessedByUserId  INT NULL,
    Comment            NVARCHAR(500) NULL,
    CONSTRAINT CK_Reservations_Status CHECK (Status IN (N'Active', N'Fulfilled', N'Cancelled', N'Expired'))
);
GO

ALTER TABLE dbo.Reservations
ADD CONSTRAINT FK_Reservations_Books
FOREIGN KEY (BookId) REFERENCES dbo.Books(BookId);
GO

ALTER TABLE dbo.Reservations
ADD CONSTRAINT FK_Reservations_User
FOREIGN KEY (UserId) REFERENCES dbo.Users(UserId);
GO

ALTER TABLE dbo.Reservations
ADD CONSTRAINT FK_Reservations_ProcessedByUser
FOREIGN KEY (ProcessedByUserId) REFERENCES dbo.Users(UserId);
GO

CREATE UNIQUE INDEX UX_Reservations_User_Book_Active
ON dbo.Reservations(UserId, BookId)
WHERE Status = N'Active';
GO

CREATE INDEX IX_Reservations_BookId ON dbo.Reservations(BookId);
GO
CREATE INDEX IX_Reservations_UserId ON dbo.Reservations(UserId);
GO

CREATE TABLE dbo.OperationLogs
(
    OperationLogId  BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_OperationLogs PRIMARY KEY,
    UserId          INT NULL,
    OperationType   NVARCHAR(50) NOT NULL,
    EntityName      NVARCHAR(50) NOT NULL,
    EntityId        NVARCHAR(50) NULL,
    Description     NVARCHAR(1000) NOT NULL,
    CreatedAt       DATETIME2(0) NOT NULL CONSTRAINT DF_OperationLogs_CreatedAt DEFAULT (SYSDATETIME()),
);
GO

ALTER TABLE dbo.OperationLogs
ADD CONSTRAINT FK_OperationLogs_User
FOREIGN KEY (UserId) REFERENCES dbo.Users(UserId);
GO

CREATE INDEX IX_OperationLogs_UserId ON dbo.OperationLogs(UserId);
GO
CREATE INDEX IX_OperationLogs_CreatedAt ON dbo.OperationLogs(CreatedAt);
GO

CREATE VIEW dbo.vw_BookAvailability
AS
SELECT
    b.BookId,
    b.Title,
    a.FullName AS Author,
    g.Name     AS Genre,
    b.YearPublished,
    COUNT(bc.BookCopyId) AS TotalCopies,
    SUM(CASE WHEN bc.Status = N'Available' THEN 1 ELSE 0 END) AS AvailableCopies,
    SUM(CASE WHEN bc.Status = N'Issued' THEN 1 ELSE 0 END) AS IssuedCopies,
    SUM(CASE WHEN bc.Status = N'Reserved' THEN 1 ELSE 0 END) AS ReservedCopies
FROM dbo.Books b
JOIN dbo.Authors a ON a.AuthorId = b.AuthorId
JOIN dbo.Genres g ON g.GenreId = b.GenreId
LEFT JOIN dbo.BookCopies bc ON bc.BookId = b.BookId
GROUP BY b.BookId, b.Title, a.FullName, g.Name, b.YearPublished;
GO

CREATE VIEW dbo.vw_ActiveLoans
AS
SELECT
    l.LoanId,
    l.BookCopyId,
    bc.InventoryNumber,
    b.BookId,
    b.Title,
    u.UserId,
    CONCAT(u.LastName, N' ', u.FirstName, COALESCE(N' ' + u.MiddleName, N'')) AS ReaderName,
    l.IssuedAt,
    l.DueDate,
    l.Status
FROM dbo.Loans l
JOIN dbo.BookCopies bc ON bc.BookCopyId = l.BookCopyId
JOIN dbo.Books b ON b.BookId = bc.BookId
JOIN dbo.Users u ON u.UserId = l.UserId
WHERE l.ReturnedAt IS NULL AND l.Status IN (N'Active', N'Overdue');
GO