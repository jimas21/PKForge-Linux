using System.Globalization;
using System.Text.Json;
using PKForge.App.Services;
using PKForge.Domain;
using PKForge.Infrastructure;

namespace PKForge.App
{
    /// <summary>
    /// The app's settings in one JSON file, each value kept with its type, so a data archive made on
    /// Android can be read here and the other way round. Written beside the file and renamed over
    /// it: a crash leaves the old settings or the new ones, never half of them.
    /// </summary>
    public static class Preferences
    {
        public static Store Default { get; } = new();

        public sealed class Store
        {
            private readonly Lock _gate = new();
            private Dictionary<string, PreferenceValue>? _values;

            private static string FilePath => Path.Combine(FileSystem.AppDataDirectory, "settings.json");

            public bool ContainsKey(string key) { lock (_gate) return Values.ContainsKey(key); }

            public T Get<T>(string key, T fallback)
            {
                PreferenceValue? stored;
                lock (_gate) stored = Values.GetValueOrDefault(key);
                if (stored is null) return fallback;
                try { return (T)Read(stored, Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T)); }
                catch (Exception error) when (error is FormatException or OverflowException or InvalidCastException or NotSupportedException) { return fallback; }
            }

            public void Set<T>(string key, T value)
            {
                lock (_gate)
                {
                    if (value is null) { if (Values.Remove(key)) Write(); return; }
                    var written = ToValue(key, value);
                    if (Values.TryGetValue(key, out var was) && was == written) return;
                    Values[key] = written;
                    Write();
                }
            }

            public void Remove(string key) { lock (_gate) if (Values.Remove(key)) Write(); }

            internal IReadOnlyList<PreferenceValue> All { get { lock (_gate) return [.. Values.Values]; } }

            internal void Apply(IEnumerable<PreferenceValue> values)
            {
                lock (_gate)
                {
                    foreach (var value in values) Values[value.Key] = value;
                    Write();
                }
            }

            private Dictionary<string, PreferenceValue> Values => _values ??= Load();

            private static Dictionary<string, PreferenceValue> Load()
            {
                try
                {
                    if (File.Exists(FilePath) && JsonSerializer.Deserialize<List<PreferenceValue>>(File.ReadAllText(FilePath)) is { } list)
                        return list.ToDictionary(v => v.Key, StringComparer.Ordinal);
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
                {
                    // Kept aside, never overwritten: the settings start again from their defaults.
                    try { File.Copy(FilePath, FilePath + ".unreadable", overwrite: true); } catch (IOException) { }
                }
                return new(StringComparer.Ordinal);
            }

            private void Write()
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(FilePath))!);
                var temporary = FilePath + ".tmp";
                File.WriteAllText(temporary, JsonSerializer.Serialize(Values.Values.OrderBy(v => v.Key, StringComparer.Ordinal)));
                File.Move(temporary, FilePath, overwrite: true);
            }

            private static object Read(PreferenceValue stored, Type type) =>
                type == typeof(string) ? stored.Value
                : type == typeof(bool) ? stored.Value == "true"
                : type == typeof(DateTime) ? DateTime.FromBinary(long.Parse(stored.Value, CultureInfo.InvariantCulture))
                : Convert.ChangeType(stored.Value, type, CultureInfo.InvariantCulture);

            private static PreferenceValue ToValue(string key, object value) => value switch
            {
                string text => new(key, "string", text),
                bool flag => new(key, "bool", flag ? "true" : "false"),
                int number => new(key, "int", number.ToString(CultureInfo.InvariantCulture)),
                long number => new(key, "long", number.ToString(CultureInfo.InvariantCulture)),
                float number => new(key, "float", number.ToString("R", CultureInfo.InvariantCulture)),
                // MAUI keeps these two the same way on Android.
                double number => new(key, "string", number.ToString("R", CultureInfo.InvariantCulture)),
                DateTime time => new(key, "long", time.ToBinary().ToString(CultureInfo.InvariantCulture)),
                _ => throw new NotSupportedException($"Setting {key} has a type that is not kept: {value.GetType().Name}"),
            };
        }
    }
}

namespace PKForge.App.Services
{
    /// <summary>The desktop half of moving PKForge's data between devices: this machine's settings file.</summary>
    public static partial class AppDataTransfer
    {
        public static IReadOnlyList<PreferenceValue> ReadPreferences() =>
            [.. Preferences.Default.All.OrderBy(v => v.Key, StringComparer.Ordinal)];

        public static void ApplyPreferences(IReadOnlyList<PreferenceValue> values) =>
            Preferences.Default.Apply(DataTransfer.ToApply(values));
    }
}
