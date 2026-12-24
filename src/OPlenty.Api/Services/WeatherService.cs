using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using OPlenty.Shared.Constants;
using OPlenty.Shared.Dtos;

namespace OPlenty.Api.Services;

public interface IWeatherService
{
    Task<WeatherDto> GetCurrentAsync(CancellationToken ct = default);
}

/// <summary>
/// Clima actual vía OpenWeatherMap (lee <c>OPENWEATHER_API_KEY</c> de User Secrets / variables de entorno).
/// Si no hay clave o falla la red devuelve el fallback del prototipo para Santo Domingo de Los Tsáchilas.
/// </summary>
public class WeatherService(HttpClient http, IConfiguration config, IMemoryCache cache, ILogger<WeatherService> logger) : IWeatherService
{
    private const string CacheKey = "weather:current";

    public async Task<WeatherDto> GetCurrentAsync(CancellationToken ct = default)
    {
        if (cache.TryGetValue(CacheKey, out WeatherDto? cached) && cached is not null)
            return cached;

        var apiKey = config["OPENWEATHER_API_KEY"];
        if (string.IsNullOrWhiteSpace(apiKey))
            return Fallback("Sin OPENWEATHER_API_KEY configurada");

        var lat = config.GetValue("Weather:Latitude", OPlentyConstants.DefaultFarmLatitude).ToString(CultureInfo.InvariantCulture);
        var lon = config.GetValue("Weather:Longitude", OPlentyConstants.DefaultFarmLongitude).ToString(CultureInfo.InvariantCulture);

        try
        {
            using var current = await GetJsonAsync($"https://api.openweathermap.org/data/2.5/weather?lat={lat}&lon={lon}&units=metric&lang=es&appid={apiKey}", ct);
            var root = current.RootElement;

            var main = root.GetProperty("weather")[0].GetProperty("main").GetString() ?? "Clear";
            var description = root.GetProperty("weather")[0].GetProperty("description").GetString();
            var icon = root.GetProperty("weather")[0].GetProperty("icon").GetString();
            var temp = root.GetProperty("main").GetProperty("temp").GetDecimal();
            var humidity = root.GetProperty("main").GetProperty("humidity").GetInt32();
            var windMs = root.GetProperty("wind").GetProperty("speed").GetDecimal();
            var windDeg = root.GetProperty("wind").TryGetProperty("deg", out var deg) ? deg.GetDouble() : 45;

            var rainPct = await TryGetRainProbabilityAsync(lat, lon, apiKey, ct);

            var dto = new WeatherDto
            {
                Location = OPlentyConstants.DefaultFarmLocation,
                Condition = MapCondition(main),
                Description = Capitalize(description),
                TemperatureC = Math.Round(temp, 1),
                WindSpeedKmh = Math.Round(windMs * 3.6m, 0),
                WindDirection = ToCompass(windDeg),
                RainProbabilityPct = rainPct,
                HumidityPct = humidity,
                IconCode = icon,
                Source = "OpenWeatherMap",
                ObservedAt = DateTime.UtcNow
            };
            cache.Set(CacheKey, dto, TimeSpan.FromMinutes(10));
            return dto;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException or InvalidOperationException)
        {
            logger.LogWarning(ex, "OpenWeatherMap no disponible; se usa clima simulado.");
            return Fallback("OpenWeatherMap no disponible");
        }
    }

    private async Task<int> TryGetRainProbabilityAsync(string lat, string lon, string apiKey, CancellationToken ct)
    {
        try
        {
            using var forecast = await GetJsonAsync($"https://api.openweathermap.org/data/2.5/forecast?lat={lat}&lon={lon}&units=metric&cnt=1&appid={apiKey}", ct);
            var pop = forecast.RootElement.GetProperty("list")[0].GetProperty("pop").GetDouble();
            return (int)Math.Round(pop * 100);
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "No se pudo obtener probabilidad de lluvia.");
            return 0;
        }
    }

    private async Task<JsonDocument> GetJsonAsync(string url, CancellationToken ct)
    {
        using var response = await http.GetAsync(url, ct);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        return await JsonDocument.ParseAsync(stream, cancellationToken: ct);
    }

    private WeatherDto Fallback(string reason)
    {
        logger.LogDebug("Clima simulado: {Reason}", reason);
        var dto = new WeatherDto
        {
            Location = OPlentyConstants.DefaultFarmLocation,
            Condition = "Soleado",
            Description = "Cielo mayormente despejado",
            TemperatureC = 27.3m,
            WindSpeedKmh = 12,
            WindDirection = "NE",
            RainProbabilityPct = 0,
            HumidityPct = 74,
            IconCode = "01d",
            Source = "Simulado",
            ObservedAt = DateTime.UtcNow
        };
        cache.Set(CacheKey, dto, TimeSpan.FromMinutes(2));
        return dto;
    }

    private static string MapCondition(string main) => main switch
    {
        "Clear" => "Soleado",
        "Clouds" => "Nublado",
        "Rain" => "Lluvia",
        "Drizzle" => "Llovizna",
        "Thunderstorm" => "Tormenta",
        "Mist" or "Fog" or "Haze" => "Neblina",
        _ => main
    };

    private static string ToCompass(double degrees)
    {
        string[] points = ["N", "NE", "E", "SE", "S", "SO", "O", "NO"];
        return points[(int)Math.Round(((degrees % 360) + 360) % 360 / 45.0) % 8];
    }

    private static string? Capitalize(string? s) =>
        string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0], CultureInfo.GetCultureInfo("es-EC")) + s[1..];
}
