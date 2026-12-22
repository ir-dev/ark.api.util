using ark.net.util;
using System.Security.Cryptography;

namespace Ark.Api.util.Tests;

public class PasswordTests
{
    [Fact]
    public void New_hash_verifies_and_uses_the_versioned_format()
    {
        var hash = PwdHasher.HashPassword("Correct-Horse-9");

        Assert.StartsWith($"v2${PwdHasher.Iterations}$", hash);
        Assert.True(PwdHasher.VerifyPassword("Correct-Horse-9", hash));
        Assert.False(PwdHasher.VerifyPassword("correct-horse-9", hash));
        Assert.False(PwdHasher.NeedsRehash(hash));
    }

    [Fact]
    public void Two_hashes_of_the_same_password_differ()
    {
        Assert.NotEqual(PwdHasher.HashPassword("same"), PwdHasher.HashPassword("same"));
    }

    [Fact]
    public void Legacy_hash_still_verifies_and_needs_rehash()
    {
        // Format produced by 1.0.x: Base64(salt[16] + PBKDF2-SHA256(10,000)[32]).
        var salt = RandomNumberGenerator.GetBytes(16);
        var key = Rfc2898DeriveBytes.Pbkdf2("legacy-Pass1", salt, 10_000, HashAlgorithmName.SHA256, 32);
        var legacy = Convert.ToBase64String(salt.Concat(key).ToArray());

        Assert.True(PwdHasher.VerifyPassword("legacy-Pass1", legacy));
        Assert.False(PwdHasher.VerifyPassword("wrong", legacy));
        Assert.True(PwdHasher.NeedsRehash(legacy));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not base64 !!")]
    [InlineData("AAAA")]
    [InlineData("v2$abc$AAAA$AAAA")]
    [InlineData("v2$99999999$AAAAAAAAAAAAAAAAAAAAAA==$AAAAAAAAAAAAAAAAAAAAAA==")]
    [InlineData("v2$1000$$")]
    public void Malformed_hashes_return_false_instead_of_throwing(string stored)
    {
        Assert.False(PwdHasher.VerifyPassword("anything", stored));
        Assert.True(PwdHasher.NeedsRehash(stored));
    }

    [Theory]
    [InlineData("Password@123")]
    [InlineData("Welcome1!")]
    [InlineData("P@ssw0rd1")]
    public void Common_passwords_that_meet_complexity_are_rejected(string pwd)
    {
        var (valid, errors) = PwdUtil.ValidatePolicy(pwd);
        Assert.False(valid);
        Assert.Contains("Password is too common and not allowed", errors);
    }

    [Fact]
    public void Strong_password_passes_policy_and_unicode_letters_count()
    {
        Assert.True(PwdUtil.ValidatePolicy("Tr0ub4dor&3x").Item1);
        Assert.True(PwdUtil.ValidatePolicy("Ärger#Öl7zz").Item1);
    }
}
