namespace RealEstateAgency.Configuration;

public class MongoDbSettings
{
    public string? ConnectionString { get; set; }
    public string? Host { get; set; }
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string? AppName { get; set; }
    public string DatabaseName { get; set; } = "RealEstateAgencyDb";

    public string BuildConnectionString()
    {
        if (!string.IsNullOrWhiteSpace(ConnectionString))
            return ConnectionString;

        if (string.IsNullOrWhiteSpace(Host))
            return "mongodb://localhost:27017";

        var user = Uri.EscapeDataString(Username ?? string.Empty);
        var password = Uri.EscapeDataString(Password ?? string.Empty);
        var app = string.IsNullOrWhiteSpace(AppName) ? string.Empty : $"&appName={Uri.EscapeDataString(AppName)}";

        return $"mongodb+srv://{user}:{password}@{Host}/?retryWrites=true&w=majority{app}";
    }
}