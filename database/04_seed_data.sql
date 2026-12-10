USE EventPlatForm;
GO

MERGE dbo.EventCategories AS target
USING (VALUES (N'Conference', 1), (N'Workshop', 2), (N'Seminar', 3), (N'Hackathon', 4), (N'Meetup', 5),
              (N'Cultural', 6), (N'Sports', 7), (N'Webinar', 8), (N'Other', 99)) AS src (Name, SortOrder)
ON target.Name = src.Name
WHEN NOT MATCHED THEN INSERT (Name, SortOrder) VALUES (src.Name, src.SortOrder);
GO

IF NOT EXISTS (SELECT 1 FROM dbo.PlatformAdmins WHERE Email = N'admin@eventhub.local')
    INSERT INTO dbo.PlatformAdmins (FullName, Email, PasswordHash)
    VALUES (N'Platform Admin', N'admin@eventhub.local',
            N'100000.rsXA1tAPWVmddUTt9mQqSg==.UBuBDPXBGEga7aZzfEps6n7bU1t9bua3f8rW2Y6oreY=');
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Organizations WHERE Email = N'demo@techclub.local')
    INSERT INTO dbo.Organizations (Name, Email, Phone, PasswordHash, Description)
    VALUES (N'Demo Tech Club', N'demo@techclub.local', N'9876543210',
            N'100000.LcipRehAPRPQ/VtRyKwkng==.a+HQcUVM8ClBCKUR3biepUrIEEqIFEF8SIhXbkTPHXQ=',
            N'A student-run technology club that hosts hackathons, workshops and meetups.');
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Events WHERE Slug = N'techfest-2027')
BEGIN
    DECLARE @OrgId INT = (SELECT OrganizationId FROM dbo.Organizations WHERE Email = N'demo@techclub.local');
    DECLARE @CatId INT = (SELECT CategoryId FROM dbo.EventCategories WHERE Name = N'Hackathon');
    DECLARE @Date DATE = DATEADD(DAY, 30, CAST(GETDATE() AS DATE));
    DECLARE @Ids TABLE (EventId INT);

    INSERT INTO @Ids
    EXEC dbo.usp_Event_Insert
        @OrganizationId = @OrgId, @CategoryId = @CatId,
        @Title = N'TechFest 2027', @Slug = N'techfest-2027',
        @Description = N'A 12-hour hackathon for students and young developers. Build, learn and win prizes.',
        @EventDate = @Date, @StartTime = '09:00', @EndTime = '21:00', @Mode = N'Offline',
        @VenueName = N'Main Auditorium, City Engineering College', @VenueAddress = N'MG Road', @City = N'Jaipur',
        @OrganizerName = N'Demo Tech Club', @ContactEmail = N'demo@techclub.local', @ContactPhone = N'9876543210',
        @MaxRegistrations = 200;

    DECLARE @EventId INT = (SELECT EventId FROM @Ids);

    UPDATE dbo.LandingPages
    SET HeroSubheading = N'Code. Create. Compete.',
        HighlightsJson = N'["12 hours of non-stop hacking","Prizes worth Rs 1,00,000","Free meals and swag"]'
    WHERE EventId = @EventId;

    UPDATE dbo.LandingSections
    SET ContentJson = N'{"items":[{"time":"09:00 AM","title":"Check-in & breakfast","description":""},{"time":"10:00 AM","title":"Hacking starts","description":"Teams of up to 4"},{"time":"08:00 PM","title":"Demos & prizes","description":""}]}'
    WHERE EventId = @EventId AND SectionType = N'Schedule';

    UPDATE dbo.LandingSections
    SET ContentJson = N'{"items":[{"question":"Who can participate?","answer":"Any student or developer above 16 years."},{"question":"Is it free?","answer":"Yes, registration is completely free."}]}'
    WHERE EventId = @EventId AND SectionType = N'FAQs';

    UPDATE dbo.LandingSections
    SET ContentJson = N'{"text":"Write to demo@techclub.local or call 9876543210."}'
    WHERE EventId = @EventId AND SectionType = N'Contact';

    INSERT INTO dbo.FormFields (EventId, Label, FieldType, IsRequired, Placeholder, OptionsJson, SortOrder)
    VALUES (@EventId, N'College / University', N'ShortText', 1, N'Your college name', N'[]', 4),
           (@EventId, N'Year of Study', N'Dropdown', 0, NULL, N'["1st year","2nd year","3rd year","4th year","Graduated"]', 5);

    UPDATE dbo.TicketCategories SET Quantity = 150 WHERE EventId = @EventId AND Name = N'General';

    INSERT INTO dbo.TicketCategories (EventId, Name, Description, Quantity, SortOrder)
    VALUES (@EventId, N'Student Pass', N'Valid college ID required at entry', 40, 2),
           (@EventId, N'VIP', N'Front-row seating and mentor sessions', 10, 3);

    UPDATE dbo.Events SET Status = N'Published' WHERE EventId = @EventId;
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Organizations WHERE Email = N'events@greenvalley.local')
    INSERT INTO dbo.Organizations (Name, Email, Phone, PasswordHash, Description)
    VALUES (N'Green Valley Foundation', N'events@greenvalley.local', N'9123456780',
            N'100000.LcipRehAPRPQ/VtRyKwkng==.a+HQcUVM8ClBCKUR3biepUrIEEqIFEF8SIhXbkTPHXQ=',
            N'A non-profit that runs community, health and environment programs.');
