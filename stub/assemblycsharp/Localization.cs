namespace EFT
{
    /// <summary>Values are baked into call sites; keep the same numeric values as the real enum.</summary>
    public enum EStringCase
    {
        None = 0,
        Lower = 1,
        Upper = 2,
        Camel = 3,
    }

    /// <summary>Resolves a locale key to text in the current language (real extension method).</summary>
    public static partial class LocalizationExtensions
    {
        public static string Localized(this string key, EStringCase stringCase)
        {
            return key;
        }
    }
}

