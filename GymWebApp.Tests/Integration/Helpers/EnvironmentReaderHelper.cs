namespace GymWebApp.Tests.Integration.Helpers;

public static class EnvironmentReaderHelper
{
    public static Func<string, string?> FromDictionary(IReadOnlyDictionary<string, string?> values)
    {
        return key => values.TryGetValue(key, out var value) ? value : null;
    }
}