GO

DECLARE @Samples TABLE
(
    Slug NVARCHAR(120), Title NVARCHAR(200), OrgEmail NVARCHAR(150), Category NVARCHAR(60),
    DaysFromNow INT, StartTime TIME(0), EndTime TIME(0), Mode NVARCHAR(10),
    VenueName NVARCHAR(200), City NVARCHAR(100), OnlineLink NVARCHAR(300),
    MaxRegistrations INT, Publish BIT, Description NVARCHAR(4000)
);

INSERT INTO @Samples VALUES
 (N'cloud-workshop-2027', N'Cloud Computing Workshop', N'demo@techclub.local', N'Workshop', 12, '10:00', '16:00', N'Offline',
  N'Seminar Hall B, Tech Park', N'Pune', NULL, 80, 1,
  N'A hands-on full-day workshop on deploying apps to the cloud. Laptops required.'),
 (N'ai-webinar-2027', N'Intro to AI Webinar', N'demo@techclub.local', N'Webinar', 8, '18:00', '19:30', N'Online',
  NULL, NULL, N'https://meet.example.com/ai-intro', 300, 1,
  N'A beginner friendly live session on what AI can and cannot do, with Q&A.'),
 (N'startup-meetup-2027', N'Startup Founders Meetup', N'demo@techclub.local', N'Meetup', 20, '17:00', '20:00', N'Offline',
  N'Co-Work Hub, 2nd Floor', N'Bengaluru', NULL, 60, 1,
  N'An evening of networking, lightning talks and pitch feedback for early stage founders.'),
 (N'design-seminar-2027', N'UI/UX Design Seminar (Draft)', N'demo@techclub.local', N'Seminar', 45, '11:00', '15:00', N'Offline',
  N'Design Studio, Park Street', N'Kolkata', NULL, 100, 0,
  N'Draft event: not published yet, so it does not appear on the public side.'),
 (N'tree-plantation-2027', N'Tree Plantation Drive', N'events@greenvalley.local', N'Other', 15, '07:00', '11:00', N'Offline',
  N'Riverside Park Gate 2', N'Jaipur', NULL, 150, 1,
  N'Join us to plant 500 saplings along the riverside. Gloves and water are provided.'),
 (N'health-camp-2027', N'Free Health Check-up Camp', N'events@greenvalley.local', N'Other', 25, '09:00', '14:00', N'Offline',
  N'Community Centre, Sector 9', N'Jaipur', NULL, 200, 1,
  N'Free general check-up, eye test and blood pressure screening for everyone.');

DECLARE @Slug NVARCHAR(120), @Title NVARCHAR(200), @OrgEmail NVARCHAR(150), @Category NVARCHAR(60),
        @Days INT, @Start TIME(0), @End TIME(0), @Mode NVARCHAR(10), @Venue NVARCHAR(200), @City NVARCHAR(100),
        @Link NVARCHAR(300), @Max INT, @Publish BIT, @Desc NVARCHAR(4000);

DECLARE sample_cursor CURSOR LOCAL FAST_FORWARD FOR
    SELECT Slug, Title, OrgEmail, Category, DaysFromNow, StartTime, EndTime, Mode, VenueName, City, OnlineLink,
           MaxRegistrations, Publish, Description
    FROM @Samples;

OPEN sample_cursor;
FETCH NEXT FROM sample_cursor INTO @Slug, @Title, @OrgEmail, @Category, @Days, @Start, @End, @Mode, @Venue, @City,
                                    @Link, @Max, @Publish, @Desc;

