using System.Text;
using System.Text.RegularExpressions;

class Zad3
{
    static void Main(string[] args)
    {
        // Inicjalizacja zmiennych do przechowywania parametrów z linii poleceń
        string inputFile = "";              // Ścieżka do pliku wejściowego z tekstem
        int ngramSize = 0;                  // Rozmiar n-gramów do wygenerowania (1-4)
        string outputFile = "";             // Ścieżka do pliku wyjściowego ze statystykami
        int referenceNgramSize = 0;         // Rozmiar n-gramów w bazie referencyjnej
        string referenceFile = "";          // Ścieżka do pliku z bazą referencyjną
        bool computeChiSquared = false;     // Flaga określająca czy obliczyć test chi-kwadrat

        Console.WriteLine("Argumenty: " + string.Join(", ", args));

        // Parsowanie argumentów wiersza poleceń
        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "-i":  // Plik wejściowy
                    inputFile = args[++i];
                    break;
                case "-g1": // Generowanie 1-gramów (pojedyncze litery)
                    ngramSize = 1;
                    outputFile = args[++i];
                    break;
                case "-g2": // Generowanie 2-gramów (bigramy)
                    ngramSize = 2;
                    outputFile = args[++i];
                    break;
                case "-g3": // Generowanie 3-gramów (trigramy)
                    ngramSize = 3;
                    outputFile = args[++i];
                    break;
                case "-g4": // Generowanie 4-gramów
                    ngramSize = 4;
                    outputFile = args[++i];
                    break;
                case "-r1": // Plik referencyjny z 1-gramami
                    referenceNgramSize = 1;
                    referenceFile = args[++i];
                    break;
                case "-r2": // Plik referencyjny z 2-gramami
                    referenceNgramSize = 2;
                    referenceFile = args[++i];
                    break;
                case "-r3": // Plik referencyjny z 3-gramami
                    referenceNgramSize = 3;
                    referenceFile = args[++i];
                    break;
                case "-r4": // Plik referencyjny z 4-gramami
                    referenceNgramSize = 4;
                    referenceFile = args[++i];
                    break;
                case "-s":  // Oblicz test chi-kwadrat
                    computeChiSquared = true;
                    break;
            }
        }

        // Walidacja wymaganych parametrów
        if (string.IsNullOrEmpty(inputFile) || ngramSize == 0 || string.IsNullOrEmpty(outputFile))
        {
            Console.WriteLine("Błąd: brak wymaganych argumentów!");
            Console.WriteLine("Użycie: program.exe -i inputfile -g1/g2/g3/g4 outputfile [-r1/r2/r3/r4 referencefile] [-s]");
            return;
        }

        // Wyświetlenie informacji o parametrach
        Console.WriteLine($"Plik wejściowy: {inputFile}");
        Console.WriteLine($"Rozmiar n-gramu: {ngramSize}");
        Console.WriteLine($"Plik wyjściowy: {outputFile}");

        try
        {
            // Wczytanie bazy referencyjnej (jeśli została podana)
            Dictionary<string, double> referenceProbabilities = null;
            if (referenceNgramSize > 0 && !string.IsNullOrEmpty(referenceFile))
            {
                // Sprawdzenie zgodności rozmiaru n-gramów
                if (referenceNgramSize != ngramSize)
                {
                    Console.WriteLine($"OSTRZEŻENIE: Rozmiar n-gramów referencyjnych ({referenceNgramSize}) różni się od analizowanych ({ngramSize})");
                }

                Console.WriteLine($"\nWczytywanie bazy referencyjnej z pliku: {referenceFile}");
                referenceProbabilities = LoadReferenceProbabilities(referenceFile);
                Console.WriteLine($"Wczytano {referenceProbabilities.Count} n-gramów referencyjnych");
            }

            // Wczytanie tekstu z pliku wejściowego
            string text = File.ReadAllText(inputFile, Encoding.UTF8);
            Console.WriteLine($"\nWczytano tekst o długości: {text.Length} znaków");

            // Przygotowanie tekstu (usunięcie znaków innych niż litery)
            text = PrepareText(text);
            Console.WriteLine($"Po przygotowaniu: {text.Length} liter");

            // Generowanie n-gramów z tekstu
            var ngrams = GenerateNgrams(text, ngramSize);

            // Zapis statystyk do pliku wyjściowego
            SaveNgramStatistics(ngrams, outputFile, referenceProbabilities);

            // Wyświetlenie podsumowania
            Console.WriteLine($"\nWygenerowano statystyki {ngramSize}-gramów do pliku: {outputFile}");
            Console.WriteLine($"Znaleziono {ngrams.Count} unikalnych {ngramSize}-gramów");
            Console.WriteLine($"Łączna liczba {ngramSize}-gramów: {ngrams.Values.Sum()}");

            // Wyświetlenie top 10 najczęstszych n-gramów
            var top10 = ngrams.OrderByDescending(kvp => kvp.Value).Take(10);
            Console.WriteLine($"\nTop 10 najczęstszych {ngramSize}-gramów:");
            int rank = 1;
            foreach (var kvp in top10)
            {
                double probability = (double)kvp.Value / ngrams.Values.Sum();
                string refProb = "";
                
                // Dodanie prawdopodobieństwa referencyjnego, jeśli dostępne
                if (referenceProbabilities != null && referenceProbabilities.ContainsKey(kvp.Key))
                {
                    refProb = $" (ref: {referenceProbabilities[kvp.Key]:F8})";
                }
                
                Console.WriteLine($"{rank}. {kvp.Key} - {kvp.Value} wystąpień (P={probability:F8}){refProb}");
                rank++;
            }

            // Obliczenie testu chi-kwadrat (jeśli wybrano opcję -s)
            if (computeChiSquared)
            {
                if (referenceProbabilities == null)
                {
                    Console.WriteLine("\nBłąd: test χ² wymaga podania bazy referencyjnej (-rX).");
                }
                else
                {
                    double chiSquared = ComputeChiSquared(ngrams, referenceProbabilities);
                    Console.WriteLine($"\nWartość testu χ²: {chiSquared:F8}");
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Wystąpił błąd: {ex.Message}");
        }
    }

    /// <summary>
    /// Przygotowuje tekst do analizy - usuwa wszystkie znaki oprócz liter i konwertuje na wielkie litery
    /// </summary>
    /// <param name="input">Tekst wejściowy</param>
    /// <returns>Tekst zawierający tylko wielkie litery A-Z</returns>
    static string PrepareText(string input)
    {
        // Konwersja na wielkie litery i usunięcie wszystkich znaków niebędących literami A-Z
        string onlyLetters = Regex.Replace(input.ToUpper(), "[^A-Z]", "");
        return onlyLetters;
    }

    /// <summary>
    /// Generuje wszystkie n-gramy z podanego tekstu
    /// </summary>
    /// <param name="text">Tekst do analizy</param>
    /// <param name="n">Rozmiar n-gramu (długość sekwencji znaków)</param>
    /// <returns>Słownik z n-gramami i ich liczbą wystąpień</returns>
    static Dictionary<string, int> GenerateNgrams(string text, int n)
    {
        var ngrams = new Dictionary<string, int>();

        // Sprawdzenie czy tekst jest wystarczająco długi
        if (text.Length < n)
        {
            Console.WriteLine($"Ostrzeżenie: tekst jest zbyt krótki dla {n}-gramów");
            return ngrams;
        }

        // Przejście po tekście z oknem przesuwnym o rozmiarze n
        for (int i = 0; i <= text.Length - n; i++)
        {
            string ngram = text.Substring(i, n);
            
            // Zliczanie wystąpień n-gramu
            if (ngrams.ContainsKey(ngram))
                ngrams[ngram]++;
            else
                ngrams[ngram] = 1;
        }

        return ngrams;
    }

    /// <summary>
    /// Wczytuje prawdopodobieństwa n-gramów z pliku referencyjnego
    /// </summary>
    /// <param name="referenceFile">Ścieżka do pliku z danymi referencyjnymi</param>
    /// <returns>Słownik z n-gramami i ich prawdopodobieństwami</returns>
    static Dictionary<string, double> LoadReferenceProbabilities(string referenceFile)
    {
        var probabilities = new Dictionary<string, double>();
        var lines = File.ReadAllLines(referenceFile, Encoding.UTF8);

        foreach (var line in lines)
        {
            // Pomijanie pustych linii i komentarzy
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#"))
                continue;

            // Podział linii na części (n-gram i wartość)
            var parts = line.Trim().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            
            if (parts.Length >= 2)
            {
                string ngram = parts[0].ToUpper();
                
                // Próba parsowania jako liczba całkowita (liczność)
                if (long.TryParse(parts[1], out long count))
                {
                    probabilities[ngram] = count;
                }
                // Próba parsowania jako liczba zmiennoprzecinkowa (prawdopodobieństwo)
                else if (double.TryParse(parts[1].Replace(',', '.'), 
                    System.Globalization.NumberStyles.Float, 
                    System.Globalization.CultureInfo.InvariantCulture, out double prob))
                {
                    probabilities[ngram] = prob;
                }
            }
        }

        // Konwersja liczności na prawdopodobieństwa (jeśli wartości > 1.0)
        double maxValue = probabilities.Values.Max();
        if (maxValue > 1.0)
        {
            double total = probabilities.Values.Sum();
            var converted = new Dictionary<string, double>();
            
            foreach (var kvp in probabilities)
                converted[kvp.Key] = kvp.Value / total;
            
            Console.WriteLine($"Przekonwertowano liczności na prawdopodobieństwa (N={total})");
            return converted;
        }

        return probabilities;
    }

    /// <summary>
    /// Zapisuje statystyki n-gramów do pliku wyjściowego
    /// </summary>
    /// <param name="ngrams">Słownik z n-gramami i ich liczbą wystąpień</param>
    /// <param name="outputFile">Ścieżka do pliku wyjściowego</param>
    /// <param name="referenceProbabilities">Opcjonalne prawdopodobieństwa referencyjne</param>
    static void SaveNgramStatistics(Dictionary<string, int> ngrams, string outputFile, 
        Dictionary<string, double> referenceProbabilities = null)
    {
        // Sortowanie n-gramów malejąco według liczby wystąpień
        var sorted = ngrams.OrderByDescending(kvp => kvp.Value).ToList();
        long totalCount = ngrams.Values.Sum();

        using (var writer = new StreamWriter(outputFile, false, Encoding.UTF8))
        {
            // Zapis nagłówka
            if (referenceProbabilities != null)
                writer.WriteLine("# n-gram count probability reference_probability");
            else
                writer.WriteLine("# n-gram count probability");

            // Zapis każdego n-gramu z jego statystykami
            foreach (var kvp in sorted)
            {
                double probability = (double)kvp.Value / totalCount;

                if (referenceProbabilities != null && referenceProbabilities.ContainsKey(kvp.Key))
                {
                    // Zapis z prawdopodobieństwem referencyjnym
                    double refProb = referenceProbabilities[kvp.Key];
                    writer.WriteLine($"{kvp.Key} {kvp.Value} {probability:F8} {refProb:F8}");
                }
                else if (referenceProbabilities != null)
                {
                    // N-gram nie występuje w bazie referencyjnej
                    writer.WriteLine($"{kvp.Key} {kvp.Value} {probability:F8} 0.00000000");
                }
                else
                {
                    // Zapis bez danych referencyjnych
                    writer.WriteLine($"{kvp.Key} {kvp.Value} {probability:F8}");
                }
            }
        }
    }

    /// <summary>
    /// Oblicza wartość testu chi-kwadrat porównując obserwowane n-gramy z rozkładem referencyjnym
    /// </summary>
    /// <param name="ngrams">Obserwowane n-gramy i ich liczności</param>
    /// <param name="referenceProbabilities">Oczekiwane prawdopodobieństwa z bazy referencyjnej</param>
    /// <returns>Wartość statystyki chi-kwadrat</returns>
    static double ComputeChiSquared(Dictionary<string, int> ngrams, 
        Dictionary<string, double> referenceProbabilities)
    {
        double totalCount = ngrams.Values.Sum();
        double chiSquared = 0.0;

        foreach (var kvp in ngrams)
        {
            string ngram = kvp.Key;
            double Ci = kvp.Value;  // Obserwowana liczność (Counted/Observed)

            // Sprawdzenie czy n-gram istnieje w bazie referencyjnej
            if (referenceProbabilities.TryGetValue(ngram, out double Pi))
            {
                double Ei = totalCount * Pi;  // Oczekiwana liczność (Expected)
                
                // Wzór chi-kwadrat: Σ((Ci - Ei)² / Ei)
                if (Ei > 0)
                    chiSquared += Math.Pow(Ci - Ei, 2) / Ei;
            }
        }

        return chiSquared;
    }
}