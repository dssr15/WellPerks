using System.Security.Cryptography;

namespace WellPerks.Models
{
    public static class VoucherHelper
    {
        private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";   // no 0, O, 1 or I

        public static string NewCode()
        {
            var c = new char[8];
            for (int i = 0; i < c.Length; i++)
                c[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
            return "WP-" + new string(c, 0, 4) + "-" + new string(c, 4, 4);
        }
    }
}