using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace ShopTheThao.Helpers
{
    public static class SlugHelper
    {
        // "Giày đá bóng Nike" -> "giay-da-bong-nike"
        public static string ToSlug(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return null;

            var normalized = input.Trim().ToLowerInvariant().Replace('đ', 'd');

            var builder = new StringBuilder();
            foreach (var c in normalized.Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    builder.Append(c);
            }

            var result = builder.ToString().Normalize(NormalizationForm.FormC);
            result = Regex.Replace(result, @"[^a-z0-9\s-]", "");
            result = Regex.Replace(result, @"\s+", "-");
            result = Regex.Replace(result, "-+", "-").Trim('-');

            return string.IsNullOrEmpty(result) ? null : result;
        }
    }
}
