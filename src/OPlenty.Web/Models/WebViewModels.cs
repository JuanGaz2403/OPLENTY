using System.ComponentModel.DataAnnotations;
using OPlenty.Shared.Constants;
using OPlenty.Shared.Dtos;
using OPlenty.Shared.Enums;

namespace OPlenty.Web.Models;

public class ShellViewModel
{
    public string FarmName { get; set; } = OPlentyConstants.DefaultFarmName;
    public string FarmLocation { get; set; } = OPlentyConstants.DefaultFarmLocation;
    public decimal TotalHectares { get; set; } = 27.4m;
    public int LotCount { get; set; }
    public int ActiveAlertsCount { get; set; }
    public DateTime? LastUpdatedAt { get; set; }
    public string UserName { get; set; } = "María Rodríguez";
    public string UserRole { get; set; } = "Administrador";
    public string UserInitials { get; set; } = "MR";
    public string ActiveController { get; set; } = "Home";
    public bool ApiOnline { get; set; } = true;
    public string? ApiError { get; set; }
    public List<LotSummaryDto> Lots { get; set; } = new();
}

public class LoginViewModel
{
    [Required(ErrorMessage = "Ingresa tu correo electrónico.")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa tu contraseña.")]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; } = true;
    public string? ReturnUrl { get; set; }
    public string? ErrorMessage { get; set; }
    public bool ApiOffline { get; set; }
}

public class RecoverViewModel
{
    [Required(ErrorMessage = "Ingresa tu correo electrónico.")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
    public string Email { get; set; } = string.Empty;

    public string? ResultMessage { get; set; }
    public string? ErrorMessage { get; set; }
    public bool Submitted { get; set; }
}

public class DashboardViewModel
{
    public DashboardSummaryDto? Summary { get; set; }
    public string? ErrorMessage { get; set; }
    public bool IsOffline { get; set; }
}

public class MapViewModel
{
    public List<LandLotDto> Lots { get; set; } = new();
    public List<IoTNodeDto> Nodes { get; set; } = new();
    public int? SelectedLotId { get; set; }
    public string? ErrorMessage { get; set; }
    public bool IsOffline { get; set; }
}

public class AssistantViewModel
{
    public List<LotSummaryDto> Lots { get; set; } = new();
    public WeatherDto? Weather { get; set; }
    public string? ErrorMessage { get; set; }
    public bool IsOffline { get; set; }
}

public class DiagnosticPageViewModel
{
    public List<LandLotDto> Lots { get; set; } = new();
    public List<PhytosanitaryDiagnosticDto> History { get; set; } = new();
    public PhytosanitaryDiagnosticDto? CurrentResult { get; set; }
    public int SelectedLotId { get; set; }
    public string CropName { get; set; } = string.Empty;
    public string SymptomsText { get; set; } = "Bordes amarillos y manchas en las hojas. Algunas hojas se ven decaídas.";
    public string DurationText { get; set; } = "Desde hace 2 días";
    public string? HsvJson { get; set; }
    public string? ImageUrl { get; set; } = "/images/hoja-ejemplo.svg";
    public string? ErrorMessage { get; set; }
    public bool IsOffline { get; set; }
}

public class AlertsPageViewModel
{
    public AlertCountersDto Counters { get; set; } = new();
    public List<FieldAlertDto> Alerts { get; set; } = new();
    public List<AlertSettingsDto> Settings { get; set; } = new();
    public List<LandLotDto> Lots { get; set; } = new();
    public List<string> CropNames { get; set; } = new();
    public int? FilterLotId { get; set; }
    public string? FilterCrop { get; set; }
    public AlertStatus? FilterStatus { get; set; }
    public AlertSeverity? FilterSeverity { get; set; }
    public string? ErrorMessage { get; set; }
    public bool IsOffline { get; set; }
}

public class LotsCropsPageViewModel
{
    public List<LandLotDto> Lots { get; set; } = new();
    public List<CropDto> Crops { get; set; } = new();
    public decimal TotalHectares => Lots.Sum(l => l.AreaHectares);
    public string? ErrorMessage { get; set; }
    public bool IsOffline { get; set; }
}

public class NodesPageViewModel
{
    public List<IoTNodeDto> Nodes { get; set; } = new();
    public List<LandLotDto> Lots { get; set; } = new();
    public int? SelectedLotId { get; set; }
    public List<SensorReadingDto> InitialReadings { get; set; } = new();
    public decimal SelectedLotThreshold { get; set; } = 45m;
    public int ActiveCount => Nodes.Count(n => n.Status == NodeStatus.Activo);
    public int MaintenanceCount => Nodes.Count(n => n.Status != NodeStatus.Activo);
    public string? ErrorMessage { get; set; }
    public bool IsOffline { get; set; }
}

public class CamerasPageViewModel
{
    public CameraOverviewDto Overview { get; set; } = new();
    public List<CameraCaptureDto> AllCaptures { get; set; } = new();
    public List<CameraCaptureDto> Captures { get; set; } = new();
    public List<LandLotDto> Lots { get; set; } = new();
    public string ActiveTab { get; set; } = "todas";
    public int? FilterLotId { get; set; }
    public string? FilterCamera { get; set; }
    public AlertSeverity? FilterSeverity { get; set; }
    public int AllCount => AllCaptures.Count;
    public int PendingCount => AllCaptures.Count(c => c.ReviewStatus != CaptureReviewStatus.Revisada);
    public int ReviewedCount => AllCaptures.Count(c => c.ReviewStatus == CaptureReviewStatus.Revisada);
    public string? ErrorMessage { get; set; }
    public bool IsOffline { get; set; }
}
