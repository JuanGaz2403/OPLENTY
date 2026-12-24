using OPlenty.Shared.Enums;

namespace OPlenty.Shared.Rules;

/// <summary>
/// Reglas agronómicas compartidas (API + MAUI offline) para calcular el estado de un lote.
/// <list type="bullet">
/// <item>Humedad ≥ umbral → <see cref="LotHealthStatus.Optimo"/>.</item>
/// <item>Humedad &lt; umbral → <see cref="LotHealthStatus.Alerta"/>.</item>
/// <item>Humedad &lt; umbral y además (humedad ≤ 30 %, temperatura ≥ 30 °C o humedad &lt; 70 % del umbral)
/// → <see cref="LotHealthStatus.Critico"/> (estrés hídrico).</item>
/// </list>
/// Con los datos semilla: Lote 1 (68 %/50 %) Óptimo, Lote 2 (42 %/45 %, 27 °C) Alerta, Lote 3 (28 %/30 %, 31 °C) Crítico.
/// </summary>
public static class HealthRules
{
    public const decimal CriticalMoistureFloorPct = 30m;
    public const decimal CriticalTemperatureC = 30m;
    public const decimal CriticalThresholdRatio = 0.70m;

    public static LotHealthStatus Evaluate(decimal soilMoisturePct, decimal temperatureC, decimal moistureThresholdPct)
    {
        if (soilMoisturePct >= moistureThresholdPct)
            return LotHealthStatus.Optimo;

        var critical = soilMoisturePct <= CriticalMoistureFloorPct
                       || temperatureC >= CriticalTemperatureC
                       || soilMoisturePct < moistureThresholdPct * CriticalThresholdRatio;

        return critical ? LotHealthStatus.Critico : LotHealthStatus.Alerta;
    }

    /// <summary>Severidad de alerta derivada del estado y del nivel base configurado en los umbrales.</summary>
    public static AlertSeverity ToAlertSeverity(LotHealthStatus status, AlertSeverity configuredLevel = AlertSeverity.Alta) =>
        status == LotHealthStatus.Critico ? AlertSeverity.Critica : configuredLevel;

    public static string RecommendedActionFor(LotHealthStatus status) => status switch
    {
        LotHealthStatus.Optimo => "Crecimiento saludable. Mantener el riego.",
        LotHealthStatus.Alerta => "Humedad baja. Programar riego hoy.",
        _ => "Estrés hídrico. Revisar riego y hojas."
    };

    public static string ToDisplay(this LotHealthStatus status) => status switch
    {
        LotHealthStatus.Optimo => "Óptimo",
        LotHealthStatus.Alerta => "Alerta",
        _ => "Crítico"
    };

    public static string ToDisplay(this AlertSeverity severity) => severity switch
    {
        AlertSeverity.Alerta => "Alerta",
        AlertSeverity.Alta => "Alta",
        _ => "Crítica"
    };

    public static string ToDisplay(this AlertStatus status) => status switch
    {
        AlertStatus.Pendiente => "Pendiente",
        AlertStatus.EnRevision => "En revisión",
        AlertStatus.Atendida => "Atendida",
        _ => "Descartada"
    };

    public static bool IsOpen(this AlertStatus status) =>
        status is AlertStatus.Pendiente or AlertStatus.EnRevision;
}
