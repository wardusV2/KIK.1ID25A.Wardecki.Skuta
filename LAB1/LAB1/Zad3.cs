using System.Text;
using System.Text.RegularExpressions;

class Zad3
{
    static void Main(string[] args)
    {
        // Zmienne do przechowywania argumentów programu
        string inputFile = "";           // Ścieżka do pliku z tekstem wejściowym do analizy
        int ngramSize = 0;               // Rozmiar analizowanych n-gramów (1, 2, 3 lub 4)
        string outputFile = "";          // Ścieżka do pliku wynikowego ze statystykami n-gramów
        int referenceNgramSize = 0;      // Rozmiar n-gramów w pliku referencyjnym (jeśli podano)
        string referenceFile = "";       // Ścieżka do pliku referencyjnego z wzorcowymi n-gramami

        // Przykład uruchomienia:
        // dotnet run -- -i inputFile.txt -g2 bigrams.txt -r2 english_bigrams.txt
        // -i  → określa plik wejściowy
        // -g2 → generowanie bigramów (2-gramów) i zapis do pliku
        // -r2 → plik referencyjny z bigramami wzorcowymi (np. dla języka angielskiego)

        Console.WriteLine("Argumenty: " + string.Join(", ", args));

        // Parsowanie argumentów przekazanych do programu z linii poleceń
        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "-i":
                    inputFile = args[++i]; // Wczytanie nazwy pliku wejściowego
                    break;
                case "-g1":
                    ngramSize = 1;         // Analiza 1-gramów (pojedyncze litery)
                    outputFile = args[++i];
                    break;
                case "-g2":
                    ngramSize = 2;         // Analiza 2-gramów (bigramy)
                    outputFile = args[++i];
                    break;
                case "-g3":
                    ngramSize = 3;         // Analiza 3-gramów (trigramy)
                    outputFile = args[++i];
                    break;
                case "-g4":
                    ngramSize = 4;         // Analiza 4-gramów
                    outputFile = args[++i];
                    break;
                case "-r1":
                    referenceNgramSize = 1; // Plik referencyjny z 1-gramami
                    referenceFile = args[++i];
                    break;
                case "-r2":
                    referenceNgramSize = 2; // Plik referencyjny z 2-gramami
                    referenceFile = args[++i];
                    break;
                case "-r3":
                    referenceNgramSize = 3; // Plik referencyjny z 3-gramami
                    referenceFile = args[++i];
                    break;
                case "-r4":
                    referenceNgramSize = 4; // Plik referencyjny z 4-gramami
                    referenceFile = args[++i];
                    break;
            }
        }

        // Walidacja wymaganych argumentów - program wymaga pliku wejściowego, rozmiaru n-gramu i pliku wyjściowego
        if (string.IsNullOrEmpty(inputFile) || ngramSize == 0 || string.IsNullOrEmpty(outputFile))
        {
            Console.WriteLine("Błąd: brak wymaganych argumentów!");
            Console.WriteLine("Użycie: program.exe -i inputfile -g1/g2/g3/g4 outputfile [-r1/r2/r3/r4 referencefile]");
            Console.WriteLine("Przykład: program.exe -i tekst_jawny.txt -g2 bigramy.txt");
            Console.WriteLine("Przykład z referencją: program.exe -i tekst_jawny.txt -g2 bigramy.txt -r2 english_bigrams.txt");
            return;
        }

        // Wyświetlenie informacji diagnostycznych o parametrach uruchomienia
        Console.WriteLine($"Plik wejściowy: {inputFile}");
        Console.WriteLine($"Rozmiar n-gramu: {ngramSize}");
        Console.WriteLine($"Plik wyjściowy: {outputFile}");

        try
        {
            // Wczytanie bazy referencyjnej n-gramów (jeśli została podana w parametrach)
            Dictionary<string, double> referenceProbabilities = null;
            if (referenceNgramSize > 0 && !string.IsNullOrEmpty(referenceFile))
            {
                // Ostrzeżenie o niezgodności rozmiaru n-gramów
                if (referenceNgramSize != ngramSize)
                {
                    Console.WriteLine($"OSTRZEŻENIE: Rozmiar n-gramów referencyjnych ({referenceNgramSize}) różni się od analizowanych ({ngramSize})");
                }
                
                Console.WriteLine($"\nWczytywanie bazy referencyjnej z pliku: {referenceFile}");
                referenceProbabilities = LoadReferenceProbabilities(referenceFile);
                Console.WriteLine($"Wczytano {referenceProbabilities.Count} n-gramów referencyjnych");
            }

            // Wczytanie zawartości pliku wejściowego
            string text = File.ReadAllText(inputFile, Encoding.UTF8);
            Console.WriteLine($"\nWczytano tekst o długości: {text.Length} znaków");

            // Przygotowanie tekstu do analizy (usunięcie znaków niebędących literami, konwersja na wielkie litery)
            text = PrepareText(text);
            Console.WriteLine($"Po przygotowaniu: {text.Length} liter");

            // Generowanie n-gramów z przygotowanego tekstu
            var ngrams = GenerateNgrams(text, ngramSize);

            // Zapisanie statystyk n-gramów do pliku wyjściowego (z porównaniem do bazy referencyjnej jeśli dostępna)
            SaveNgramStatistics(ngrams, outputFile, referenceProbabilities);

            // Wyświetlenie podsumowania wygenerowanych statystyk
            Console.WriteLine($"\nWygenerowano statystyki {ngramSize}-gramów do pliku: {outputFile}");
            Console.WriteLine($"Znaleziono {ngrams.Count} unikalnych {ngramSize}-gramów");
            Console.WriteLine($"Łączna liczba {ngramSize}-gramów: {ngrams.Values.Sum()}");

            // Wyświetlenie 10 najczęstszych n-gramów wraz z ich prawdopodobieństwami
            var top10 = ngrams.OrderByDescending(kvp => kvp.Value).Take(10);
            Console.WriteLine($"\nTop 10 najczęstszych {ngramSize}-gramów:");
            int rank = 1;
            foreach (var kvp in top10)
            {
                double probability = (double)kvp.Value / ngrams.Values.Sum();
                string refProb = "";
                
                // Dodanie prawdopodobieństwa referencyjnego obok obserwowanego (jeśli dostępne)
                if (referenceProbabilities != null && referenceProbabilities.ContainsKey(kvp.Key))
                {
                    refProb = $" (ref: {referenceProbabilities[kvp.Key]:F8})";
                }
                Console.WriteLine($"{rank}. {kvp.Key} - {kvp.Value} wystąpień (P={probability:F8}){refProb}");
                rank++;
            }
        }
        catch (Exception ex)
        {
            // Obsługa błędów (np. brak plików, problem z odczytem, błędny format danych)
            Console.WriteLine($"Wystąpił błąd: {ex.Message}");
        }
    }

    /// <summary>
    /// Przygotowuje tekst do analizy n-gramowej poprzez:
    /// - konwersję wszystkich liter na wielkie
    /// - usunięcie wszystkich znaków spoza alfabetu A–Z (cyfry, spacje, znaki interpunkcyjne itp.)
    /// </summary>
    /// <param name="input">Oryginalny tekst wejściowy</param>
    /// <returns>Tekst zawierający wyłącznie wielkie litery A–Z</returns>
    static string PrepareText(string input)
    {
        string onlyLetters = Regex.Replace(input.ToUpper(), "[^A-Z]", "");
        return onlyLetters;
    }

    /// <summary>
    /// Generuje wszystkie n-gramy z podanego tekstu.
    /// N-gram to ciąg n kolejnych znaków, np.:
    /// dla tekstu "ABCD" i n=2 otrzymamy: "AB", "BC", "CD"
    /// </summary>
    /// <param name="text">Przygotowany tekst (tylko litery A-Z)</param>
    /// <param name="n">Rozmiar n-gramu (liczba kolejnych znaków)</param>
    /// <returns>Słownik zawierający n-gramy jako klucze i liczby ich wystąpień jako wartości</returns>
    static Dictionary<string, int> GenerateNgrams(string text, int n)
    {
        var ngrams = new Dictionary<string, int>();

        // Sprawdzenie czy tekst jest wystarczająco długi do wygenerowania n-gramów
        if (text.Length < n)
        {
            Console.WriteLine($"Ostrzeżenie: tekst jest zbyt krótki dla {n}-gramów");
            return ngrams;
        }

        // Przesuwanie okna o rozmiarze n po całym tekście znak po znaku
        for (int i = 0; i <= text.Length - n; i++)
        {
            string ngram = text.Substring(i, n);

            // Zliczanie wystąpień każdego n-gramu
            if (ngrams.ContainsKey(ngram))
                ngrams[ngram]++;
            else
                ngrams[ngram] = 1;
        }

        return ngrams;
    }

    /// <summary>
    /// Wczytuje referencyjną bazę n-gramów z ich prawdopodobieństwami z pliku.
    /// Obsługuje dwa formaty danych:
    /// 1. Liczności (wartości > 1) - np. "AB 1234" - funkcja automatycznie przeliczy na prawdopodobieństwa
    /// 2. Prawdopodobieństwa (wartości 0-1) - np. "AB 0.00234" - używane bezpośrednio
    /// </summary>
    /// <param name="referenceFile">Ścieżka do pliku z danymi referencyjnymi</param>
    /// <returns>Słownik z n-gramami jako kluczami i prawdopodobieństwami jako wartościami</returns>
    static Dictionary<string, double> LoadReferenceProbabilities(string referenceFile)
    {
        var probabilities = new Dictionary<string, double>();
        var lines = File.ReadAllLines(referenceFile, Encoding.UTF8);

        // Przetwarzanie każdej linii pliku
        foreach (var line in lines)
        {
            // Podział linii na części (n-gram i wartość liczbowa) oddzielone spacjami lub tabulatorami
            var parts = line.Trim().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2)
            {
                string ngram = parts[0].ToUpper();

                // Próba odczytania jako liczności (liczba całkowita)
                if (long.TryParse(parts[1], out long count))
                {
                    probabilities[ngram] = count;
                }
                // Próba odczytania jako prawdopodobieństwo (liczba zmiennoprzecinkowa)
                else if (double.TryParse(parts[1], System.Globalization.NumberStyles.Float,
                         System.Globalization.CultureInfo.InvariantCulture, out double prob))
                {
                    probabilities[ngram] = prob;
                }
            }
        }

        // Sprawdzenie czy w pliku były liczności (wartości > 1) czy prawdopodobieństwa (wartości 0-1)
        double maxValue = probabilities.Values.Max();

        if (maxValue > 1.0)
        {
            // Automatyczne przeliczenie liczności na prawdopodobieństwa
            long totalCount = (long)probabilities.Values.Sum();
            var converted = new Dictionary<string, double>();

            foreach (var kvp in probabilities)
            {
                converted[kvp.Key] = kvp.Value / totalCount;
            }

            Console.WriteLine($"Przekonwertowano liczności na prawdopodobieństwa (N={totalCount})");
            return converted;
        }

        return probabilities;
    }

    /// <summary>
    /// Zapisuje statystyki n-gramów do pliku wyjściowego w formacie tekstowym.
    /// Format wyjściowy:
    /// # n-gram count probability [reference_probability]
    /// Każda linia zawiera: n-gram, liczbę wystąpień, prawdopodobieństwo oraz opcjonalnie prawdopodobieństwo referencyjne
    /// </summary>
    /// <param name="ngrams">Słownik z n-gramami i ich liczbami wystąpień</param>
    /// <param name="outputFile">Ścieżka do pliku wyjściowego</param>
    /// <param name="referenceProbabilities">Opcjonalny słownik z prawdopodobieństwami referencyjnymi</param>
    static void SaveNgramStatistics(Dictionary<string, int> ngrams, string outputFile, Dictionary<string, double> referenceProbabilities = null)
    {
        // Sortowanie n-gramów malejąco według liczby wystąpień (najbardziej częste na początku)
        var sorted = ngrams.OrderByDescending(kvp => kvp.Value).ToList();
        long totalCount = ngrams.Values.Sum();

        using (var writer = new StreamWriter(outputFile, false, Encoding.UTF8))
        {
            // Zapis nagłówka - zależny od tego, czy dostępna jest baza referencyjna
            if (referenceProbabilities != null)
                writer.WriteLine("# n-gram count probability reference_probability");
            else
                writer.WriteLine("# n-gram count probability");

            // Zapis każdego n-gramu z jego statystykami
            foreach (var kvp in sorted)
            {
                // Obliczenie prawdopodobieństwa empirycznego (obserwowanego w tekście)
                double probability = (double)kvp.Value / totalCount;

                if (referenceProbabilities != null && referenceProbabilities.ContainsKey(kvp.Key))
                {
                    // N-gram występuje w bazie referencyjnej - zapisujemy oba prawdopodobieństwa
                    double refProb = referenceProbabilities[kvp.Key];
                    writer.WriteLine($"{kvp.Key} {kvp.Value} {probability:F8} {refProb:F8}");
                }
                else if (referenceProbabilities != null)
                {
                    // N-gram nie występuje w bazie referencyjnej - zapisujemy 0 jako prawdopodobieństwo referencyjne
                    writer.WriteLine($"{kvp.Key} {kvp.Value} {probability:F8} 0.00000000");
                }
                else
                {
                    // Brak bazy referencyjnej - zapisujemy tylko statystyki z tekstu
                    writer.WriteLine($"{kvp.Key} {kvp.Value} {probability:F8}");
                }
            }
        }
    }
}