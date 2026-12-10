USE EventPlatForm;
GO

IF OBJECT_ID(N'dbo.PlatformAdmins', N'U') IS NULL
CREATE TABLE dbo.PlatformAdmins
(
    AdminId       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PlatformAdmins PRIMARY KEY,
    FullName      NVARCHAR(100)     NOT NULL,
    Email         NVARCHAR(150)     NOT NULL CONSTRAINT UQ_PlatformAdmins_Email UNIQUE,
    PasswordHash  NVARCHAR(300)     NOT NULL,
    CreatedOn     DATETIME2(0)      NOT NULL CONSTRAINT DF_PlatformAdmins_CreatedOn DEFAULT (GETDATE())
);
GO

IF OBJECT_ID(N'dbo.Organizations', N'U') IS NULL
CREATE TABLE dbo.Organizations
(
    OrganizationId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Organizations PRIMARY KEY,
    Name           NVARCHAR(150)     NOT NULL,
    Email          NVARCHAR(150)     NOT NULL CONSTRAINT UQ_Organizations_Email UNIQUE,
    Phone          NVARCHAR(20)      NOT NULL,
    PasswordHash   NVARCHAR(300)     NOT NULL,
    LogoUrl        NVARCHAR(300)     NULL,
    Description    NVARCHAR(1000)    NULL,
    IsActive       BIT               NOT NULL CONSTRAINT DF_Organizations_IsActive DEFAULT (1),
    CreatedOn      DATETIME2(0)      NOT NULL CONSTRAINT DF_Organizations_CreatedOn DEFAULT (GETDATE())
);
GO

IF OBJECT_ID(N'dbo.EventCategories', N'U') IS NULL
CREATE TABLE dbo.EventCategories
(
    CategoryId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_EventCategories PRIMARY KEY,
    Name       NVARCHAR(60)      NOT NULL CONSTRAINT UQ_EventCategories_Name UNIQUE,
    SortOrder  INT               NOT NULL CONSTRAINT DF_EventCategories_SortOrder DEFAULT (0)
);
GO

