using System.Text.Json.Serialization;

namespace OPlenty.Shared.Enums;

/// <summary>Estado de salud agronómica de un lote (semáforo del mapa).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<LotHealthStatus>))]
public enum LotHealthStatus
{
    Optimo = 0,
    Alerta = 1,
    Critico = 2
}

/// <summary>Severidad de una alerta de campo.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<AlertSeverity>))]
public enum AlertSeverity
{
    Alerta = 0,
    Alta = 1,
    Critica = 2
}

/// <summary>Ciclo de vida de una alerta (seguimiento, tratamiento y descarte de falsos positivos).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<AlertStatus>))]
public enum AlertStatus
{
    Pendiente = 0,
    EnRevision = 1,
    Atendida = 2,
    Descartada = 3
}

/// <summary>Tipo de nodo IoT desplegado en un lote.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<NodeType>))]
public enum NodeType
{
    SensorSuelo = 0,
    CamaraCultivo = 1
}

/// <summary>Estado operativo de un nodo IoT.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<NodeStatus>))]
public enum NodeStatus
{
    Activo = 0,
    Mantenimiento = 1,
    Inactivo = 2
}

/// <summary>Rol del usuario autenticado.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<UserRole>))]
public enum UserRole
{
    Administrador = 0,
    Tecnico = 1
}

/// <summary>
/// Estado de revisión de una captura de cámara.
/// <c>EnRevision</c> se agrega para reflejar la captura semilla de CAM-02 ("En revisión");
/// en la UI cuenta dentro de la pestaña "Por revisar".
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<CaptureReviewStatus>))]
public enum CaptureReviewStatus
{
    PorRevisar = 0,
    EnRevision = 1,
    Revisada = 2
}
