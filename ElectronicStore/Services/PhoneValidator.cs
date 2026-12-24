using System.Text.RegularExpressions;

namespace ElectronicStore.Services;

// Телефонный код страны СНГ: название, код набора и количество цифр
// в национальном номере (без кода страны).
public record CountryCode(string Name, string Code, int Digits);

// Проверка и форматирование телефонных номеров со всеми кодами стран СНГ.
public static class PhoneValidator
{
    // Все страны СНГ
    public static readonly IReadOnlyList<CountryCode> Countries = new List<CountryCode>
    {
        new("Россия (+7)",          "7",   10),
        new("Казахстан (+7)",       "7",   10),
        new("Украина (+380)",       "380", 9),
        new("Беларусь (+375)",      "375", 9),
        new("Армения (+374)",       "374", 8),
        new("Азербайджан (+994)",   "994", 9),
        new("Киргизия (+996)",      "996", 9),
        new("Молдова (+373)",       "373", 8),
        new("Таджикистан (+992)",   "992", 9),
        new("Туркменистан (+993)",  "993", 8),
        new("Узбекистан (+998)",    "998", 9),
    };

    // Оставляет только цифры номера
    public static string OnlyDigits(string? raw)
        => raw is null ? string.Empty : Regex.Replace(raw, @"\D", "");

    // Корректен ли номер для выбранной страны: ровно столько цифр, сколько требуется
    public static bool IsValid(CountryCode country, string? raw)
        => OnlyDigits(raw).Length == country.Digits;

    // Полный номер для сохранения: +кодцифры
    public static string FullNumber(CountryCode country, string? raw)
        => "+" + country.Code + OnlyDigits(raw);

    // Человекочитаемый формат: +7 999 123-45-67 / +380 99 123-45-67
    public static string Format(CountryCode country, string? raw)
    {
        var digits = OnlyDigits(raw);
        var groups = new List<string>();

        var i = 0;
        while (i < digits.Length)
        {
            var take = Math.Min(3, digits.Length - i);
            // для 10-значных: 3-3-2-2; для остальных: 2-3-2-2
            if (country.Digits == 10 && groups.Count == 0) take = 3;
            else if (country.Digits != 10 && groups.Count == 0) take = 2;
            else if (groups.Count >= 2) take = Math.Min(2, digits.Length - i);
            groups.Add(digits.Substring(i, take));
            i += take;
        }

        return "+" + country.Code + " " + string.Join("-", groups);
    }
}

// Проверка ФИО: три слова кириллицей (Фамилия Имя Отчество),
// каждое слово с заглавной буквы, допускается дефис (двойные фамилии/имена).
public static class FullNameValidator
{
    public const string Pattern =
        @"^[А-ЯЁ][а-яё]+(?:-[А-ЯЁ][а-яё]+)?\s[А-ЯЁ][а-яё]+(?:-[А-ЯЁ][а-яё]+)?\s[А-ЯЁ][а-яё]+(?:-[А-ЯЁ][а-яё]+)?$";

    public static bool IsValid(string? fullName)
        => fullName is not null && Regex.IsMatch(fullName.Trim(), Pattern);
}