IF OBJECT_ID(N'dbo.Events', N'U') IS NULL
CREATE TABLE dbo.Events
(
    EventId             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Events PRIMARY KEY,
    OrganizationId      INT               NOT NULL CONSTRAINT FK_Events_Organizations REFERENCES dbo.Organizations (OrganizationId),
    CategoryId          INT               NOT NULL CONSTRAINT FK_Events_EventCategories REFERENCES dbo.EventCategories (CategoryId),
    Title               NVARCHAR(200)     NOT NULL,
    Slug                NVARCHAR(120)     NOT NULL CONSTRAINT UQ_Events_Slug UNIQUE,
    Description         NVARCHAR(4000)    NULL,
    EventDate           DATE              NOT NULL,
    StartTime           TIME(0)           NOT NULL,
    EndTime             TIME(0)           NOT NULL,
    EventStartAt        AS (CAST(EventDate AS DATETIME) + CAST(StartTime AS DATETIME)),
    EventEndAt          AS (CAST(EventDate AS DATETIME) + CAST(EndTime AS DATETIME)),
    Mode                NVARCHAR(10)      NOT NULL CONSTRAINT CK_Events_Mode CHECK (Mode IN (N'Online', N'Offline')),
    VenueName           NVARCHAR(200)     NULL,
    VenueAddress        NVARCHAR(500)     NULL,
    City                NVARCHAR(100)     NULL,
    OnlineLink          NVARCHAR(300)     NULL,
    OrganizerName       NVARCHAR(150)     NOT NULL,
    ContactEmail        NVARCHAR(150)     NOT NULL,
    ContactPhone        NVARCHAR(20)      NULL,
    BannerUrl           NVARCHAR(300)     NULL,
    LogoUrl             NVARCHAR(300)     NULL,
    PromoVideoUrl       NVARCHAR(300)     NULL,
    MaxRegistrations    INT               NOT NULL CONSTRAINT CK_Events_MaxRegistrations CHECK (MaxRegistrations > 0),
    RegistrationStart   DATETIME2(0)      NULL,
    RegistrationEnd     DATETIME2(0)      NULL,
    Status              NVARCHAR(20)      NOT NULL CONSTRAINT DF_Events_Status DEFAULT (N'Draft')
                                                   CONSTRAINT CK_Events_Status CHECK (Status IN (N'Draft', N'Published', N'Cancelled')),
    RegistrationsClosed BIT               NOT NULL CONSTRAINT DF_Events_RegistrationsClosed DEFAULT (0),
    IsTakenDown         BIT               NOT NULL CONSTRAINT DF_Events_IsTakenDown DEFAULT (0),
    IsDeleted           BIT               NOT NULL CONSTRAINT DF_Events_IsDeleted DEFAULT (0),
    CreatedOn           DATETIME2(0)      NOT NULL CONSTRAINT DF_Events_CreatedOn DEFAULT (GETDATE()),
    UpdatedOn           DATETIME2(0)      NULL,
    CONSTRAINT CK_Events_Time CHECK (EndTime > StartTime),
    CONSTRAINT CK_Events_RegistrationWindow CHECK (RegistrationStart IS NULL OR RegistrationEnd IS NULL OR RegistrationEnd > RegistrationStart)
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Events_Organization')
    CREATE INDEX IX_Events_Organization ON dbo.Events (OrganizationId, IsDeleted) INCLUDE (EventDate, Status);
GO

IF OBJECT_ID(N'dbo.EventImages', N'U') IS NULL
CREATE TABLE dbo.EventImages
(
    ImageId   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_EventImages PRIMARY KEY,
    EventId   INT               NOT NULL CONSTRAINT FK_EventImages_Events REFERENCES dbo.Events (EventId),
    ImageUrl  NVARCHAR(300)     NOT NULL,
    SortOrder INT               NOT NULL CONSTRAINT DF_EventImages_SortOrder DEFAULT (0),
    CreatedOn DATETIME2(0)      NOT NULL CONSTRAINT DF_EventImages_CreatedOn DEFAULT (GETDATE())
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_EventImages_Event')
    CREATE INDEX IX_EventImages_Event ON dbo.EventImages (EventId, SortOrder);
GO

IF OBJECT_ID(N'dbo.LandingPages', N'U') IS NULL
CREATE TABLE dbo.LandingPages
(
    EventId         INT            NOT NULL CONSTRAINT PK_LandingPages PRIMARY KEY
                                            CONSTRAINT FK_LandingPages_Events REFERENCES dbo.Events (EventId),
    TemplateKey     NVARCHAR(20)   NOT NULL CONSTRAINT DF_LandingPages_TemplateKey DEFAULT (N'classic')
                                            CONSTRAINT CK_LandingPages_TemplateKey CHECK (TemplateKey IN (N'classic', N'modern')),
    HeroHeading     NVARCHAR(200)  NULL,
    HeroSubheading  NVARCHAR(400)  NULL,
    BannerUrl       NVARCHAR(300)  NULL,
    HighlightsJson  NVARCHAR(MAX)  NULL,
    PrimaryColor    CHAR(7)        NOT NULL CONSTRAINT DF_LandingPages_PrimaryColor DEFAULT ('#4f46e5'),
    BackgroundColor CHAR(7)        NOT NULL CONSTRAINT DF_LandingPages_BackgroundColor DEFAULT ('#ffffff'),
    TextColor       CHAR(7)        NOT NULL CONSTRAINT DF_LandingPages_TextColor DEFAULT ('#1f2937'),
    FontFamily      NVARCHAR(50)   NOT NULL CONSTRAINT DF_LandingPages_FontFamily DEFAULT (N'Inter'),
    UpdatedOn       DATETIME2(0)   NULL
);
GO

IF OBJECT_ID(N'dbo.LandingSections', N'U') IS NULL
CREATE TABLE dbo.LandingSections
(
    SectionId   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LandingSections PRIMARY KEY,
    EventId     INT               NOT NULL CONSTRAINT FK_LandingSections_Events REFERENCES dbo.Events (EventId),
    SectionType NVARCHAR(20)      NOT NULL CONSTRAINT CK_LandingSections_Type
                                           CHECK (SectionType IN (N'About', N'Schedule', N'Speakers', N'Sponsors', N'Venue', N'FAQs', N'Contact', N'Gallery', N'Custom')),
    Title       NVARCHAR(150)     NOT NULL,
    IsVisible   BIT               NOT NULL CONSTRAINT DF_LandingSections_IsVisible DEFAULT (1),
    SortOrder   INT               NOT NULL,
    ContentJson NVARCHAR(MAX)     NULL CONSTRAINT CK_LandingSections_Json CHECK (ContentJson IS NULL OR ISJSON(ContentJson) = 1)
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LandingSections_Event')
    CREATE INDEX IX_LandingSections_Event ON dbo.LandingSections (EventId, SortOrder);
GO

IF OBJECT_ID(N'dbo.FormFields', N'U') IS NULL
CREATE TABLE dbo.FormFields
(
    FormFieldId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FormFields PRIMARY KEY,
    EventId     INT               NOT NULL CONSTRAINT FK_FormFields_Events REFERENCES dbo.Events (EventId),
    SystemKey   NVARCHAR(20)      NULL CONSTRAINT CK_FormFields_SystemKey CHECK (SystemKey IN (N'FullName', N'Email', N'Phone')),
    Label       NVARCHAR(150)     NOT NULL,
    FieldType   NVARCHAR(20)      NOT NULL CONSTRAINT CK_FormFields_Type
                                           CHECK (FieldType IN (N'ShortText', N'LongText', N'Email', N'Phone', N'Number', N'Dropdown', N'Radio', N'Checkbox', N'Date', N'File')),
    IsRequired  BIT               NOT NULL CONSTRAINT DF_FormFields_IsRequired DEFAULT (0),
    Placeholder NVARCHAR(200)     NULL,
    OptionsJson NVARCHAR(MAX)     NULL CONSTRAINT CK_FormFields_OptionsJson CHECK (OptionsJson IS NULL OR ISJSON(OptionsJson) = 1),
    MinLength   INT               NULL,
    MaxLength   INT               NULL,
    MinValue    DECIMAL(18,2)     NULL,
    MaxValue    DECIMAL(18,2)     NULL,
    SortOrder   INT               NOT NULL,
    IsDeleted   BIT               NOT NULL CONSTRAINT DF_FormFields_IsDeleted DEFAULT (0)
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FormFields_Event')
    CREATE INDEX IX_FormFields_Event ON dbo.FormFields (EventId, IsDeleted, SortOrder);
GO

IF OBJECT_ID(N'dbo.TicketCategories', N'U') IS NULL
CREATE TABLE dbo.TicketCategories
(
    TicketCategoryId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TicketCategories PRIMARY KEY,
    EventId          INT               NOT NULL CONSTRAINT FK_TicketCategories_Events REFERENCES dbo.Events (EventId),
    Name             NVARCHAR(100)     NOT NULL,
    Description      NVARCHAR(300)     NULL,
    Quantity         INT               NOT NULL CONSTRAINT CK_TicketCategories_Quantity CHECK (Quantity > 0),
    SortOrder        INT               NOT NULL,
    IsDeleted        BIT               NOT NULL CONSTRAINT DF_TicketCategories_IsDeleted DEFAULT (0)
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TicketCategories_Event')
    CREATE INDEX IX_TicketCategories_Event ON dbo.TicketCategories (EventId, IsDeleted);
GO

IF OBJECT_ID(N'dbo.Registrations', N'U') IS NULL
CREATE TABLE dbo.Registrations
(
    RegistrationId   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Registrations PRIMARY KEY,
    RegistrationCode NVARCHAR(20)      NOT NULL CONSTRAINT UQ_Registrations_Code UNIQUE,
    EventId          INT               NOT NULL CONSTRAINT FK_Registrations_Events REFERENCES dbo.Events (EventId),
    TicketCategoryId INT               NOT NULL CONSTRAINT FK_Registrations_TicketCategories REFERENCES dbo.TicketCategories (TicketCategoryId),
    FullName         NVARCHAR(150)     NOT NULL,
    Email            NVARCHAR(150)     NOT NULL,
    Phone            NVARCHAR(20)      NULL,
    RegisteredOn     DATETIME2(0)      NOT NULL CONSTRAINT DF_Registrations_RegisteredOn DEFAULT (GETDATE()),
    CONSTRAINT UQ_Registrations_EventEmail UNIQUE (EventId, Email)
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Registrations_Event')
    CREATE INDEX IX_Registrations_Event ON dbo.Registrations (EventId, RegisteredOn) INCLUDE (TicketCategoryId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Registrations_TicketCategory')
    CREATE INDEX IX_Registrations_TicketCategory ON dbo.Registrations (TicketCategoryId);
GO

IF OBJECT_ID(N'dbo.RegistrationAnswers', N'U') IS NULL
CREATE TABLE dbo.RegistrationAnswers
(
    AnswerId       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_RegistrationAnswers PRIMARY KEY,
    RegistrationId INT               NOT NULL CONSTRAINT FK_RegistrationAnswers_Registrations
                                              REFERENCES dbo.Registrations (RegistrationId) ON DELETE CASCADE,
    FormFieldId    INT               NOT NULL CONSTRAINT FK_RegistrationAnswers_FormFields REFERENCES dbo.FormFields (FormFieldId),
    FieldLabel     NVARCHAR(150)     NOT NULL,
    AnswerValue    NVARCHAR(MAX)     NULL
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RegistrationAnswers_Registration')
    CREATE INDEX IX_RegistrationAnswers_Registration ON dbo.RegistrationAnswers (RegistrationId);
GO

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_FormFields_Type' AND definition NOT LIKE N'%File%')
BEGIN
    ALTER TABLE dbo.FormFields DROP CONSTRAINT CK_FormFields_Type;
    ALTER TABLE dbo.FormFields ADD CONSTRAINT CK_FormFields_Type
        CHECK (FieldType IN (N'ShortText', N'LongText', N'Email', N'Phone', N'Number', N'Dropdown', N'Radio', N'Checkbox', N'Date', N'File'));
END
GO