WHILE @@FETCH_STATUS = 0
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.Events WHERE Slug = @Slug)
    BEGIN
        DECLARE @OrgId INT = (SELECT OrganizationId FROM dbo.Organizations WHERE Email = @OrgEmail);
        DECLARE @CatId INT = (SELECT CategoryId FROM dbo.EventCategories WHERE Name = @Category);
        DECLARE @EventDate DATE = DATEADD(DAY, @Days, CAST(GETDATE() AS DATE));
        DECLARE @NewIds TABLE (EventId INT);
        DELETE FROM @NewIds;

        INSERT INTO @NewIds
        EXEC dbo.usp_Event_Insert
            @OrganizationId = @OrgId, @CategoryId = @CatId, @Title = @Title, @Slug = @Slug, @Description = @Desc,
            @EventDate = @EventDate, @StartTime = @Start, @EndTime = @End, @Mode = @Mode,
            @VenueName = @Venue, @City = @City, @OnlineLink = @Link,
            @OrganizerName = N'Event Team', @ContactEmail = @OrgEmail, @ContactPhone = N'9876543210',
            @MaxRegistrations = @Max;

        DECLARE @NewEventId INT = (SELECT TOP 1 EventId FROM @NewIds);

        UPDATE dbo.TicketCategories SET Quantity = @Max * 6 / 10 WHERE EventId = @NewEventId AND Name = N'General';
        INSERT INTO dbo.TicketCategories (EventId, Name, Description, Quantity, SortOrder)
        VALUES (@NewEventId, N'Student', N'Valid ID card required', @Max * 3 / 10, 2),
               (@NewEventId, N'Premium', N'Reserved seat', @Max / 10, 3);

        UPDATE dbo.LandingPages
        SET HeroSubheading = @Title, HighlightsJson = N'["Free entry","Certificate for all participants","Limited seats"]'
        WHERE EventId = @NewEventId;

        IF @Publish = 1
            UPDATE dbo.Events SET Status = N'Published' WHERE EventId = @NewEventId;
    END

    FETCH NEXT FROM sample_cursor INTO @Slug, @Title, @OrgEmail, @Category, @Days, @Start, @End, @Mode, @Venue, @City,
                                        @Link, @Max, @Publish, @Desc;
END

CLOSE sample_cursor;
DEALLOCATE sample_cursor;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Events WHERE Slug = N'code-sprint-2026')
BEGIN
    DECLARE @PastOrg INT = (SELECT OrganizationId FROM dbo.Organizations WHERE Email = N'demo@techclub.local');
    DECLARE @PastCat INT = (SELECT CategoryId FROM dbo.EventCategories WHERE Name = N'Hackathon');
    DECLARE @PastDate DATE = DATEADD(DAY, -40, CAST(GETDATE() AS DATE));
    DECLARE @PastIds TABLE (EventId INT);

    INSERT INTO @PastIds
    EXEC dbo.usp_Event_Insert
        @OrganizationId = @PastOrg, @CategoryId = @PastCat, @Title = N'Code Sprint 2026', @Slug = N'code-sprint-2026',
        @Description = N'Our previous 6-hour coding sprint. Thank you to everyone who joined!',
        @EventDate = @PastDate, @StartTime = '10:00', @EndTime = '16:00', @Mode = N'Offline',
        @VenueName = N'Computer Lab 3', @City = N'Jaipur', @OrganizerName = N'Demo Tech Club',
        @ContactEmail = N'demo@techclub.local', @MaxRegistrations = 50;

    UPDATE dbo.Events SET Status = N'Published' WHERE EventId = (SELECT TOP 1 EventId FROM @PastIds);
END
GO

DECLARE @People TABLE (Code NVARCHAR(20), Slug NVARCHAR(120), Ticket NVARCHAR(100), FullName NVARCHAR(150), Email NVARCHAR(150), Phone NVARCHAR(20));

