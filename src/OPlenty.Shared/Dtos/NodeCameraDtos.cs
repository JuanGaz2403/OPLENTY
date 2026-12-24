using System.ComponentModel.DataAnnotations;
using OPlenty.Shared.Enums;

namespace OPlenty.Shared.Dtos;

// ---------- Módulo 2: Nodos IoT (sensores y cámaras) ----------

public class IoTNodeDto
{
    public int Id { get; set; }
    public int LandLotId { get; set; }
    public string? LandLotName { get; set; }
    public string Code { get; set; } = string.Empty;
    public NodeType Type { get; set; }
    public NodeStatus Status { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public int SamplingIntervalMinutes { get; set; }
    public DateTime? LastSeenAt { get; set; }
    public bool IsOnline { get; set; }
}

public class IoTNodeUpsertDto
{
    [Required]
    public int LandLotId { get; set; }

    [Required, StringLength(20)]
    public string Code { get; set; } = string.Empty;

    public NodeType Type { get; set; }
    public NodeStatus Status { get; set; } = NodeStatus.Activo;

    [Range(-90, 90)]
    public double Latitude { get; set; }

    [Range(-180, 180)]
    public double Longitude { get; set; }

    [Range(1, 1440)]
    public int SamplingIntervalMinutes { get; set; } = 15;
}

// ---------- Módulo 2: Capturas de cámara ----------

public class CameraCaptureDto
{
    public int Id { get; set; }
    public int IoTNodeId { get; set; }
    public string? CameraCode { get; set; }
    public int LandLotId { get; set; }
    public string? LandLotName { get; set; }
    public string? CropName { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string AiSummaryTitle { get; set; } = string.Empty;
    public string? AiSummaryDetail { get; set; }
    /// <summary>Nulo cuando el dictamen IA no detecta anomalías.</summary>
    public AlertSeverity? Severity { get; set; }
    public CaptureReviewStatus ReviewStatus { get; set; }
    public DateTime CapturedAt { get; set; }
}

public class CameraCaptureUpsertDto
{
    [Required]
    public int IoTNodeId { get; set; }

    /// <summary>Si se omite se toma el lote del nodo.</summary>
    public int? LandLotId { get; set; }

    [Required, StringLength(500)]
    public string ImageUrl { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string AiSummaryTitle { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? AiSummaryDetail { get; set; }

    public AlertSeverity? Severity { get; set; }
    public CaptureReviewStatus ReviewStatus { get; set; } = CaptureReviewStatus.PorRevisar;
    public DateTime? CapturedAt { get; set; }
}

public class CaptureReviewUpdateDto
{
    public CaptureReviewStatus ReviewStatus { get; set; } = CaptureReviewStatus.Revisada;
}

public class CameraOverviewDto
{
    public int TotalCameras { get; set; }
    public int ActiveCameras { get; set; }
    public int TotalCaptures { get; set; }
    public int PendingReview { get; set; }
    public int Reviewed { get; set; }
}
