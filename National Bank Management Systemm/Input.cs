using System.Text.RegularExpressions;

namespace NationalBank;

public static class Input
{
    public static string ReadString(string label, Func<string, string?>? validate = null)
    {
        while (true)
        {
            Console.Write($"{label,-16}: ");
            var s = (Console.ReadLine() ?? "").Trim();
            if (s.Length == 0) { Error("This field is required."); continue; }
            var err = validate?.Invoke(s);
            if (err is null) return s;
            Error(err);
        }
    }

    public static int ReadInt(string label)
    {
        while (true)
        {
            Console.Write($"{label,-16}: ");
            if (int.TryParse(Console.ReadLine(), out var n) && n > 0) return n;
            Error("Please enter a valid positive number.");
        }
    }

    public static DateTime ReadDate(string label)
    {
        while (true)
        {
            Console.Write($"{label,-16}: (yyyy-MM-dd) ");
            if (DateTime.TryParseExact(Console.ReadLine()?.Trim(), "yyyy-MM-dd",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out var d)
                && d < DateTime.Today && d.Year >= 1900)
                return d;
            Error("Invalid date. Use yyyy-MM-dd and a date in the past.");
        }
    }

    public static T ReadEnum<T>(string title) where T : struct, Enum
    {
        var values = Enum.GetValues<T>();
        Console.WriteLine($"{title}:");
        foreach (var v in values) Console.WriteLine($"    {Convert.ToInt32(v)}) {v}");
        while (true)
        {
            Console.Write("  Choice: ");
            if (int.TryParse(Console.ReadLine(), out var n) && Enum.IsDefined(typeof(T), n))
                return (T)Enum.ToObject(typeof(T), n);
            Error("Invalid choice, try again.");
        }
    }

    public static string? ValidateEmail(string s) =>
        Regex.IsMatch(s, @"^[^@\s]+@[^@\s]+\.[^@\s]+$") ? null : "Invalid email format.";

    public static string? ValidatePhone(string s) =>
        Regex.IsMatch(s, @"^\+?\d{8,15}$") ? null : "Phone must be 8-15 digits (optional leading +).";

    public static string? ValidateNationalId(string s) =>
        Regex.IsMatch(s, @"^\d{10,14}$") ? null : "National ID must be 10-14 digits.";

    public static void Error(string m) => Color($"  ✗ {m}", ConsoleColor.Red);
    public static void Success(string m) => Color(m, ConsoleColor.Green);
    public static void Info(string m) => Color(m, ConsoleColor.Cyan);

    public static void Color(string m, ConsoleColor c)
    {
        var old = Console.ForegroundColor;
        Console.ForegroundColor = c;
        Console.WriteLine(m);
        Console.ForegroundColor = old;
    }
}