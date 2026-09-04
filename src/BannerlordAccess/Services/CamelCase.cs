using System.Text;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// "OneHanded" → "One Handed": the one splitter behind every identifier spoken as
    /// words (skill and trait ids, troop classes, formation names). A space goes before
    /// each capital that follows a non-capital, so runs of capitals stay together.
    /// </summary>
    public static class CamelCase
    {
        public static string Split(string identifier)
        {
            var builder = new StringBuilder(identifier.Length + 4);
            for (int i = 0; i < identifier.Length; i++)
            {
                if (i > 0 && char.IsUpper(identifier[i]) && !char.IsUpper(identifier[i - 1]))
                {
                    builder.Append(' ');
                }

                builder.Append(identifier[i]);
            }

            return builder.ToString();
        }
    }
}
