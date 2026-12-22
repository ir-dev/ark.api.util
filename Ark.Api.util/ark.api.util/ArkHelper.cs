using System;
using System.Security.Cryptography;

namespace ark.net.util
{
    public class ArkHelper
    {
        /// <summary>Non-cryptographic random number (thread-safe). Do not use for secrets.</summary>
        public static int Random(int max)
        {
            return System.Random.Shared.Next(max);
        }
        /// <summary>Non-cryptographic random number (thread-safe). Do not use for secrets.</summary>
        public static int Random(int min, int max)
        {
            return System.Random.Shared.Next(min, max);
        }
        /// <summary>
        /// Random letters from a cryptographically secure generator, safe for tokens, OTPs and temporary passwords.
        /// </summary>
        public static string RandomString(int length, bool only_alphabets = false)
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
            const string alph_chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            return RandomNumberGenerator.GetString(only_alphabets ? alph_chars : chars, length);
        }
        /// <summary>Random digits from a cryptographically secure generator (for numeric OTPs).</summary>
        public static string RandomDigits(int length)
        {
            return RandomNumberGenerator.GetString("0123456789", length);
        }
        /// <summary>Random date between 1 Jan <paramref name="minYear"/> and 31 Dec of the year before <paramref name="maxYear"/>.</summary>
        public static DateTime GetRandomDate(int minYear = 1900, int maxYear = 2099)
        {
            var year = System.Random.Shared.Next(minYear, maxYear);
            var month = System.Random.Shared.Next(1, 13);
            var noOfDaysInMonth = DateTime.DaysInMonth(year, month);
            var day = System.Random.Shared.Next(1, noOfDaysInMonth + 1);

            return new DateTime(year, month, day);
        }
    }
}
