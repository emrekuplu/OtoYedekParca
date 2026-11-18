using System.Globalization;
using System.Text;

namespace OtoYedekParca.Core.Helpers;

public static class SearchHelper
{
    /// <summary>
    /// Türkçe ve aksanlı karakterleri ASCII eşdeğerine indirgeyip küçük harfe çevirir.
    /// (ı/İ/I -> i, ş -> s, ğ -> g, ü -> u, ö -> o, ç -> c, ë -> e vb.)
    /// </summary>
    public static string NormalizeTurkish(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        var preNormalized = text
            .Replace('İ', 'i')
            .Replace('I', 'i')
            .Replace('ı', 'i')
            .ToLowerInvariant()
            .Normalize(NormalizationForm.FormD);

        var sb = new StringBuilder(preNormalized.Length);
        foreach (var ch in preNormalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(ch);
            }
        }

        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>
    /// Barkod, OEM veya raf kodu karşılaştırmaları için boşluk ve tireleri temizler.
    /// </summary>
    public static string NormalizeCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return string.Empty;

        return NormalizeTurkish(code)
            .Replace(" ", string.Empty)
            .Replace("-", string.Empty);
    }

    /// <summary>
    /// Arama metnini normalize edip boşluklara göre kelimelere (token) böler.
    /// </summary>
    public static string[] Tokenize(string? query)
    {
        var normalized = NormalizeTurkish(query);
        if (string.IsNullOrWhiteSpace(normalized))
            return Array.Empty<string>();

        return normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    /// <summary>
    /// Arama metnindeki tüm kelimelerin hedef metin içinde sırasız olarak geçip geçmediğini kontrol eder.
    /// </summary>
    public static bool MatchesAllTokens(string? combinedTarget, string[] tokens)
    {
        if (tokens == null || tokens.Length == 0)
            return true;

        if (string.IsNullOrWhiteSpace(combinedTarget))
            return false;

        var normalizedTarget = NormalizeTurkish(combinedTarget);
        foreach (var token in tokens)
        {
            if (!normalizedTarget.Contains(token, StringComparison.Ordinal))
                return false;
        }

        return true;
    }

    public static bool MatchesAllTokens(string? combinedTarget, string? query)
        => MatchesAllTokens(combinedTarget, Tokenize(query));
}
