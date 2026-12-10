using EventPlatform.Services.Helpers;
using Xunit;

namespace EventPlatform.Tests;

public class SlugHelperTests
{
    [Theory]
    [InlineData("TechFest 2027", "techfest-2027")]
    [InlineData("  Hello,   World!! ", "hello-world")]
    [InlineData("Café Meetup", "cafe-meetup")]
    [InlineData("!!!", "event")]
    public void Generate_MakesReadableSlug(string title, string expected)
    {
        Assert.Equal(expected, SlugHelper.Generate(title));
    }

    [Theory]
    [InlineData("techfest-2027", true)]
    [InlineData("TechFest", false)]
    [InlineData("tech--fest", false)]
    [InlineData("-tech", false)]
    [InlineData("", false)]
    public void IsValid_ChecksFormat(string slug, bool expected)
    {
        Assert.Equal(expected, SlugHelper.IsValid(slug));
    }
}

public class PasswordHasherTests
{
    [Fact]
    public void Hash_ThenVerify_WithSamePassword_Succeeds()
    {
        var hash = PasswordHasher.Hash("Secret@123");
        Assert.True(PasswordHasher.Verify("Secret@123", hash));
    }

    [Fact]
    public void Verify_WithWrongPassword_Fails()
    {
        var hash = PasswordHasher.Hash("Secret@123");
        Assert.False(PasswordHasher.Verify("secret@123", hash));
    }

    [Fact]
    public void Hash_UsesRandomSalt()
    {
        Assert.NotEqual(PasswordHasher.Hash("same"), PasswordHasher.Hash("same"));
    }

    [Fact]
    public void Verify_WithGarbageHash_ReturnsFalse()
    {
        Assert.False(PasswordHasher.Verify("x", "not-a-hash"));
    }
}

public class UrlValidatorTests
{
    [Theory]
    [InlineData(null, true)]
    [InlineData("https://example.com/a.png", true)]
    [InlineData("/uploads/org-1/a.png", true)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("/uploads/../appsettings.json", false)]
    [InlineData("ftp://example.com", false)]
    public void IsSafe_BlocksDangerousLinks(string? url, bool expected)
    {
        Assert.Equal(expected, UrlValidator.IsSafe(url));
    }
}

public class RegistrationCodeGeneratorTests
{
    [Fact]
    public void Create_ReturnsPrefixedCodeOfExpectedLength()
    {
        var code = RegistrationCodeGenerator.Create();
        Assert.StartsWith("EP-", code);
        Assert.Equal(11, code.Length);
    }
}
