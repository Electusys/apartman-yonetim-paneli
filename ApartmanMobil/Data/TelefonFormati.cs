namespace ApartmanMobil;

internal static class TelefonFormati
{
    public static string Rakam(string? ham)
    {
        if (string.IsNullOrWhiteSpace(ham))
        {
            return "";
        }

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        foreach (char c in ham)
        {
            if (char.IsDigit(c))
            {
                sb.Append(c);
            }
        }

        if (sb.Length == 12 && sb[0] == '9' && sb[1] == '0')
        {
            sb.Remove(0, 2);
        }

        if (sb.Length == 10 && sb[0] == '5')
        {
            sb.Insert(0, '0');
        }

        return sb.ToString();
    }

    public static bool Gecerli(string rakam) => rakam.Length == 11 && rakam.StartsWith("05", StringComparison.Ordinal);

    public static string Yaz(string rakam)
    {
        if (rakam.Length != 11)
        {
            return rakam;
        }

        return rakam.Substring(0, 4) + " " + rakam.Substring(4, 3) + " " + rakam.Substring(7, 2) + " " + rakam.Substring(9, 2);
    }
}
