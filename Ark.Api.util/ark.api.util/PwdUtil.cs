using System;
using System.Collections.Generic;

namespace ark.net.util
{
    public class PwdUtil
    {
        public static (bool, List<string>) ValidatePolicy(string pwd)
        {
            return ValidatePolicy(pwd, new PwdPolicy());
        }
        public static (bool, List<string>) ValidatePolicy(string pwd, PwdPolicy validator)
        {
            var result = validator.ValidatePassword(pwd);
            return (result.IsValid, result.Errors);
        }
        public static string Hash(string pwd)
        {
            return PwdHasher.HashPassword(pwd);
        }
        public static bool Verify(string pwd, string hashedPassword)
        {
            return PwdHasher.VerifyPassword(pwd, hashedPassword);
        }
        /// <summary>True when a stored hash should be replaced by <see cref="Hash"/> after a successful login.</summary>
        public static bool NeedsRehash(string hashedPassword)
        {
            return PwdHasher.NeedsRehash(hashedPassword);
        }
    }
}
