using System.Text;
using RevitAPI_FamilyRenamerV02.R22.Models;

namespace RevitAPI_FamilyRenamerV02.R22.Utils
{
    public static class TextCaseConversionService
    {
        public static string Convert(string value, TextCaseMode mode)
        {
            switch (mode)
            {
                case TextCaseMode.Upper:
                    return ToUpperCase(value);
                case TextCaseMode.Lower:
                    return ToLowerCase(value);
                case TextCaseMode.Title:
                    return ToTitleCase(value);
                default:
                    return value ?? string.Empty;
            }
        }

        public static string ToUpperCase(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return value ?? string.Empty;
            }

            return value.ToUpperInvariant();
        }

        public static string ToLowerCase(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return value ?? string.Empty;
            }

            return value.ToLowerInvariant();
        }

        public static string ToTitleCase(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return value ?? string.Empty;
            }

            var result = new StringBuilder(value.Length);
            bool startOfWord = true;

            for (int i = 0; i < value.Length; i++)
            {
                char character = value[i];
                if (character == ' ' || character == '_' || character == '-')
                {
                    result.Append(character);
                    startOfWord = true;
                    continue;
                }

                if (startOfWord)
                {
                    result.Append(char.ToUpperInvariant(character));
                    startOfWord = false;
                }
                else
                {
                    result.Append(char.ToLowerInvariant(character));
                }
            }

            return result.ToString();
        }
    }
}
