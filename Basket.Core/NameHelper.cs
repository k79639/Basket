namespace Basket.Core;

public static class NameHelper
{
    public static string Initials(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "?";
        }

        var words = name.Trim()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (words.Length == 0)
        {
            return "?";
        }

        if (words.Length >= 2)
        {
            return $"{char.ToUpperInvariant(words[0][0])}{char.ToUpperInvariant(words[1][0])}";
        }

        var word = words[0];
        if (word.Length == 1)
        {
            return char.ToUpperInvariant(word[0]).ToString();
        }

        return $"{char.ToUpperInvariant(word[0])}{char.ToUpperInvariant(word[1])}";
    }

    public static string DisplayOrEmailName(string? displayName, string? email)
    {
        if (!string.IsNullOrWhiteSpace(displayName))
        {
            return displayName.Trim();
        }

        if (!string.IsNullOrWhiteSpace(email))
        {
            var atIndex = email.IndexOf('@');
            var localPart = atIndex >= 0 ? email[..atIndex] : email;
            localPart = localPart.Trim();

            if (localPart.Length > 0)
            {
                if (localPart.Length == 1)
                {
                    return char.ToUpperInvariant(localPart[0]).ToString();
                }

                return char.ToUpperInvariant(localPart[0]) + localPart[1..];
            }
        }

        return "Someone";
    }

    public static string JoinNames(IReadOnlyList<string> names)
    {
        if (names.Count == 0)
        {
            return "";
        }

        if (names.Count == 1)
        {
            return names[0];
        }

        if (names.Count == 2)
        {
            return $"{names[0]} and {names[1]}";
        }

        return string.Join(", ", names.Take(names.Count - 1)) + " and " + names[names.Count - 1];
    }
}
