namespace OPlenty.Shared.Constants;

/// <summary>Constantes compartidas entre API, Web MVC y Mobile MAUI.</summary>
public static class OPlentyConstants
{
    public const string AppName = "O'Plenty";
    public const string AppTagline = "Smart Crop & Field Intelligence";

    /// <summary>Etiqueta oficial a mostrar en la UI para el motor de IA (ver DESIGN_SYSTEM.md §6).</summary>
    public const string AiEngineLabel = "O'Plenty IA (Groq + Análisis HSV)";

    public const string GroqModel = "openai/gpt-oss-20b";
    public const string GroqEndpoint = "https://api.groq.com/openai/v1/chat/completions";

    public const string DefaultFarmName = "Finca La Esperanza";
    public const string DefaultFarmLocation = "Santo Domingo de Los Tsáchilas";
    public const double DefaultFarmLatitude = -0.2530;
    public const double DefaultFarmLongitude = -79.1754;

    public static class Routes
    {
        public const string AuthLogin = "api/auth/login";
        public const string AuthRecover = "api/auth/recover";
        public const string DashboardSummary = "api/dashboard/summary";
        public const string Lots = "api/lots";
        public const string Crops = "api/crops";
        public const string Nodes = "api/nodes";
        public const string Cameras = "api/cameras";
        public const string Alerts = "api/alerts";
        public const string AlertSettings = "api/alerts/settings";
        public const string TelemetryIngest = "api/telemetry/ingest";
        public const string AiDiagnose = "api/ai/diagnose";
        public const string AiDiagnostics = "api/ai/diagnostics";
        public const string AiChat = "api/ai/chat";
    }
}
