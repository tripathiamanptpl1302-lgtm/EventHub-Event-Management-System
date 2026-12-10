USE EventPlatForm;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Organization_Insert
    @Name         NVARCHAR(150),
    @Email        NVARCHAR(150),
    @Phone        NVARCHAR(20),
    @PasswordHash NVARCHAR(300),
    @LogoUrl      NVARCHAR(300)  = NULL,
    @Description  NVARCHAR(1000) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM dbo.Organizations WHERE Email = @Email)
        THROW 50001, 'An organization with this email is already registered.', 1;

    INSERT INTO dbo.Organizations (Name, Email, Phone, PasswordHash, LogoUrl, Description)
    VALUES (@Name, @Email, @Phone, @PasswordHash, @LogoUrl, @Description);

    SELECT CAST(SCOPE_IDENTITY() AS INT);
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Organization_GetByEmail
    @Email NVARCHAR(150)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT OrganizationId, Name, Email, Phone, PasswordHash, LogoUrl, Description, IsActive, CreatedOn
    FROM dbo.Organizations
    WHERE Email = @Email;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Organization_GetById
    @OrganizationId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT OrganizationId, Name, Email, Phone, LogoUrl, Description, IsActive, CreatedOn
    FROM dbo.Organizations
    WHERE OrganizationId = @OrganizationId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Organization_SetActive
    @OrganizationId INT,
    @IsActive       BIT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Organizations SET IsActive = @IsActive WHERE OrganizationId = @OrganizationId;
    IF @@ROWCOUNT = 0
        THROW 50404, 'Organization not found.', 1;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Admin_GetByEmail
    @Email NVARCHAR(150)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT AdminId, FullName, Email, PasswordHash
    FROM dbo.PlatformAdmins
    WHERE Email = @Email;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Admin_GetOverview
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        (SELECT COUNT(*) FROM dbo.Organizations)                                          AS TotalOrganizations,
        (SELECT COUNT(*) FROM dbo.Organizations WHERE IsActive = 1)                       AS ActiveOrganizations,
        (SELECT COUNT(*) FROM dbo.Events WHERE IsDeleted = 0)                             AS TotalEvents,
        (SELECT COUNT(*) FROM dbo.Events WHERE IsDeleted = 0 AND Status = N'Published')   AS PublishedEvents,
        (SELECT COUNT(*) FROM dbo.Registrations)                                          AS TotalRegistrations;

    SELECT o.OrganizationId, o.Name, o.Email, o.Phone, o.LogoUrl, o.IsActive, o.CreatedOn,
           (SELECT COUNT(*) FROM dbo.Events e WHERE e.OrganizationId = o.OrganizationId AND e.IsDeleted = 0) AS EventCount,
           (SELECT COUNT(*) FROM dbo.Registrations r
                INNER JOIN dbo.Events e ON e.EventId = r.EventId
            WHERE e.OrganizationId = o.OrganizationId) AS RegistrationCount
    FROM dbo.Organizations o
    ORDER BY o.CreatedOn DESC;

    SELECT e.EventId, e.OrganizationId, e.Title, e.Slug, e.EventDate, e.StartTime, e.EndTime,
           e.Status, e.IsTakenDown, e.MaxRegistrations, o.Name AS OrganizationName,
           (SELECT COUNT(*) FROM dbo.Registrations r WHERE r.EventId = e.EventId) AS TotalRegistrations
    FROM dbo.Events e
    INNER JOIN dbo.Organizations o ON o.OrganizationId = e.OrganizationId
    WHERE e.IsDeleted = 0
    ORDER BY e.EventDate DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_EventCategory_GetAll
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CategoryId, Name FROM dbo.EventCategories ORDER BY SortOrder, Name;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Event_SlugExists
    @Slug           NVARCHAR(120),
    @ExcludeEventId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CAST(CASE WHEN EXISTS (
        SELECT 1 FROM dbo.Events WHERE Slug = @Slug AND (@ExcludeEventId IS NULL OR EventId <> @ExcludeEventId)
    ) THEN 1 ELSE 0 END AS BIT);
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Event_Insert
    @OrganizationId    INT,
    @CategoryId        INT,
    @Title             NVARCHAR(200),
    @Slug              NVARCHAR(120),
    @Description       NVARCHAR(4000) = NULL,
    @EventDate         DATE,
    @StartTime         TIME(0),
    @EndTime           TIME(0),
    @Mode              NVARCHAR(10),
    @VenueName         NVARCHAR(200)  = NULL,
    @VenueAddress      NVARCHAR(500)  = NULL,
    @City              NVARCHAR(100)  = NULL,
    @OnlineLink        NVARCHAR(300)  = NULL,
    @OrganizerName     NVARCHAR(150),
    @ContactEmail      NVARCHAR(150),
    @ContactPhone      NVARCHAR(20)   = NULL,
    @BannerUrl         NVARCHAR(300)  = NULL,
    @LogoUrl           NVARCHAR(300)  = NULL,
    @PromoVideoUrl     NVARCHAR(300)  = NULL,
    @MaxRegistrations  INT,
    @RegistrationStart DATETIME2(0)   = NULL,
    @RegistrationEnd   DATETIME2(0)   = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.EventCategories WHERE CategoryId = @CategoryId)
        THROW 50010, 'Please choose a valid category.', 1;

    IF EXISTS (SELECT 1 FROM dbo.Events WHERE Slug = @Slug)
        THROW 50011, 'This public link is already taken. Please choose another one.', 1;

    BEGIN TRANSACTION;

    INSERT INTO dbo.Events
        (OrganizationId, CategoryId, Title, Slug, Description, EventDate, StartTime, EndTime, Mode,
         VenueName, VenueAddress, City, OnlineLink, OrganizerName, ContactEmail, ContactPhone,
         BannerUrl, LogoUrl, PromoVideoUrl, MaxRegistrations, RegistrationStart, RegistrationEnd)
    VALUES
        (@OrganizationId, @CategoryId, @Title, @Slug, @Description, @EventDate, @StartTime, @EndTime, @Mode,
         @VenueName, @VenueAddress, @City, @OnlineLink, @OrganizerName, @ContactEmail, @ContactPhone,
         @BannerUrl, @LogoUrl, @PromoVideoUrl, @MaxRegistrations, @RegistrationStart, @RegistrationEnd);

    DECLARE @EventId INT = CAST(SCOPE_IDENTITY() AS INT);
    DECLARE @AboutJson NVARCHAR(MAX) = (SELECT ISNULL(@Description, N'') AS [text] FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);

    INSERT INTO dbo.LandingPages (EventId, HeroHeading, HighlightsJson)
    VALUES (@EventId, @Title, N'[]');

    INSERT INTO dbo.LandingSections (EventId, SectionType, Title, IsVisible, SortOrder, ContentJson)
    VALUES (@EventId, N'About',    N'About the Event',     1, 1, @AboutJson),
           (@EventId, N'Schedule', N'Event Schedule',      1, 2, N'{"items":[]}'),
           (@EventId, N'Speakers', N'Speakers & Guests',   1, 3, N'{"items":[]}'),
           (@EventId, N'Sponsors', N'Sponsors',            1, 4, N'{"items":[]}'),
           (@EventId, N'Venue',    N'Venue Details',       1, 5, N'{"text":"","mapUrl":""}'),
           (@EventId, N'FAQs',     N'FAQs',                1, 6, N'{"items":[]}'),
           (@EventId, N'Contact',  N'Contact Information', 1, 7, N'{"text":""}');

    INSERT INTO dbo.FormFields (EventId, SystemKey, Label, FieldType, IsRequired, Placeholder, OptionsJson, SortOrder)
    VALUES (@EventId, N'FullName', N'Full Name',     N'ShortText', 1, N'Your full name',         N'[]', 1),
           (@EventId, N'Email',    N'Email Address', N'Email',     1, N'you@example.com',        N'[]', 2),
           (@EventId, N'Phone',    N'Phone Number',  N'Phone',     1, N'10-digit mobile number', N'[]', 3);

    INSERT INTO dbo.TicketCategories (EventId, Name, Description, Quantity, SortOrder)
    VALUES (@EventId, N'General', N'General admission', @MaxRegistrations, 1);

    COMMIT TRANSACTION;

    SELECT @EventId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Event_Update
    @EventId           INT,
    @OrganizationId    INT,
    @CategoryId        INT,
    @Title             NVARCHAR(200),
    @Description       NVARCHAR(4000) = NULL,
    @EventDate         DATE,
    @StartTime         TIME(0),
    @EndTime           TIME(0),
    @Mode              NVARCHAR(10),
    @VenueName         NVARCHAR(200)  = NULL,
    @VenueAddress      NVARCHAR(500)  = NULL,
    @City              NVARCHAR(100)  = NULL,
    @OnlineLink        NVARCHAR(300)  = NULL,
    @OrganizerName     NVARCHAR(150),
    @ContactEmail      NVARCHAR(150),
    @ContactPhone      NVARCHAR(20)   = NULL,
    @BannerUrl         NVARCHAR(300)  = NULL,
    @LogoUrl           NVARCHAR(300)  = NULL,
    @PromoVideoUrl     NVARCHAR(300)  = NULL,
    @MaxRegistrations  INT,
    @RegistrationStart DATETIME2(0)   = NULL,
    @RegistrationEnd   DATETIME2(0)   = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Events WHERE EventId = @EventId AND OrganizationId = @OrganizationId AND IsDeleted = 0)
        THROW 50404, 'Event not found.', 1;

    IF NOT EXISTS (SELECT 1 FROM dbo.EventCategories WHERE CategoryId = @CategoryId)
        THROW 50010, 'Please choose a valid category.', 1;

    IF @MaxRegistrations < (SELECT COUNT(*) FROM dbo.Registrations WHERE EventId = @EventId)
        THROW 50012, 'Maximum registrations cannot be lower than the registrations already received.', 1;

    UPDATE dbo.Events
    SET CategoryId = @CategoryId, Title = @Title, Description = @Description,
        EventDate = @EventDate, StartTime = @StartTime, EndTime = @EndTime, Mode = @Mode,
        VenueName = @VenueName, VenueAddress = @VenueAddress, City = @City, OnlineLink = @OnlineLink,
        OrganizerName = @OrganizerName, ContactEmail = @ContactEmail, ContactPhone = @ContactPhone,
        BannerUrl = @BannerUrl, LogoUrl = @LogoUrl, PromoVideoUrl = @PromoVideoUrl,
        MaxRegistrations = @MaxRegistrations, RegistrationStart = @RegistrationStart, RegistrationEnd = @RegistrationEnd,
        UpdatedOn = GETDATE()
    WHERE EventId = @EventId AND OrganizationId = @OrganizationId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Event_UpdateSlug
    @EventId        INT,
    @OrganizationId INT,
    @Slug           NVARCHAR(120)
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Events WHERE EventId = @EventId AND OrganizationId = @OrganizationId AND IsDeleted = 0)
        THROW 50404, 'Event not found.', 1;

    IF EXISTS (SELECT 1 FROM dbo.Events WHERE Slug = @Slug AND EventId <> @EventId)
        THROW 50011, 'This public link is already taken. Please choose another one.', 1;

    UPDATE dbo.Events SET Slug = @Slug, UpdatedOn = GETDATE() WHERE EventId = @EventId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Event_GetByIdForOrganization
    @EventId        INT,
    @OrganizationId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT e.*, c.Name AS CategoryName,
           (SELECT COUNT(*) FROM dbo.Registrations r WHERE r.EventId = e.EventId) AS TotalRegistrations
    FROM dbo.Events e
    INNER JOIN dbo.EventCategories c ON c.CategoryId = e.CategoryId
    WHERE e.EventId = @EventId AND e.OrganizationId = @OrganizationId AND e.IsDeleted = 0;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Event_GetByOrganization
    @OrganizationId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT e.*, c.Name AS CategoryName,
           (SELECT COUNT(*) FROM dbo.Registrations r WHERE r.EventId = e.EventId) AS TotalRegistrations
    FROM dbo.Events e
    INNER JOIN dbo.EventCategories c ON c.CategoryId = e.CategoryId
    WHERE e.OrganizationId = @OrganizationId AND e.IsDeleted = 0
    ORDER BY e.EventDate DESC, e.StartTime DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Event_ChangeStatus
    @EventId        INT,
    @OrganizationId INT,
    @Action         NVARCHAR(30)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Status NVARCHAR(20), @TakenDown BIT;

    SELECT @Status = Status, @TakenDown = IsTakenDown
    FROM dbo.Events
    WHERE EventId = @EventId AND OrganizationId = @OrganizationId AND IsDeleted = 0;

    IF @Status IS NULL
        THROW 50404, 'Event not found.', 1;

    IF @Action = N'Publish'
    BEGIN
        IF @Status = N'Cancelled'
            THROW 50020, 'A cancelled event cannot be published.', 1;
        IF @TakenDown = 1
            THROW 50021, 'This event was taken down by the platform admin and cannot be published.', 1;
        IF NOT EXISTS (SELECT 1 FROM dbo.TicketCategories WHERE EventId = @EventId AND IsDeleted = 0)
            THROW 50022, 'Add at least one ticket category before publishing.', 1;

        UPDATE dbo.Events SET Status = N'Published', UpdatedOn = GETDATE() WHERE EventId = @EventId;
    END
    ELSE IF @Action = N'Unpublish'
    BEGIN
        IF @Status <> N'Published'
            THROW 50023, 'Only a published event can be unpublished.', 1;

        UPDATE dbo.Events SET Status = N'Draft', UpdatedOn = GETDATE() WHERE EventId = @EventId;
    END
    ELSE IF @Action = N'CloseRegistrations'
    BEGIN
        UPDATE dbo.Events SET RegistrationsClosed = 1, UpdatedOn = GETDATE() WHERE EventId = @EventId;
    END
    ELSE IF @Action = N'OpenRegistrations'
    BEGIN
        IF @Status = N'Cancelled'
            THROW 50024, 'Registrations cannot be reopened for a cancelled event.', 1;

        UPDATE dbo.Events SET RegistrationsClosed = 0, UpdatedOn = GETDATE() WHERE EventId = @EventId;
    END
    ELSE IF @Action = N'Cancel'
    BEGIN
        UPDATE dbo.Events SET Status = N'Cancelled', RegistrationsClosed = 1, UpdatedOn = GETDATE() WHERE EventId = @EventId;
    END
    ELSE
        THROW 50025, 'Unknown action.', 1;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Event_Delete
    @EventId        INT,
    @OrganizationId INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Events
    SET IsDeleted = 1, Status = N'Cancelled', RegistrationsClosed = 1, UpdatedOn = GETDATE()
    WHERE EventId = @EventId AND OrganizationId = @OrganizationId AND IsDeleted = 0;

    IF @@ROWCOUNT = 0
        THROW 50404, 'Event not found.', 1;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Event_SetTakenDown
    @EventId     INT,
    @IsTakenDown BIT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Events SET IsTakenDown = @IsTakenDown, UpdatedOn = GETDATE()
    WHERE EventId = @EventId AND IsDeleted = 0;

    IF @@ROWCOUNT = 0
        THROW 50404, 'Event not found.', 1;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Event_GetPageData
    @Slug           NVARCHAR(120) = NULL,
    @EventId        INT           = NULL,
    @OrganizationId INT           = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Id INT;

    IF @Slug IS NOT NULL
        SELECT @Id = e.EventId
        FROM dbo.Events e
        INNER JOIN dbo.Organizations o ON o.OrganizationId = e.OrganizationId
        WHERE e.Slug = @Slug AND e.IsDeleted = 0 AND e.IsTakenDown = 0 AND o.IsActive = 1
          AND e.Status IN (N'Published', N'Cancelled');
    ELSE
        SELECT @Id = EventId
        FROM dbo.Events
        WHERE EventId = @EventId AND OrganizationId = @OrganizationId AND IsDeleted = 0;

    SELECT e.*, c.Name AS CategoryName, o.Name AS OrganizationName, o.LogoUrl AS OrganizationLogoUrl,
           (SELECT COUNT(*) FROM dbo.Registrations r WHERE r.EventId = e.EventId) AS TotalRegistrations
    FROM dbo.Events e
    INNER JOIN dbo.EventCategories c ON c.CategoryId = e.CategoryId
    INNER JOIN dbo.Organizations o ON o.OrganizationId = e.OrganizationId
    WHERE e.EventId = @Id;

    SELECT EventId, TemplateKey, HeroHeading, HeroSubheading, BannerUrl, HighlightsJson,
           PrimaryColor, BackgroundColor, TextColor, FontFamily
    FROM dbo.LandingPages WHERE EventId = @Id;

    SELECT SectionId, SectionType, Title, IsVisible, SortOrder, ContentJson
    FROM dbo.LandingSections WHERE EventId = @Id
    ORDER BY SortOrder, SectionId;

    SELECT FormFieldId, SystemKey, Label, FieldType, IsRequired, Placeholder, OptionsJson,
           MinLength, MaxLength, MinValue, MaxValue, SortOrder
    FROM dbo.FormFields WHERE EventId = @Id AND IsDeleted = 0
    ORDER BY SortOrder, FormFieldId;

    SELECT t.TicketCategoryId, t.Name, t.Description, t.Quantity, t.SortOrder,
           (SELECT COUNT(*) FROM dbo.Registrations r WHERE r.TicketCategoryId = t.TicketCategoryId) AS Sold
    FROM dbo.TicketCategories t
    WHERE t.EventId = @Id AND t.IsDeleted = 0
    ORDER BY t.SortOrder, t.TicketCategoryId;

    SELECT ImageId, ImageUrl
    FROM dbo.EventImages
    WHERE EventId = @Id
    ORDER BY SortOrder, ImageId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_EventImage_GetByEvent
    @EventId        INT,
    @OrganizationId INT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Events WHERE EventId = @EventId AND OrganizationId = @OrganizationId AND IsDeleted = 0)
        THROW 50404, 'Event not found.', 1;

    SELECT ImageId, ImageUrl FROM dbo.EventImages WHERE EventId = @EventId ORDER BY SortOrder, ImageId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_EventImage_Add
    @EventId        INT,
    @OrganizationId INT,
    @ImageUrl       NVARCHAR(300)
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Events WHERE EventId = @EventId AND OrganizationId = @OrganizationId AND IsDeleted = 0)
        THROW 50404, 'Event not found.', 1;

    IF (SELECT COUNT(*) FROM dbo.EventImages WHERE EventId = @EventId) >= 10
        THROW 50040, 'An event can have at most 10 photos.', 1;

    INSERT INTO dbo.EventImages (EventId, ImageUrl, SortOrder)
    VALUES (@EventId, @ImageUrl, (SELECT ISNULL(MAX(SortOrder), 0) + 1 FROM dbo.EventImages WHERE EventId = @EventId));

    SELECT CAST(SCOPE_IDENTITY() AS INT);
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_EventImage_Delete
    @ImageId        INT,
    @EventId        INT,
    @OrganizationId INT
