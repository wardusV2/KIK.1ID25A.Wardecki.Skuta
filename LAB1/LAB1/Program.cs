using System.Text;
using System.Text.RegularExpressions;

class Program
{
    static void Main(string[] args)
    {
        // Zmienne przechowujące parametry programu z linii poleceń
        string mode = "";       // Tryb działania programu: "encrypt" (szyfrowanie) lub "decrypt" (deszyfrowanie)
        string keyFile = "";    // Ścieżka do pliku zawierającego klucz (tablicę podstawień alfabetu)
        string inputFile = "";  // Ścieżka do pliku wejściowego z tekstem do przetworzenia
        string outputFile = ""; // Ścieżka do pliku wyjściowego, gdzie zostanie zapisany wynik

        Console.WriteLine("Argumenty: " + string.Join(", ", args));
        
        // Przykłady uruchomienia:
        // dotnet run -- -d -k keyFile.txt -i Encrypt.txt -o Decrypt.txt   // deszyfrowanie
        // dotnet run -- -e -k keyFile.txt -i inputFile.txt -o Encrypt.txt // szyfrowanie

        // Parsowanie argumentów wiersza poleceń (argumenty mogą występować w dowolnej kolejności)
        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "-e":
                    mode = "encrypt"; // Włączenie trybu szyfrowania
                    break;
                case "-d":
                    mode = "decrypt"; // Włączenie trybu deszyfrowania
                    break;
                case "-k":
                    keyFile = args[++i]; // Pobranie ścieżki do pliku z kluczem (następny argument)
                    break;
                case "-i":
                    inputFile = args[++i]; // Pobranie ścieżki do pliku wejściowego (następny argument)
                    break;
                case "-o":
                    outputFile = args[++i]; // Pobranie ścieżki do pliku wyjściowego (następny argument)
                    break;
            }
        }

        // Walidacja wymaganych parametrów - wszystkie cztery argumenty są obowiązkowe
        if (string.IsNullOrEmpty(mode) || string.IsNullOrEmpty(keyFile) ||
            string.IsNullOrEmpty(inputFile) || string.IsNullOrEmpty(outputFile))
        {
            Console.WriteLine("Błąd: brak wymaganych argumentów!");
            Console.WriteLine("Użycie: program.exe -e/-d -k keyfile -i inputfile -o outputfile");
            return; // Zakończenie programu z powodu nieprawidłowych parametrów
        }

        // Wyświetlenie podsumowania konfiguracji
        Console.WriteLine($"Tryb: {mode}, KeyFile: {keyFile}, InputFile: {inputFile}, OutputFile: {outputFile}");

        try
        {
            // Wczytanie zawartości pliku wejściowego w kodowaniu UTF-8
            string text = File.ReadAllText(inputFile, Encoding.UTF8);
            
            // Przygotowanie tekstu do szyfrowania (normalizacja: tylko wielkie litery A-Z)
            // UWAGA: podczas deszyfrowania tekst nie jest przygotowywany, aby zachować format zaszyfrowanej wiadomości
            if (mode == "encrypt")
            {
                text = PrepareText(text);
            }

            // Wczytanie tablicy podstawieniowej (klucza) z pliku
            var substitutionTable = LoadKey(keyFile);

            // Wykonanie operacji szyfrowania lub deszyfrowania w zależności od wybranego trybu
            string result = mode == "encrypt"
                ? Encrypt(text, substitutionTable)
                : Decrypt(text, substitutionTable);

            // Zapisanie wyniku operacji do pliku wyjściowego w kodowaniu UTF-8
            File.WriteAllText(outputFile, result, Encoding.UTF8);

            // Wyświetlenie komunikatu o pomyślnym zakończeniu operacji
            Console.WriteLine(mode == "encrypt"
                ? $"Zaszyfrowano tekst do pliku: {outputFile}"
                : $"Odszyfrowano tekst do pliku: {outputFile}");
        }
        catch (Exception ex)
        {
            // Obsługa błędów (np. brak pliku, błędny format klucza, problemy z odczytem/zapisem)
            Console.WriteLine($"Wystąpił błąd: {ex.Message}");
        }
    }

    /// <summary>
    /// Przygotowuje tekst do szyfrowania poprzez normalizację:
    /// - konwersję wszystkich liter na wielkie (A-Z)
    /// - usunięcie wszystkich znaków niebędących literami (cyfry, spacje, interpunkcja, znaki specjalne)
    /// Dzięki temu zaszyfrowany tekst zawiera tylko litery alfabetu.
    /// </summary>
    /// <param name="input">Oryginalny tekst wejściowy</param>
    /// <returns>Znormalizowany tekst zawierający wyłącznie wielkie litery A-Z</returns>
    static string PrepareText(string input)
    {
        // Regex usuwa wszystkie znaki oprócz A-Z (po konwersji na wielkie litery)
        string onlyLetters = Regex.Replace(input.ToUpper(), "[^A-Z]", "");
        return onlyLetters;
    }

    /// <summary>
    /// Wczytuje klucz podstawieniowy z pliku.
    /// Format pliku klucza: każda linia zawiera parę znaków oddzielonych spacją lub tabulatorem (np. "A Q").
    /// Pierwszy znak w parze = litera oryginalna (plaintext)
    /// Drugi znak w parze = litera zaszyfrowana (ciphertext)
    /// Plik musi zawierać dokładnie 26 par (po jednej dla każdej litery alfabetu A-Z).
    /// </summary>
    /// <param name="keyFile">Ścieżka do pliku z kluczem</param>
    /// <returns>Słownik mapujący litery oryginalne na zaszyfrowane</returns>
    /// <exception cref="Exception">Zgłasza wyjątek, jeśli klucz nie zawiera wszystkich 26 liter alfabetu</exception>
    static Dictionary<char, char> LoadKey(string keyFile)
    {
        var table = new Dictionary<char, char>();
        var lines = File.ReadAllLines(keyFile);

        // Przetwarzanie każdej linii pliku klucza
        foreach (var line in lines)
        {
            // Podział linii na części oddzielone spacjami lub tabulatorami
            var parts = line.Trim().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            
            // Walidacja: linia musi zawierać dokładnie 2 pojedyncze znaki
            if (parts.Length == 2 && parts[0].Length == 1 && parts[1].Length == 1)
            {
                char from = char.ToUpper(parts[0][0]); // Litera oryginalna (przed szyfrowaniem)
                char to = char.ToUpper(parts[1][0]);   // Litera zaszyfrowana (po szyfrowaniu)
                table[from] = to;
            }
        }

        // Sprawdzenie kompletności klucza - musi zawierać wszystkie 26 liter alfabetu
        if (table.Count != 26)
        {
            throw new Exception("Plik klucza musi zawierać 26 linii (pełny alfabet A–Z).");
        }

        return table;
    }

    /// <summary>
    /// Szyfruje tekst przy użyciu szyfru podstawieniowego (monoalfabetycznego).
    /// Każda litera tekstu jawnego jest zamieniana na odpowiadającą jej literę z klucza.
    /// </summary>
    /// <param name="text">Tekst jawny do zaszyfrowania (tylko litery A-Z)</param>
    /// <param name="key">Słownik podstawień (mapowanie: litera_oryginalna → litera_zaszyfrowana)</param>
    /// <returns>Zaszyfrowany tekst </returns>
    static string Encrypt(string text, Dictionary<char, char> key)
    {
        var sb = new StringBuilder();
        
        // Przetwarzanie każdego znaku tekstu jawnego
        foreach (char c in text)
        {
            if (key.ContainsKey(c))
                sb.Append(key[c]); // Zamiana litery zgodnie z kluczem podstawieniowym
            // Znaki nieznajdujące się w kluczu są pomijane (nie powinny wystąpić po PrepareText)
        }
        
        return sb.ToString();
    }

    /// <summary>
    /// Deszyfruje tekst zaszyfrowany szyfrem podstawieniowym.
    /// Tworzy odwróconą tablicę klucza (litera_zaszyfrowana → litera_oryginalna)
    /// i przywraca oryginalny tekst jawny.
    /// </summary>
    /// <param name="text">Tekst zaszyfrowany (cryptogram)</param>
    /// <param name="key">Słownik podstawień użyty do szyfrowania</param>
    /// <returns>Odszyfrowany tekst jawny</returns>
    static string Decrypt(string text, Dictionary<char, char> key)
    {
        // Utworzenie odwróconego słownika: litera_zaszyfrowana → litera_oryginalna
        var reverseKey = key.ToDictionary(kvp => kvp.Value, kvp => kvp.Key);
        var sb = new StringBuilder();
        
        // Przetwarzanie każdego znaku tekstu zaszyfrowanego
        foreach (char c in text)
        {
            if (reverseKey.ContainsKey(c))
                sb.Append(reverseKey[c]); // Zamiana na oryginalną literę
            // Znaki nieznajdujące się w odwróconym kluczu są pomijane
        }
        
        return sb.ToString();
    }
}