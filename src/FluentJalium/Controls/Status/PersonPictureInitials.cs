namespace FluentJalium.Controls;

/// <summary>
/// The display-name half of WinUI's <c>InitialsGenerator</c>
/// (<c>controls/dev/PersonPicture/InitialsGenerator.cpp</c>, blob <c>7747fd1000a0db817a7ceba76c70b1b61199eb6f</c> at the
/// pinned commit): which initials a name is worth, and which names get none at all.
/// </summary>
/// <remarks>
/// <para>
/// Upstream has two entry points. <c>InitialsFromContactObject</c> is the one this port cannot carry - the runtime
/// has no <c>Windows.ApplicationModel.Contacts.Contact</c>, and <see cref="FluentPersonPicture"/> declares no
/// <c>Contact</c> property for the same reason. What remains is the path every name actually walks there:
/// display name in, initials out.
/// </para>
/// <para>
/// <c>ToUpperInvariant</c> where upstream calls <c>::towupper</c>. The C++ call reads the process C locale; an
/// invariant upper-case is the closest deterministic stand-in, and the two only differ for Turkish i/ı, which would
/// otherwise make the same name produce different initials on different machines.
/// </para>
/// </remarks>
internal static class PersonPictureInitials
{
    /// <summary>Upstream's cap on the split loop (<c>InitialsGenerator.cpp:190-211</c>).</summary>
    private const int MaxWords = 25;

    /// <summary>
    /// The general character set a character belongs to. Upstream's precedence is Glyph &gt; Symbolic &gt; Standard,
    /// and only a name whose first three characters read Standard produces initials at all.
    /// </summary>
    internal enum CharacterType
    {
        /// <summary>The character matched none of upstream's Unicode blocks.</summary>
        Other,

        /// <summary>Latin, Cyrillic, Greek-derived combining marks: initials are worth making.</summary>
        Standard,

        /// <summary>CJK, Greek, Hebrew, Armenian: a truncation would change meaning, so no initials.</summary>
        Symbolic,

        /// <summary>Indic, Arabic, Thai, Lao: no initials.</summary>
        Glyph,
    }

    /// <summary>
    /// <c>InitialsGenerator::InitialsFromDisplayName</c> (<c>:73-124</c>): empty for any non-Standard name, otherwise
    /// the first full character of the last word, or of the only word.
    /// </summary>
    internal static string FromDisplayName(string? displayName)
    {
        if (string.IsNullOrEmpty(displayName) || Classify(displayName) != CharacterType.Standard)
        {
            return string.Empty;
        }

        var stripped = StripTrailingBrackets(displayName);
        var words = Split(stripped);

        return words.Length switch
        {
            0 => string.Empty,
            1 => FirstFullCharacter(words[0]).ToUpperInvariant(),
            // Upstream returns the initials of the FIRST and LAST word, not the first two: "Dr. Jordan von
            // Hammerspike III" is "DI".
            _ => (FirstFullCharacter(words[0]) + FirstFullCharacter(words[^1])).ToUpperInvariant(),
        };
    }

    /// <summary>
    /// <c>GetCharacterType(string)</c> (<c>:242-290</c>): only the first three characters count, and the worst
    /// category seen wins. U+0000 and U+FEFF end the string, because a contact name arrives with either as a
    /// terminator on some platforms.
    /// </summary>
    internal static CharacterType Classify(string source)
    {
        var result = CharacterType.Other;
        for (var i = 0; i < 3 && i < source.Length; i++)
        {
            var character = source[i];
            if (character is '\0' or '\uFEFF')
            {
                break;
            }

            var current = Classify(character);
            if (current == CharacterType.Glyph)
            {
                result = CharacterType.Glyph;
            }
            else if (current == CharacterType.Symbolic && result != CharacterType.Glyph)
            {
                result = CharacterType.Symbolic;
            }
            else if (current == CharacterType.Standard && result == CharacterType.Other)
            {
                result = CharacterType.Standard;
            }
        }

        return result;
    }

