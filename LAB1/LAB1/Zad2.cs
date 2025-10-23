namespace LAB1;

using System.Text;
using System.Text.RegularExpressions;

class NgramAnalyzer
{
    static void Main(string[] args)
    {
        // Przykład użycia:
        // dotnet run -- -i inputFile.txt -g2 bigrams.txt
        // -i                → określa plik wejściowy z tekstem do analizy
        // -g1/-g2/-g3/-g4  → generowanie n-gramów o rozmiarze 1, 2, 3 lub 4 i zapis do pliku

        // Zmienne przechowujące parametry programu
        string inputFile = "";          // Ścieżka do pliku wejściowego z tekstem do analizy
        int ngramSize = 0;              // Rozmiar n-gramu (1 = pojedyncze znaki, 2 = bigramy, 3 = trigramy, 4 = 4-gramy)
        string outputFile = "";         // Ścieżka do pliku wynikowego ze statystykami
        int referenceNgramSize = 0;     // Zarezerwowane dla przyszłego użycia (porównanie z bazą referencyjną)
        string referenceFile = "";      // Zarezerwowane dla przyszłego użycia (plik z wzorcowymi n-gramami)

        Console.WriteLine("Argumenty: " + string.Join(", ", args));

        // Parsowanie argumentów przekazanych z linii poleceń
        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "-i":
                    inputFile = args[++i]; // Pobranie ścieżki do pliku wejściowego (następny argument)
                    break;
                case "-g1":
                    ngramSize = 1;         // Analiza 1-gramów (pojedyncze znaki)
                    outputFile = args[++i]; 
                    break;
                case "-g2":
                    ngramSize = 2;         // Analiza 2-gramów (bigramy - pary kolejnych znaków)
                    outputFile = args[++i];
                    break;
                case "-g3":
                    ngramSize = 3;         // Analiza 3-gramów (trigramy - trójki kolejnych znaków)
                    outputFile = args[++i];
                    break;
                case "-g4":
                    ngramSize = 4;         // Analiza 4-gramów (czwórki kolejnych znaków)
                    outputFile = args[++i];
                    break;
            }
        }

        // Walidacja wymaganych parametrów - program wymaga wszystkich trzech argumentów
        if (string.IsNullOrEmpty(inputFile) || ngramSize == 0 || string.IsNullOrEmpty(outputFile))
        {
            Console.WriteLine("Błąd: brak wymaganych argumentów!");
            Console.WriteLine("Użycie: program.exe -i inputfile -g1/g2/g3/g4 outputfile");
            Console.WriteLine("Przykład: program.exe -i tekst_jawny.txt -g2 bigramy.txt");
            return; // Zakończenie programu z powodu nieprawidłowych argumentów
        }

        // Wyświetlenie podsumowania konfiguracji programu
        Console.WriteLine($"Plik wejściowy: {inputFile}");
        Console.WriteLine($"Rozmiar n-gramu: {ngramSize}");
        Console.WriteLine($"Plik wyjściowy: {outputFile}");

        try
        {
            // Wczytanie całej zawartości pliku wejściowego w kodowaniu UTF-8
            string text = File.ReadAllText(inputFile, Encoding.UTF8);
            Console.WriteLine($"Wczytano tekst o długości: {text.Length} znaków");

            // Przygotowanie tekstu do analizy (normalizacja: tylko wielkie litery A-Z)
            text = PrepareText(text);
            Console.WriteLine($"Po przygotowaniu: {text.Length} liter");

            // Wygenerowanie wszystkich n-gramów z przygotowanego tekstu
            var ngrams = GenerateNgrams(text, ngramSize);

            // Zapis obliczonych statystyk n-gramów do pliku wyjściowego
            SaveNgramStatistics(ngrams, outputFile);

            // Wyświetlenie statystyk podsumowujących analizę
            Console.WriteLine($"\nWygenerowano statystyki {ngramSize}-gramów do pliku: {outputFile}");
            Console.WriteLine($"Znaleziono {ngrams.Count} unikalnych {ngramSize}-gramów");
            Console.WriteLine($"Łączna liczba {ngramSize}-gramów: {ngrams.Values.Sum()}");

            // Wyświetlenie 10 najczęściej występujących n-gramów w analizowanym tekście
            var top10 = ngrams.OrderByDescending(kvp => kvp.Value).Take(10);
            Console.WriteLine($"\nTop 10 najczęstszych {ngramSize}-gramów:");
            int rank = 1;
            foreach (var kvp in top10)
            {
                Console.WriteLine($"{rank}. {kvp.Key} - {kvp.Value} wystąpień");
                rank++;
            }
        }
        catch (Exception ex)
        {
            // Obsługa błędów (np. brak pliku, brak uprawnień do odczytu, błędne kodowanie)
            Console.WriteLine($"Wystąpił błąd: {ex.Message}");
        }
    }

    /// <summary>
    /// Przygotowuje tekst do analizy n-gramowej poprzez normalizację:
    /// - konwersję wszystkich liter na wielkie (A-Z)
    /// - usunięcie wszystkich znaków niebędących literami (cyfry, spacje, interpunkcja, znaki specjalne)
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
    /// Generuje wszystkie n-gramy z podanego tekstu wraz z licznikiem ich wystąpień.
    /// N-gram to ciąg n kolejnych znaków wyodrębnionych z tekstu metodą przesuwnego okna.
    /// Przykład: dla tekstu "ABCD" i n=2 otrzymamy n-gramy: "AB", "BC", "CD"
    /// </summary>
    /// <param name="text">Przygotowany tekst (po normalizacji, tylko litery A-Z)</param>
    /// <param name="n">Rozmiar n-gramu (liczba kolejnych znaków w ciągu)</param>
    /// <returns>Słownik, gdzie kluczem jest n-gram, a wartością liczba jego wystąpień w tekście</returns>
    static Dictionary<string, int> GenerateNgrams(string text, int n)
    {
        var ngrams = new Dictionary<string, int>();

        // Sprawdzenie czy tekst ma wystarczającą długość do utworzenia n-gramów
        if (text.Length < n)
        {
            Console.WriteLine($"Ostrzeżenie: tekst jest zbyt krótki dla {n}-gramów");
            return ngrams; // Zwrócenie pustego słownika
        }

        // Przesuwanie okna o rozmiarze n po całym tekście, znak po znaku
        for (int i = 0; i <= text.Length - n; i++)
        {
            string ngram = text.Substring(i, n); // Wyodrębnienie n kolejnych znaków

            // Zliczanie wystąpień każdego n-gramu
            if (ngrams.ContainsKey(ngram))
            {
                ngrams[ngram]++; // Zwiększenie licznika dla istniejącego n-gramu
            }
            else
            {
                ngrams[ngram] = 1; // Dodanie nowego n-gramu z licznikiem 1
            }
        }

        return ngrams;
    }

    /// <summary>
    /// Zapisuje statystyki n-gramów do pliku tekstowego.
    /// Format każdej linii: n-gram liczba_wystąpień
    /// N-gramy są posortowane malejąco według liczby wystąpień (najczęstsze na początku).
    /// </summary>
    /// <param name="ngrams">Słownik z n-gramami i ich liczbami wystąpień</param>
    /// <param name="outputFile">Ścieżka do pliku wyjściowego</param>
    static void SaveNgramStatistics(Dictionary<string, int> ngrams, string outputFile)
    {
        // Sortowanie n-gramów malejąco według częstości wystąpień
        var sorted = ngrams.OrderByDescending(kvp => kvp.Value).ToList();

        // Zapis do pliku w kodowaniu UTF-8 (false = nadpisanie pliku, jeśli istnieje)
        using (var writer = new StreamWriter(outputFile, false, Encoding.UTF8))
        {
            foreach (var kvp in sorted)
            {
                // Format: n-gram spacja liczba_wystąpień
                writer.WriteLine($"{kvp.Key} {kvp.Value}");
            }
        }
    }
}