INSERT INTO @People VALUES
 (N'EP-SEED0001', N'techfest-2027',       N'General',      N'Aarav Sharma',   N'aarav.sharma@example.com',   N'9810011001'),
 (N'EP-SEED0002', N'techfest-2027',       N'Student Pass', N'Diya Patel',     N'diya.patel@example.com',     N'9810011002'),
 (N'EP-SEED0003', N'techfest-2027',       N'Student Pass', N'Rohan Mehta',    N'rohan.mehta@example.com',    N'9810011003'),
 (N'EP-SEED0004', N'techfest-2027',       N'VIP',          N'Ananya Iyer',    N'ananya.iyer@example.com',    N'9810011004'),
 (N'EP-SEED0005', N'techfest-2027',       N'General',      N'Kabir Singh',    N'kabir.singh@example.com',    N'9810011005'),
 (N'EP-SEED0006', N'techfest-2027',       N'General',      N'Meera Nair',     N'meera.nair@example.com',     N'9810011006'),
 (N'EP-SEED0007', N'ai-webinar-2027',     N'General',      N'Vikram Rao',     N'vikram.rao@example.com',     N'9810011007'),
 (N'EP-SEED0008', N'ai-webinar-2027',     N'Student',      N'Sana Khan',      N'sana.khan@example.com',      N'9810011008'),
 (N'EP-SEED0009', N'cloud-workshop-2027', N'General',      N'Ishaan Gupta',   N'ishaan.gupta@example.com',   N'9810011009'),
 (N'EP-SEED0010', N'tree-plantation-2027',N'General',      N'Neha Verma',     N'neha.verma@example.com',     N'9810011010');

DECLARE @Code NVARCHAR(20), @PSlug NVARCHAR(120), @Ticket NVARCHAR(100), @Name NVARCHAR(150), @Mail NVARCHAR(150), @Tel NVARCHAR(20);

DECLARE people_cursor CURSOR LOCAL FAST_FORWARD FOR SELECT Code, Slug, Ticket, FullName, Email, Phone FROM @People;
OPEN people_cursor;
FETCH NEXT FROM people_cursor INTO @Code, @PSlug, @Ticket, @Name, @Mail, @Tel;

WHILE @@FETCH_STATUS = 0
BEGIN
    DECLARE @PEventId INT = (SELECT EventId FROM dbo.Events WHERE Slug = @PSlug);
    DECLARE @PTicketId INT = (SELECT TicketCategoryId FROM dbo.TicketCategories
                              WHERE EventId = @PEventId AND Name = @Ticket AND IsDeleted = 0);

    IF @PEventId IS NOT NULL AND @PTicketId IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM dbo.Registrations WHERE RegistrationCode = @Code)
       AND NOT EXISTS (SELECT 1 FROM dbo.Registrations WHERE EventId = @PEventId AND Email = @Mail)
    BEGIN

        DECLARE @Answers NVARCHAR(MAX) = N'[]';
        IF @PSlug = N'techfest-2027'
            SET @Answers = (
                SELECT f.FormFieldId AS formFieldId,
                       CASE f.Label WHEN N'College / University' THEN N'City Engineering College' ELSE N'3rd year' END AS [value]
                FROM dbo.FormFields f
                WHERE f.EventId = @PEventId AND f.SystemKey IS NULL AND f.IsDeleted = 0
                FOR JSON PATH);

        EXEC dbo.usp_Registration_Insert
            @EventId = @PEventId, @TicketCategoryId = @PTicketId, @RegistrationCode = @Code,
            @FullName = @Name, @Email = @Mail, @Phone = @Tel, @AnswersJson = @Answers;
    END

    FETCH NEXT FROM people_cursor INTO @Code, @PSlug, @Ticket, @Name, @Mail, @Tel;
END

CLOSE people_cursor;
DEALLOCATE people_cursor;
GO

DECLARE @OldEvent INT = (SELECT EventId FROM dbo.Events WHERE Slug = N'code-sprint-2026');
IF @OldEvent IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Registrations WHERE EventId = @OldEvent)
BEGIN
    DECLARE @OldTicket INT = (SELECT TOP 1 TicketCategoryId FROM dbo.TicketCategories WHERE EventId = @OldEvent);
    INSERT INTO dbo.Registrations (RegistrationCode, EventId, TicketCategoryId, FullName, Email, Phone, RegisteredOn)
    VALUES (N'EP-SEED0011', @OldEvent, @OldTicket, N'Priya Joshi',  N'priya.joshi@example.com',  N'9810011011', DATEADD(DAY, -60, GETDATE())),
           (N'EP-SEED0012', @OldEvent, @OldTicket, N'Arjun Reddy',  N'arjun.reddy@example.com',  N'9810011012', DATEADD(DAY, -55, GETDATE())),
           (N'EP-SEED0013', @OldEvent, @OldTicket, N'Tanvi Desai',  N'tanvi.desai@example.com',  N'9810011013', DATEADD(DAY, -50, GETDATE()));
END
GO