    /// <summary><c>GetCharacterType(char)</c> (<c>:292-584</c>), block for block.</summary>
    internal static CharacterType Classify(char character)
    {
        // Glyph: the character sets where a single character is a syllable or a whole word.
        if (In(character, 0x0250, 0x02AF) || // IPA Extensions
            In(character, 0x0600, 0x06FF) || // Arabic
            In(character, 0x0750, 0x077F) || // Arabic Supplement
            In(character, 0x08A0, 0x08FF) || // Arabic Extended-A
            In(character, 0xFB50, 0xFDFF) || // Arabic Presentation Forms-A
            In(character, 0xFE70, 0xFEFF) || // Arabic Presentation Forms-B
            In(character, 0x0900, 0x097F) || // Devanagari
            In(character, 0xA8E0, 0xA8FF) || // Devanagari Extended
            In(character, 0x0980, 0x09FF) || // Bengali
            In(character, 0x0A00, 0x0A7F) || // Gurmukhi
            In(character, 0x0A80, 0x0AFF) || // Gujarati
            In(character, 0x0B00, 0x0B7F) || // Oriya
            In(character, 0x0B80, 0x0BFF) || // Tamil
            In(character, 0x0C00, 0x0C7F) || // Telugu
            In(character, 0x0C80, 0x0CFF) || // Kannada
            In(character, 0x0D00, 0x0D7F) || // Malayalam
            In(character, 0x0D80, 0x0DFF) || // Sinhala
            In(character, 0x0E00, 0x0E7F) || // Thai
            In(character, 0x0E80, 0x0EFF)) // Lao
        {
            return CharacterType.Glyph;
        }

        // Symbolic: character sets whose first character is not a shortened form of the name. The four non-BMP
        // CJK extension ranges (U+20000..) are absent rather than transcribed: upstream compares `wchar_t`, and so
        // does this port, so neither can reach a code point above U+FFFF. A surrogate pair lands in Other, as it
        // does upstream.
        if (In(character, 0x4E00, 0x9FFF) || // CJK Unified Ideographs
            In(character, 0x3400, 0x4DBF) || // CJK Unified Ideographs Extension A
            In(character, 0x2E80, 0x2EFF) || // CJK Radicals Supplement
            In(character, 0x3000, 0x303F) || // CJK Symbols and Punctuation
            In(character, 0x31C0, 0x31EF) || // CJK Strokes
            In(character, 0x3200, 0x32FF) || // Enclosed CJK Letters and Months
            In(character, 0x3300, 0x33FF) || // CJK Compatibility
            In(character, 0xF900, 0xFAFF) || // CJK Compatibility Ideographs
            In(character, 0xFE30, 0xFE4F) || // CJK Compatibility Forms
            In(character, 0x0370, 0x03FF) || // Greek and Coptic
            In(character, 0x0590, 0x05FF) || // Hebrew
            In(character, 0x0530, 0x058F)) // Armenian
        {
            return CharacterType.Symbolic;
        }

        if (character > '\0' && character <= '\u007F') return CharacterType.Standard; // Basic Latin
        if (In(character, 0x0080, 0x00FF) || // Latin-1 Supplement
            In(character, 0x0100, 0x017F) || // Latin Extended-A
            In(character, 0x0180, 0x024F) || // Latin Extended-B
            In(character, 0x2C60, 0x2C7F) || // Latin Extended-C
            In(character, 0xA720, 0xA7FF) || // Latin Extended-D
            In(character, 0xAB30, 0xAB6F) || // Latin Extended-E
            In(character, 0x1E00, 0x1EFF) || // Latin Extended Additional
            In(character, 0x0400, 0x04FF) || // Cyrillic
            In(character, 0x0500, 0x052F) || // Cyrillic Supplement
            In(character, 0x0300, 0x036F)) // Combining Diacritical Marks
        {
            return CharacterType.Standard;
        }

        return CharacterType.Other;
    }

    /// <summary>
    /// <c>GetFirstFullCharacter</c> (<c>:126-188</c>): skip the punctuation the design team listed, then take the
    /// next character together with the combining marks that ride on it.
    /// </summary>
    internal static string FirstFullCharacter(string word)
    {
        var start = 0;
        while (start < word.Length && IsSkippedPunctuation(word[start]))
        {
            start++;
        }

        // A word made only of punctuation takes its first character rather than nothing.
        if (start >= word.Length)
        {
            start = 0;
        }

        var end = start + 1;
        while (end < word.Length && In(word[end], 0x0300, 0x036F))
        {
            end++;
        }

        return start < word.Length ? word.Substring(start, end - start) : string.Empty;
    }

    /// <summary>
    /// <c>Split</c> (<c>:190-211</c>): space-delimited, empty tokens dropped, and at most 25 tokens - upstream's
    /// loop discards whatever follows the twenty-fifth.
    /// </summary>
    private static string[] Split(string source)
    {
        var tokens = source.Split(' ');
        var words = new List<string>(Math.Min(tokens.Length, MaxWords));
        foreach (var token in tokens)
        {
            if (token.Length == 0)
            {
                continue;
            }

            words.Add(token);
            if (words.Count == MaxWords)
            {
                break;
            }
        }

        return words.ToArray();
    }

    /// <summary>
    /// <c>StripTrailingBrackets</c> (<c>:213-240</c>): a final bracketed qualifier is not part of the name -
    /// "John Smith (OSG)" is "JS", not "J(".
    /// </summary>
    private static string StripTrailingBrackets(string source)
    {
        if (source.Length == 0)
        {
            return source;
        }

        foreach (var (open, close) in new[] { ('{', '}'), ('(', ')'), ('[', ']') })
        {
            if (source[^1] != close)
            {
                continue;
            }

            var start = source.LastIndexOf(open);
            if (start >= 0)
            {
                return source.Remove(start);
            }
        }

        return source;
    }

    /// <summary>Upstream's three punctuation runs: <c>!-"</c> through <c>/</c>, <c>:</c> through <c>@</c>, <c>{</c> through <c>~</c>.</summary>
    private static bool IsSkippedPunctuation(char character) => In(character, 0x0021, 0x002F) || In(character, 0x003A, 0x0040) || In(character, 0x007B, 0x007E);

    private static bool In(char character, int low, int high) => character >= low && character <= high;
}
