using System;
using System.Data.SqlClient;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using ShopTheThao.Models;

namespace ShopTheThao.Helpers
{
    public static class PasswordResetHelper
    {
        private const int MaxAttempts = 5;

        private class TokenRow
        {
            public int Id { get; set; }
            public string TokenHash { get; set; }
            public DateTime ExpiresAt { get; set; }
            public int AttemptCount { get; set; }
        }

        public static void EnsureTableExists(ShopTheThaoEntities11 db)
        {
            const string sql = @"
IF OBJECT_ID(N'dbo.PasswordResetTokens', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PasswordResetTokens (
        Id           INT IDENTITY(1,1) PRIMARY KEY,
        UserId       INT NOT NULL,
        Email        NVARCHAR(150) NOT NULL,
        TokenHash    NVARCHAR(128) NOT NULL,
        ExpiresAt    DATETIME NOT NULL,
        AttemptCount INT NOT NULL DEFAULT 0,
        IsUsed       BIT NOT NULL DEFAULT 0,
        CreatedAt    DATETIME NOT NULL DEFAULT GETDATE(),
        CONSTRAINT FK_PasswordResetTokens_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id)
    );
END";
            db.Database.ExecuteSqlCommand(sql);
        }

        public static string CreateToken(ShopTheThaoEntities11 db, User user, int expireMinutes = 15)
        {
            EnsureTableExists(db);

            // Vô hiệu hóa các token cũ chưa sử dụng của user này
            db.Database.ExecuteSqlCommand(
                "UPDATE dbo.PasswordResetTokens SET IsUsed = 1 WHERE UserId = @UserId AND IsUsed = 0",
                new SqlParameter("@UserId", user.Id));

            var rawToken = GenerateSixDigitToken();
            var tokenHash = HashToken(rawToken);
            var expiresAt = DateTime.Now.AddMinutes(expireMinutes);

            db.Database.ExecuteSqlCommand(
                @"INSERT INTO dbo.PasswordResetTokens (UserId, Email, TokenHash, ExpiresAt, AttemptCount, IsUsed, CreatedAt)
                  VALUES (@UserId, @Email, @TokenHash, @ExpiresAt, 0, 0, GETDATE())",
                new SqlParameter("@UserId", user.Id),
                new SqlParameter("@Email", user.Email),
                new SqlParameter("@TokenHash", tokenHash),
                new SqlParameter("@ExpiresAt", expiresAt));

            return rawToken;
        }

        public static void InvalidateActiveTokens(ShopTheThaoEntities11 db, int userId)
        {
            EnsureTableExists(db);
            db.Database.ExecuteSqlCommand(
                "UPDATE dbo.PasswordResetTokens SET IsUsed = 1 WHERE UserId = @UserId AND IsUsed = 0",
                new SqlParameter("@UserId", userId));
        }

        public static bool VerifyAndConsumeToken(ShopTheThaoEntities11 db, User user, string rawToken, out string errorMessage)
        {
            EnsureTableExists(db);

            var normalized = (rawToken ?? "").Trim();
            if (string.IsNullOrEmpty(normalized))
            {
                errorMessage = "Vui lòng nhập mã token";
                return false;
            }

            var row = db.Database.SqlQuery<TokenRow>(
                @"SELECT TOP 1 Id, TokenHash, ExpiresAt, AttemptCount
                  FROM dbo.PasswordResetTokens
                  WHERE UserId = @UserId AND IsUsed = 0
                  ORDER BY Id DESC",
                new SqlParameter("@UserId", user.Id)).FirstOrDefault();

            if (row == null || row.ExpiresAt < DateTime.Now)
            {
                if (row != null)
                {
                    db.Database.ExecuteSqlCommand(
                        "UPDATE dbo.PasswordResetTokens SET IsUsed = 1 WHERE Id = @Id",
                        new SqlParameter("@Id", row.Id));
                }
                errorMessage = "Mã token không tồn tại hoặc đã hết hạn. Vui lòng yêu cầu gửi lại mã mới.";
                return false;
            }

            var inputHash = HashToken(normalized);
            if (!FixedTimeEquals(inputHash, row.TokenHash))
            {
                var nextAttempt = row.AttemptCount + 1;
                if (nextAttempt >= MaxAttempts)
                {
                    db.Database.ExecuteSqlCommand(
                        "UPDATE dbo.PasswordResetTokens SET AttemptCount = @Attempt, IsUsed = 1 WHERE Id = @Id",
                        new SqlParameter("@Attempt", nextAttempt),
                        new SqlParameter("@Id", row.Id));
                    errorMessage = "Bạn đã nhập sai mã quá 5 lần. Vui lòng yêu cầu gửi lại mã mới.";
                }
                else
                {
                    db.Database.ExecuteSqlCommand(
                        "UPDATE dbo.PasswordResetTokens SET AttemptCount = @Attempt WHERE Id = @Id",
                        new SqlParameter("@Attempt", nextAttempt),
                        new SqlParameter("@Id", row.Id));
                    errorMessage = $"Mã token không đúng (còn {MaxAttempts - nextAttempt} lần thử).";
                }
                return false;
            }

            db.Database.ExecuteSqlCommand(
                "UPDATE dbo.PasswordResetTokens SET IsUsed = 1 WHERE Id = @Id",
                new SqlParameter("@Id", row.Id));

            errorMessage = null;
            return true;
        }

        private static string GenerateSixDigitToken()
        {
            using (var rng = RandomNumberGenerator.Create())
            {
                var bytes = new byte[4];
                uint maxValid = uint.MaxValue - (uint.MaxValue % 1000000);
                uint value;
                do
                {
                    rng.GetBytes(bytes);
                    value = BitConverter.ToUInt32(bytes, 0);
                } while (value >= maxValid);

                return (value % 1000000).ToString("D6");
            }
        }

        private static string HashToken(string token)
        {
            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(token));
                var sb = new StringBuilder(bytes.Length * 2);
                foreach (var b in bytes)
                {
                    sb.Append(b.ToString("x2"));
                }
                return sb.ToString();
            }
        }

        private static bool FixedTimeEquals(string a, string b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++)
            {
                diff |= a[i] ^ b[i];
            }
            return diff == 0;
        }
    }
}