AS
BEGIN
    SET NOCOUNT ON;

    DELETE i
    FROM dbo.EventImages i
    INNER JOIN dbo.Events e ON e.EventId = i.EventId
    WHERE i.ImageId = @ImageId AND i.EventId = @EventId AND e.OrganizationId = @OrganizationId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Event_GetStats
    @EventId        INT,
    @OrganizationId INT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Events WHERE EventId = @EventId AND OrganizationId = @OrganizationId AND IsDeleted = 0)
        THROW 50404, 'Event not found.', 1;

    SELECT (SELECT COUNT(*) FROM dbo.Registrations WHERE EventId = @EventId) AS TotalRegistrations,
           e.MaxRegistrations
    FROM dbo.Events e WHERE e.EventId = @EventId;

    SELECT t.TicketCategoryId, t.Name, t.Quantity,
           (SELECT COUNT(*) FROM dbo.Registrations r WHERE r.TicketCategoryId = t.TicketCategoryId) AS Sold
    FROM dbo.TicketCategories t
    WHERE t.EventId = @EventId AND t.IsDeleted = 0
    ORDER BY t.SortOrder;

    SELECT CAST(RegisteredOn AS DATE) AS [Day], COUNT(*) AS [Count]
    FROM dbo.Registrations
    WHERE EventId = @EventId
    GROUP BY CAST(RegisteredOn AS DATE)
    ORDER BY [Day];
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Landing_Get
    @EventId        INT,
    @OrganizationId INT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Events WHERE EventId = @EventId AND OrganizationId = @OrganizationId AND IsDeleted = 0)
        THROW 50404, 'Event not found.', 1;

    SELECT EventId, TemplateKey, HeroHeading, HeroSubheading, BannerUrl, HighlightsJson,
           PrimaryColor, BackgroundColor, TextColor, FontFamily
    FROM dbo.LandingPages WHERE EventId = @EventId;

    SELECT SectionId, SectionType, Title, IsVisible, SortOrder, ContentJson
    FROM dbo.LandingSections WHERE EventId = @EventId
    ORDER BY SortOrder, SectionId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Landing_Save
    @EventId         INT,
    @OrganizationId  INT,
    @TemplateKey     NVARCHAR(20),
    @HeroHeading     NVARCHAR(200) = NULL,
    @HeroSubheading  NVARCHAR(400) = NULL,
    @BannerUrl       NVARCHAR(300) = NULL,
    @HighlightsJson  NVARCHAR(MAX) = NULL,
    @PrimaryColor    CHAR(7),
    @BackgroundColor CHAR(7),
    @TextColor       CHAR(7),
    @FontFamily      NVARCHAR(50),
    @SectionsJson    NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Events WHERE EventId = @EventId AND OrganizationId = @OrganizationId AND IsDeleted = 0)
        THROW 50404, 'Event not found.', 1;

    BEGIN TRANSACTION;

    UPDATE dbo.LandingPages
    SET TemplateKey = @TemplateKey, HeroHeading = @HeroHeading, HeroSubheading = @HeroSubheading,
        BannerUrl = @BannerUrl, HighlightsJson = @HighlightsJson, PrimaryColor = @PrimaryColor,
        BackgroundColor = @BackgroundColor, TextColor = @TextColor, FontFamily = @FontFamily,
        UpdatedOn = GETDATE()
    WHERE EventId = @EventId;

    IF @@ROWCOUNT = 0
        INSERT INTO dbo.LandingPages
            (EventId, TemplateKey, HeroHeading, HeroSubheading, BannerUrl, HighlightsJson,
             PrimaryColor, BackgroundColor, TextColor, FontFamily, UpdatedOn)
        VALUES
            (@EventId, @TemplateKey, @HeroHeading, @HeroSubheading, @BannerUrl, @HighlightsJson,
             @PrimaryColor, @BackgroundColor, @TextColor, @FontFamily, GETDATE());

    DELETE FROM dbo.LandingSections WHERE EventId = @EventId;

    INSERT INTO dbo.LandingSections (EventId, SectionType, Title, IsVisible, SortOrder, ContentJson)
    SELECT @EventId, s.SectionType, s.Title, s.IsVisible, s.SortOrder, s.ContentJson
    FROM OPENJSON(@SectionsJson)
    WITH (
        SectionType NVARCHAR(20)  '$.sectionType',
        Title       NVARCHAR(150) '$.title',
        IsVisible   BIT           '$.isVisible',
        SortOrder   INT           '$.sortOrder',
        ContentJson NVARCHAR(MAX) '$.content' AS JSON
    ) s;

    COMMIT TRANSACTION;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_FormField_GetByEvent
    @EventId        INT,
    @OrganizationId INT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Events WHERE EventId = @EventId AND OrganizationId = @OrganizationId AND IsDeleted = 0)
        THROW 50404, 'Event not found.', 1;

    SELECT FormFieldId, SystemKey, Label, FieldType, IsRequired, Placeholder, OptionsJson,
           MinLength, MaxLength, MinValue, MaxValue, SortOrder
    FROM dbo.FormFields
    WHERE EventId = @EventId AND IsDeleted = 0
    ORDER BY SortOrder, FormFieldId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_FormField_SaveAll
    @EventId        INT,
    @OrganizationId INT,
    @FieldsJson     NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Events WHERE EventId = @EventId AND OrganizationId = @OrganizationId AND IsDeleted = 0)
        THROW 50404, 'Event not found.', 1;

    DECLARE @Fields TABLE
    (
        FormFieldId INT, Label NVARCHAR(150), FieldType NVARCHAR(20), IsRequired BIT, Placeholder NVARCHAR(200),
        OptionsJson NVARCHAR(MAX), MinLength INT, MaxLength INT, MinValue DECIMAL(18,2), MaxValue DECIMAL(18,2), SortOrder INT
    );

    INSERT INTO @Fields
    SELECT ISNULL(FormFieldId, 0), Label, FieldType, ISNULL(IsRequired, 0), Placeholder,
           ISNULL(OptionsJson, N'[]'), MinLength, MaxLength, MinValue, MaxValue, SortOrder
    FROM OPENJSON(@FieldsJson)
    WITH (
        FormFieldId INT           '$.formFieldId',
        Label       NVARCHAR(150) '$.label',
        FieldType   NVARCHAR(20)  '$.fieldType',
        IsRequired  BIT           '$.isRequired',
        Placeholder NVARCHAR(200) '$.placeholder',
        OptionsJson NVARCHAR(MAX) '$.options' AS JSON,
        MinLength   INT           '$.minLength',
        MaxLength   INT           '$.maxLength',
        MinValue    DECIMAL(18,2) '$.minValue',
        MaxValue    DECIMAL(18,2) '$.maxValue',
        SortOrder   INT           '$.sortOrder'
    );

    BEGIN TRANSACTION;

    UPDATE f SET IsDeleted = 1
    FROM dbo.FormFields f
    WHERE f.EventId = @EventId AND f.IsDeleted = 0 AND f.SystemKey IS NULL
      AND NOT EXISTS (SELECT 1 FROM @Fields x WHERE x.FormFieldId = f.FormFieldId);

    UPDATE f
    SET Label       = CASE WHEN f.SystemKey IS NULL THEN x.Label ELSE f.Label END,
        FieldType   = CASE WHEN f.SystemKey IS NULL THEN x.FieldType ELSE f.FieldType END,
        IsRequired  = CASE WHEN f.SystemKey IN (N'FullName', N'Email') THEN 1 ELSE x.IsRequired END,
        Placeholder = x.Placeholder,
        OptionsJson = x.OptionsJson,
        MinLength   = x.MinLength,
        MaxLength   = x.MaxLength,
        MinValue    = x.MinValue,
        MaxValue    = x.MaxValue,
        SortOrder   = x.SortOrder
    FROM dbo.FormFields f
    INNER JOIN @Fields x ON x.FormFieldId = f.FormFieldId
    WHERE f.EventId = @EventId AND f.IsDeleted = 0;

    INSERT INTO dbo.FormFields
        (EventId, SystemKey, Label, FieldType, IsRequired, Placeholder, OptionsJson, MinLength, MaxLength, MinValue, MaxValue, SortOrder)
    SELECT @EventId, NULL, x.Label, x.FieldType, x.IsRequired, x.Placeholder, x.OptionsJson,
           x.MinLength, x.MaxLength, x.MinValue, x.MaxValue, x.SortOrder
    FROM @Fields x
    WHERE x.FormFieldId = 0;

    COMMIT TRANSACTION;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_TicketCategory_GetByEvent
    @EventId        INT,
    @OrganizationId INT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Events WHERE EventId = @EventId AND OrganizationId = @OrganizationId AND IsDeleted = 0)
        THROW 50404, 'Event not found.', 1;

    SELECT t.TicketCategoryId, t.Name, t.Description, t.Quantity, t.SortOrder,
           (SELECT COUNT(*) FROM dbo.Registrations r WHERE r.TicketCategoryId = t.TicketCategoryId) AS Sold
    FROM dbo.TicketCategories t
    WHERE t.EventId = @EventId AND t.IsDeleted = 0
    ORDER BY t.SortOrder, t.TicketCategoryId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_TicketCategory_SaveAll
    @EventId        INT,
    @OrganizationId INT,
    @CategoriesJson NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Events WHERE EventId = @EventId AND OrganizationId = @OrganizationId AND IsDeleted = 0)
        THROW 50404, 'Event not found.', 1;

    DECLARE @Items TABLE (TicketCategoryId INT, Name NVARCHAR(100), Description NVARCHAR(300), Quantity INT, SortOrder INT);

    INSERT INTO @Items
    SELECT ISNULL(TicketCategoryId, 0), Name, Description, Quantity, SortOrder
    FROM OPENJSON(@CategoriesJson)
    WITH (
        TicketCategoryId INT           '$.ticketCategoryId',
        Name             NVARCHAR(100) '$.name',
        Description      NVARCHAR(300) '$.description',
        Quantity         INT           '$.quantity',
        SortOrder        INT           '$.sortOrder'
    );

    BEGIN TRANSACTION;

    DECLARE @Dummy INT;
    SELECT @Dummy = EventId FROM dbo.Events WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId;

    IF EXISTS (
        SELECT 1
        FROM dbo.TicketCategories t
        WHERE t.EventId = @EventId AND t.IsDeleted = 0
          AND NOT EXISTS (SELECT 1 FROM @Items x WHERE x.TicketCategoryId = t.TicketCategoryId)
          AND EXISTS (SELECT 1 FROM dbo.Registrations r WHERE r.TicketCategoryId = t.TicketCategoryId))
        THROW 50030, 'A ticket category that already has registrations cannot be removed.', 1;

    IF EXISTS (
        SELECT 1
        FROM @Items x
        INNER JOIN dbo.TicketCategories t ON t.TicketCategoryId = x.TicketCategoryId AND t.EventId = @EventId
        WHERE x.Quantity < (SELECT COUNT(*) FROM dbo.Registrations r WHERE r.TicketCategoryId = t.TicketCategoryId))
        THROW 50031, 'Quantity cannot be lower than the number of registrations already received for that category.', 1;

    UPDATE t SET IsDeleted = 1
    FROM dbo.TicketCategories t
    WHERE t.EventId = @EventId AND t.IsDeleted = 0
      AND NOT EXISTS (SELECT 1 FROM @Items x WHERE x.TicketCategoryId = t.TicketCategoryId);

    UPDATE t
    SET Name = x.Name, Description = x.Description, Quantity = x.Quantity, SortOrder = x.SortOrder
    FROM dbo.TicketCategories t
    INNER JOIN @Items x ON x.TicketCategoryId = t.TicketCategoryId
    WHERE t.EventId = @EventId AND t.IsDeleted = 0;

    INSERT INTO dbo.TicketCategories (EventId, Name, Description, Quantity, SortOrder)
    SELECT @EventId, x.Name, x.Description, x.Quantity, x.SortOrder
    FROM @Items x
    WHERE x.TicketCategoryId = 0;

    COMMIT TRANSACTION;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Registration_Insert
    @EventId          INT,
    @TicketCategoryId INT,
    @RegistrationCode NVARCHAR(20),
    @FullName         NVARCHAR(150),
    @Email            NVARCHAR(150),
    @Phone            NVARCHAR(20)  = NULL,
    @AnswersJson      NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now DATETIME2(0) = GETDATE();
    DECLARE @Status NVARCHAR(20), @Closed BIT, @TakenDown BIT, @Max INT,
            @RegStart DATETIME2(0), @RegEnd DATETIME2(0), @EventEnd DATETIME2(0);

    BEGIN TRANSACTION;

    SELECT @Status = e.Status, @Closed = e.RegistrationsClosed, @TakenDown = e.IsTakenDown,
           @Max = e.MaxRegistrations, @RegStart = e.RegistrationStart, @RegEnd = e.RegistrationEnd,
           @EventEnd = e.EventEndAt
    FROM dbo.Events e WITH (UPDLOCK, HOLDLOCK)
    INNER JOIN dbo.Organizations o ON o.OrganizationId = e.OrganizationId
    WHERE e.EventId = @EventId AND e.IsDeleted = 0 AND o.IsActive = 1;

    IF @Status IS NULL
        THROW 50404, 'Event not found.', 1;
    IF @Status <> N'Published' OR @TakenDown = 1
        THROW 51001, 'This event is not accepting registrations.', 1;
    IF @Closed = 1
        THROW 51002, 'Registrations for this event are closed.', 1;
    IF @RegStart IS NOT NULL AND @Now < @RegStart
        THROW 51003, 'Registrations have not opened yet.', 1;
    IF @Now > ISNULL(@RegEnd, @EventEnd)
        THROW 51004, 'Registrations for this event have ended.', 1;

    DECLARE @CategoryQuantity INT =
        (SELECT Quantity FROM dbo.TicketCategories
         WHERE TicketCategoryId = @TicketCategoryId AND EventId = @EventId AND IsDeleted = 0);

    IF @CategoryQuantity IS NULL
        THROW 51005, 'Please choose a valid ticket category.', 1;
    IF EXISTS (SELECT 1 FROM dbo.Registrations WHERE EventId = @EventId AND Email = @Email)
        THROW 51006, 'This email address is already registered for this event.', 1;
    IF (SELECT COUNT(*) FROM dbo.Registrations WHERE EventId = @EventId) >= @Max
        THROW 51007, 'Sorry, this event is full.', 1;
    IF (SELECT COUNT(*) FROM dbo.Registrations WHERE TicketCategoryId = @TicketCategoryId) >= @CategoryQuantity
        THROW 51008, 'Sorry, this ticket category is sold out. Please choose another one.', 1;

    INSERT INTO dbo.Registrations (RegistrationCode, EventId, TicketCategoryId, FullName, Email, Phone)
    VALUES (@RegistrationCode, @EventId, @TicketCategoryId, @FullName, @Email, @Phone);

    DECLARE @RegistrationId INT = CAST(SCOPE_IDENTITY() AS INT);

    INSERT INTO dbo.RegistrationAnswers (RegistrationId, FormFieldId, FieldLabel, AnswerValue)
    SELECT @RegistrationId, a.FormFieldId, f.Label, a.AnswerValue
    FROM OPENJSON(@AnswersJson)
    WITH (
        FormFieldId INT           '$.formFieldId',
        AnswerValue NVARCHAR(MAX) '$.value'
    ) a
    INNER JOIN dbo.FormFields f
        ON f.FormFieldId = a.FormFieldId AND f.EventId = @EventId AND f.IsDeleted = 0 AND f.SystemKey IS NULL;

    COMMIT TRANSACTION;

    SELECT @RegistrationId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Registration_Search
    @EventId          INT,
    @OrganizationId   INT,
    @Search           NVARCHAR(150) = NULL,
    @TicketCategoryId INT           = NULL,
    @FromDate         DATE          = NULL,
    @ToDate           DATE          = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Events WHERE EventId = @EventId AND OrganizationId = @OrganizationId AND IsDeleted = 0)
        THROW 50404, 'Event not found.', 1;

    SELECT r.RegistrationId, r.RegistrationCode, r.EventId, r.TicketCategoryId, t.Name AS TicketCategoryName,
           r.FullName, r.Email, r.Phone, r.RegisteredOn
    FROM dbo.Registrations r
    INNER JOIN dbo.TicketCategories t ON t.TicketCategoryId = r.TicketCategoryId
    WHERE r.EventId = @EventId
      AND (@Search IS NULL
           OR r.FullName LIKE N'%' + @Search + N'%'
           OR r.Email    LIKE N'%' + @Search + N'%'
           OR r.Phone    LIKE N'%' + @Search + N'%')
      AND (@TicketCategoryId IS NULL OR r.TicketCategoryId = @TicketCategoryId)
      AND (@FromDate IS NULL OR r.RegisteredOn >= @FromDate)
      AND (@ToDate   IS NULL OR r.RegisteredOn < DATEADD(DAY, 1, CAST(@ToDate AS DATETIME2(0))))
    ORDER BY r.RegisteredOn DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Registration_GetDetails
    @RegistrationId INT,
    @OrganizationId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT r.RegistrationId, r.RegistrationCode, r.EventId, r.TicketCategoryId, t.Name AS TicketCategoryName,
           r.FullName, r.Email, r.Phone, r.RegisteredOn, e.Title AS EventTitle
    FROM dbo.Registrations r
    INNER JOIN dbo.Events e ON e.EventId = r.EventId
    INNER JOIN dbo.TicketCategories t ON t.TicketCategoryId = r.TicketCategoryId
    WHERE r.RegistrationId = @RegistrationId AND e.OrganizationId = @OrganizationId;

    SELECT a.RegistrationId, a.FormFieldId, a.FieldLabel, a.AnswerValue, f.FieldType
    FROM dbo.RegistrationAnswers a
    INNER JOIN dbo.Registrations r ON r.RegistrationId = a.RegistrationId
    INNER JOIN dbo.Events e ON e.EventId = r.EventId
    LEFT JOIN dbo.FormFields f ON f.FormFieldId = a.FormFieldId
    WHERE a.RegistrationId = @RegistrationId AND e.OrganizationId = @OrganizationId
    ORDER BY ISNULL(f.SortOrder, 9999), a.AnswerId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Registration_GetAnswersByEvent
    @EventId        INT,
    @OrganizationId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT a.RegistrationId, a.FormFieldId, a.FieldLabel, a.AnswerValue
    FROM dbo.RegistrationAnswers a
    INNER JOIN dbo.Registrations r ON r.RegistrationId = a.RegistrationId
    INNER JOIN dbo.Events e ON e.EventId = r.EventId
    WHERE r.EventId = @EventId AND e.OrganizationId = @OrganizationId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Registration_GetByCode
    @RegistrationCode NVARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT r.RegistrationId, r.RegistrationCode, r.FullName, r.Email, r.Phone, r.RegisteredOn,
           t.Name AS TicketCategoryName, e.EventId, e.Title AS EventTitle, e.Slug AS EventSlug,
           e.EventDate, e.StartTime, e.EndTime, e.Mode, e.VenueName, e.VenueAddress, e.City, e.OnlineLink,
           o.Name AS OrganizationName
    FROM dbo.Registrations r
    INNER JOIN dbo.Events e ON e.EventId = r.EventId
    INNER JOIN dbo.TicketCategories t ON t.TicketCategoryId = r.TicketCategoryId
    INNER JOIN dbo.Organizations o ON o.OrganizationId = e.OrganizationId
    WHERE r.RegistrationCode = @RegistrationCode AND e.IsDeleted = 0;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Dashboard_GetOrganizationSummary
    @OrganizationId INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Now DATETIME = GETDATE();

    SELECT
        (SELECT COUNT(*) FROM dbo.Events WHERE OrganizationId = @OrganizationId AND IsDeleted = 0) AS TotalEvents,
        (SELECT COUNT(*) FROM dbo.Events
          WHERE OrganizationId = @OrganizationId AND IsDeleted = 0 AND IsTakenDown = 0
            AND Status = N'Published' AND EventEndAt >= @Now) AS ActiveEvents,
        (SELECT COUNT(*) FROM dbo.Registrations r
            INNER JOIN dbo.Events e ON e.EventId = r.EventId
          WHERE e.OrganizationId = @OrganizationId AND e.IsDeleted = 0) AS TotalRegistrations;

    SELECT TOP (10) e.EventId, e.Title, e.Slug, e.EventDate, e.StartTime, e.Status, e.MaxRegistrations,
           (SELECT COUNT(*) FROM dbo.Registrations r WHERE r.EventId = e.EventId) AS TotalRegistrations
    FROM dbo.Events e
    WHERE e.OrganizationId = @OrganizationId AND e.IsDeleted = 0 AND e.EventEndAt >= @Now
    ORDER BY e.EventStartAt;

    SELECT TOP (10) e.EventId, e.Title, e.Slug, e.EventDate, e.StartTime, e.Status, e.MaxRegistrations,
           (SELECT COUNT(*) FROM dbo.Registrations r WHERE r.EventId = e.EventId) AS TotalRegistrations
    FROM dbo.Events e
    WHERE e.OrganizationId = @OrganizationId AND e.IsDeleted = 0 AND e.EventEndAt < @Now
    ORDER BY e.EventStartAt DESC;

    SELECT TOP (10) r.RegistrationId, r.RegistrationCode, r.EventId, r.FullName, r.Email, r.RegisteredOn,
           e.Title AS EventTitle, t.Name AS TicketCategoryName
    FROM dbo.Registrations r
    INNER JOIN dbo.Events e ON e.EventId = r.EventId
    INNER JOIN dbo.TicketCategories t ON t.TicketCategoryId = r.TicketCategoryId
    WHERE e.OrganizationId = @OrganizationId AND e.IsDeleted = 0
    ORDER BY r.RegisteredOn DESC, r.RegistrationId DESC;
END
GO
