using EventPlatform.Models.Constants;
using EventPlatform.Models.Entities;
using EventPlatform.Services.Validation;
using Xunit;

namespace EventPlatform.Tests;

public class FormAnswerValidatorTests
{
    private static readonly List<FormField> Fields = new()
    {
        new() { FormFieldId = 1, SystemKey = SystemFieldKeys.FullName, Label = "Full Name", FieldType = FieldTypes.ShortText, IsRequired = true },
        new() { FormFieldId = 2, SystemKey = SystemFieldKeys.Email, Label = "Email", FieldType = FieldTypes.Email, IsRequired = true },
        new() { FormFieldId = 3, Label = "Age", FieldType = FieldTypes.Number, MinValue = 16, MaxValue = 60 },
        new() { FormFieldId = 4, Label = "Year", FieldType = FieldTypes.Dropdown, Options = new() { "1st", "2nd" } },
        new() { FormFieldId = 5, Label = "Interests", FieldType = FieldTypes.Checkbox, Options = new() { "AI", "Web", "Cloud" } },
        new() { FormFieldId = 6, Label = "Phone", FieldType = FieldTypes.Phone }
    };

    private static Dictionary<int, string?> ValidAnswers() => new()
    {
        [1] = "Asha Verma",
        [2] = "asha@example.com",
        [3] = "21",
        [4] = "2nd",
        [5] = "AI; Cloud",
        [6] = "+91 98765-43210"
    };

    [Fact]
    public void ValidAnswers_HaveNoErrors()
    {
        Assert.Empty(FormAnswerValidator.Validate(Fields, ValidAnswers()));
    }

    [Fact]
    public void MissingRequiredField_IsReported()
    {
        var answers = ValidAnswers();
        answers[1] = "   ";
        var errors = FormAnswerValidator.Validate(Fields, answers);
        Assert.Contains("1", errors.Keys);
    }

    [Theory]
    [InlineData(2, "not-an-email")]
    [InlineData(3, "15")]
    [InlineData(3, "abc")]
    [InlineData(4, "3rd")]
    [InlineData(5, "AI; Blockchain")]
    [InlineData(6, "12")]
    public void InvalidValue_IsReported(int fieldId, string value)
    {
        var answers = ValidAnswers();
        answers[fieldId] = value;
        var errors = FormAnswerValidator.Validate(Fields, answers);
        Assert.Contains(fieldId.ToString(), errors.Keys);
    }

    [Fact]
    public void OptionalEmptyField_IsAllowed()
    {
        var answers = ValidAnswers();
        answers.Remove(3);
        Assert.Empty(FormAnswerValidator.Validate(Fields, answers));
    }

    private const string GoodKey = "e7/0123456789abcdef0123456789abcdef.pdf";

    [Theory]
    [InlineData(GoodKey, 7, true)]
    [InlineData("e7/0123456789abcdef0123456789abcdef.docx", 7, true)]
    [InlineData(GoodKey, 8, false)]
    [InlineData("e7/../../appsettings.json", 7, false)]
    [InlineData("e7/0123456789abcdef0123456789abcdef.exe", 7, false)]
    [InlineData("https://evil.example/x.pdf", 7, false)]
    [InlineData("", 7, false)]
    [InlineData(null, 7, false)]
    public void IsValidFileKey_OnlyAcceptsKeysOfThisEvent(string? key, int eventId, bool expected)
    {
        Assert.Equal(expected, FormAnswerValidator.IsValidFileKey(key, eventId));
    }

    [Fact]
    public void FileField_RejectsForeignKey_AcceptsOwnKey()
    {
        var fields = new List<FormField>
        {
            new() { FormFieldId = 9, Label = "Resume", FieldType = FieldTypes.File, IsRequired = true }
        };

        Assert.Empty(FormAnswerValidator.Validate(fields, new Dictionary<int, string?> { [9] = GoodKey }, 7));
        Assert.Contains("9", FormAnswerValidator.Validate(fields, new Dictionary<int, string?> { [9] = GoodKey }, 8).Keys);
        Assert.Contains("9", FormAnswerValidator.Validate(fields, new Dictionary<int, string?>(), 7).Keys);
    }
}

public class RegistrationStateCalculatorTests
{
    private static readonly DateTime Now = new(2027, 1, 10, 12, 0, 0);

    private static Event PublishedEvent() => new()
    {
        Status = EventStatus.Published,
        MaxRegistrations = 100,
        TotalRegistrations = 10,
        EventEndAt = Now.AddDays(5)
    };

    private static List<TicketCategory> Categories() => new()
    {
        new() { TicketCategoryId = 1, Name = "General", Quantity = 50, Sold = 8 },
        new() { TicketCategoryId = 2, Name = "VIP", Quantity = 2, Sold = 2 }
    };

    [Fact]
    public void OpenEvent_ShowsRemainingSeats()
    {
        var categories = Categories();
        var state = RegistrationStateCalculator.Calculate(PublishedEvent(), categories, Now);

        Assert.True(state.IsOpen);
        Assert.Equal(42, state.SeatsRemaining);
        Assert.Equal(0, categories[1].Remaining);
    }

    [Fact]
    public void EventLimit_CapsCategorySeats()
    {
        var ev = PublishedEvent();
        ev.TotalRegistrations = 98;
        var categories = Categories();

        var state = RegistrationStateCalculator.Calculate(ev, categories, Now);

        Assert.Equal(2, state.SeatsRemaining);
        Assert.Equal(2, categories[0].Remaining);
    }

    [Fact]
    public void PastRegistrationEnd_ClosesRegistrations()
    {
        var ev = PublishedEvent();
        ev.RegistrationEnd = Now.AddMinutes(-1);
        Assert.False(RegistrationStateCalculator.Calculate(ev, Categories(), Now).IsOpen);
    }

    [Fact]
    public void BeforeRegistrationStart_IsClosed()
    {
        var ev = PublishedEvent();
        ev.RegistrationStart = Now.AddDays(1);
        Assert.False(RegistrationStateCalculator.Calculate(ev, Categories(), Now).IsOpen);
    }

    [Fact]
    public void Draft_IsClosed()
    {
        var ev = PublishedEvent();
        ev.Status = EventStatus.Draft;
        Assert.False(RegistrationStateCalculator.Calculate(ev, Categories(), Now).IsOpen);
    }

    [Fact]
    public void SoldOut_IsClosed()
    {
        var categories = new List<TicketCategory> { new() { Quantity = 5, Sold = 5 } };
        Assert.False(RegistrationStateCalculator.Calculate(PublishedEvent(), categories, Now).IsOpen);
    }
}
