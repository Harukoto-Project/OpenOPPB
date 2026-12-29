using System;
using System.Security.Cryptography;
using System.Text;

namespace Harukoto.OpenOPPB
{
    public static class IdentityHash
    {
        public static string Compute(
            string prefabGuid,
            string fbxGuid,
            string leftBoneName,
            string rightBoneName
        )
        {
            var raw =
                (prefabGuid ?? string.Empty)
                + "|"
                + (fbxGuid ?? string.Empty)
                + "|"
                + (leftBoneName ?? string.Empty)
                + "|"
                + (rightBoneName ?? string.Empty);
            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(raw));
                var builder = new StringBuilder(bytes.Length * 2);
                for (var i = 0; i < bytes.Length; i++)
                {
                    builder.Append(bytes[i].ToString("x2"));
                }

                return builder.ToString();
            }
        }
    }
}
