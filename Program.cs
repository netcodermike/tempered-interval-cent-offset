using System.Text.Json;

try
{
    if (args.Length != 1)
        throw new ArgumentException("Pass one path to a JSON input file, such as sample.json.");
    string path = Path.GetFullPath(args[0]);
    using var data = JsonDocument.Parse(File.ReadAllText(path));
    CheckFields(data.RootElement);
    Console.WriteLine(JsonSerializer.Serialize(
        Analyze(data.RootElement),
        new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
    return 0;
}
catch (Exception error) when (error is IOException or JsonException or FormatException
                               or ArgumentException or InvalidOperationException
                               or KeyNotFoundException or ArithmeticException)
{
    Console.Error.WriteLine(error.Message);
    return 2;
}

static string RequiredText(JsonElement item, string property)
{
    string? value = item.GetProperty(property).GetString();
    if (string.IsNullOrWhiteSpace(value))
        throw new ArgumentException($"{property} needs a value.");
    return value;
}

static void CheckFields(JsonElement node)
{
    if (node.ValueKind == JsonValueKind.Array)
    {
        foreach (var item in node.EnumerateArray()) CheckFields(item);
    }
    else if (node.ValueKind == JsonValueKind.Object)
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var field in node.EnumerateObject())
        {
            if (!keys.Add(field.Name)) throw new ArgumentException($"Duplicate field: {field.Name}");
            CheckFields(field.Value);
        }
    }
}

static object Analyze(JsonElement input)
{
    double tolerance = input.TryGetProperty("toleranceCents", out JsonElement option) ? option.GetDouble() : 5;
    if (!double.IsFinite(tolerance) || tolerance is < 0 or > 1200)
        throw new ArgumentException("Tolerance must be between zero and 1200 cents.");
    var names = new HashSet<string>(StringComparer.Ordinal);
    var results = input.GetProperty("pairs").EnumerateArray().Select(pair =>
    {
        string label = RequiredText(pair, "label").Trim();
        int semitones = pair.GetProperty("expectedSemitones").GetInt32();
        double from = pair.GetProperty("fromHz").GetDouble();
        double to = pair.GetProperty("toHz").GetDouble();
        if (!names.Add(label) || semitones is < -120 or > 120 || !ValidFrequency(from) || !ValidFrequency(to))
            throw new ArgumentException("Use unique labels, positive finite frequencies, and -120 to 120 semitones.");
        double measured = 1200 * (Math.Log2(to) - Math.Log2(from));
        double expected = semitones * 100.0;
        double deviation = measured - expected;
        string comparison = Math.Abs(deviation) <= 1e-9 ? "on-target"
            : deviation > 0 ? "higher" : "lower";
        return new
        {
            Label = label, MeasuredCents = Display(measured), ExpectedCents = expected,
            DeviationCents = Display(deviation),
            RawDeviationCents = deviation, Comparison = comparison,
            WithinTolerance = Math.Abs(deviation) <= tolerance + 1e-9
        };
    }).ToArray();
    return new { MaximumDeviationCents = results.Max(item => (double?)Math.Abs(item.DeviationCents)), ToleranceCents = tolerance, OutsideTolerance = results.Count(item => !item.WithinTolerance), Results = results };
}

static bool ValidFrequency(double value) => double.IsFinite(value) && value > 0;
static double Display(double value) => Math.Abs(value) < 0.00005 ? 0 : Math.Round(value, 4, MidpointRounding.AwayFromZero);
