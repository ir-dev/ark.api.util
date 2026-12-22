using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace ark.net.util
{
    public class PwdPolicy
    {
        private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(100);
        private static readonly Regex Upper = new Regex(@"\p{Lu}", RegexOptions.CultureInvariant, RegexTimeout);
        private static readonly Regex Lower = new Regex(@"\p{Ll}", RegexOptions.CultureInvariant, RegexTimeout);
        private static readonly Regex Digit = new Regex(@"\p{Nd}", RegexOptions.CultureInvariant, RegexTimeout);
        private static readonly Regex Special = new Regex(@"[^\p{L}\p{Nd}]", RegexOptions.CultureInvariant, RegexTimeout);

        /// <summary>
        /// Built-in list of very common passwords, including ones that pass complexity rules.
        /// For stronger protection call <see cref="LoadCommonPasswords"/> with a larger list (for example the top 10,000).
        /// </summary>
        public static readonly string[] DefaultCommonPasswords = new string[]
        {
            "password", "password1", "password12", "password123", "password1!", "password@1", "password@123", "passw0rd", "passw0rd!",
            "p@ssw0rd", "p@ssw0rd1", "p@ssword", "pa$$word", "pa$$w0rd", "123456", "1234567", "12345678", "123456789", "1234567890",
            "12345", "1234", "123", "111111", "000000", "123123", "123321", "654321", "666666", "555555", "888888", "121212",
            "112233", "7777777", "987654321", "qwerty", "qwerty1", "qwerty123", "qwerty@123", "qwertyuiop", "asdfgh", "asdfghjkl",
            "zxcvbnm", "1q2w3e4r", "1q2w3e4r5t", "1qaz2wsx", "zaq12wsx", "q1w2e3r4", "abc123", "abcd1234", "iloveyou", "admin",
            "admin1", "admin123", "admin@123", "admin@1234", "administrator", "root", "toor", "guest", "test", "test123",
            "default", "changeme", "secret", "welcome", "welcome1", "welcome1!", "welcome123", "welcome@123", "letmein", "login",
            "access", "master", "monkey", "dragon", "sunshine", "princess", "football", "baseball", "shadow", "superman", "batman",
            "trustno1", "whatever", "freedom", "hello", "hello123", "starwars", "michael", "charlie", "jordan", "jennifer",
            "hunter", "hunter2", "ashley", "daniel", "computer", "michelle", "killer", "pepper", "ginger", "flower", "lovely",
            "cheese", "summer", "winter", "spring", "autumn", "google", "mustang", "harley", "ranger", "india@123", "india123"
        };

        // Configuration properties (can be set via constructor or app settings)
        public int MinimumLength { get; set; } = 8;
        public int MaximumLength { get; set; } = 64;
        public bool RequireUppercase { get; set; } = true;
        public bool RequireLowercase { get; set; } = true;
        public bool RequireDigit { get; set; } = true;
        public bool RequireSpecialCharacter { get; set; } = true;
        public int MinimumUniqueCharacters { get; set; } = 4;
        public int MaximumConsecutiveRepeatingChars { get; set; } = 2;
        public bool PreventCommonPasswords { get; set; } = true;
        public string[]? CommonPasswords { get; set; } = DefaultCommonPasswords;

        private sealed class CommonCache
        {
            public CommonCache(string[] source) { Source = source; Set = new HashSet<string>(source, StringComparer.OrdinalIgnoreCase); }
            public string[] Source { get; }
            public HashSet<string> Set { get; }
        }
        private CommonCache? _commonCache;

        public PwdPolicy() { }

        public PwdPolicy(int minLength, int maxLength, bool requireUpper,
            bool requireLower, bool requireDigit, bool requireSpecialChar)
        {
            MinimumLength = minLength;
            MaximumLength = maxLength;
            RequireUppercase = requireUpper;
            RequireLowercase = requireLower;
            RequireDigit = requireDigit;
            RequireSpecialCharacter = requireSpecialChar;
        }

        /// <summary>Adds passwords from a text file (one per line) to <see cref="CommonPasswords"/>.</summary>
        public PwdPolicy LoadCommonPasswords(string filePath)
        {
            var extra = File.ReadLines(filePath).Select(l => l.Trim()).Where(l => l.Length > 0);
            CommonPasswords = (CommonPasswords ?? Array.Empty<string>()).Concat(extra).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            return this;
        }

        public PwdPolicyResult ValidatePassword(string password)
        {
            var result = new PwdPolicyResult { IsValid = true };

            if (string.IsNullOrWhiteSpace(password))
            {
                result.IsValid = false;
                result.Errors.Add("Password cannot be empty");
                return result;
            }

            // Check length requirements
            if (password.Length < MinimumLength)
            {
                result.IsValid = false;
                result.Errors.Add($"Password must be at least {MinimumLength} characters long");
            }

            if (password.Length > MaximumLength)
            {
                result.IsValid = false;
                result.Errors.Add($"Password cannot exceed {MaximumLength} characters");
                return result; // skip further checks on oversized input
            }

            // Check character requirements
            if (RequireUppercase && !Upper.IsMatch(password))
            {
                result.IsValid = false;
                result.Errors.Add("Password must contain at least one uppercase letter");
            }

            if (RequireLowercase && !Lower.IsMatch(password))
            {
                result.IsValid = false;
                result.Errors.Add("Password must contain at least one lowercase letter");
            }

            if (RequireDigit && !Digit.IsMatch(password))
            {
                result.IsValid = false;
                result.Errors.Add("Password must contain at least one digit");
            }

            if (RequireSpecialCharacter && !Special.IsMatch(password))
            {
                result.IsValid = false;
                result.Errors.Add("Password must contain at least one special character");
            }

            // Check for unique characters
            if (MinimumUniqueCharacters > 0)
            {
                var uniqueChars = new HashSet<char>(password);
                if (uniqueChars.Count < MinimumUniqueCharacters)
                {
                    result.IsValid = false;
                    result.Errors.Add($"Password must contain at least {MinimumUniqueCharacters} unique characters");
                }
            }

            // Check for consecutive repeating characters
            if (MaximumConsecutiveRepeatingChars > 0)
            {
                if (HasConsecutiveRepeatingChars(password, MaximumConsecutiveRepeatingChars + 1))
                {
                    result.IsValid = false;
                    result.Errors.Add($"Password cannot have more than {MaximumConsecutiveRepeatingChars} consecutive repeating characters");
                }
            }

            // Check against common passwords
            if (PreventCommonPasswords && IsCommon(password))
            {
                result.IsValid = false;
                result.Errors.Add("Password is too common and not allowed");
            }

            return result;
        }

        private bool IsCommon(string password)
        {
            var source = CommonPasswords;
            if (source == null || source.Length == 0) return false;
            var cache = _commonCache;
            if (cache == null || !ReferenceEquals(cache.Source, source))
            {
                cache = new CommonCache(source);
                _commonCache = cache;
            }
            return cache.Set.Contains(password);
        }

        private bool HasConsecutiveRepeatingChars(string input, int maxConsecutive)
        {
            if (string.IsNullOrEmpty(input) || maxConsecutive <= 1 || input.Length < maxConsecutive)
                return false;

            int consecutiveCount = 1;
            for (int i = 1; i < input.Length; i++)
            {
                if (input[i] == input[i - 1])
                {
                    consecutiveCount++;
                    if (consecutiveCount >= maxConsecutive)
                        return true;
                }
                else
                {
                    consecutiveCount = 1;
                }
            }
            return false;
        }
    }

    public class PwdPolicyResult
    {
        public bool IsValid { get; set; }
        public List<string> Errors { get; set; } = new List<string>();

        public override string ToString()
        {
            return IsValid ? "Password is valid" : string.Join(Environment.NewLine, Errors);
        }
    }
}
