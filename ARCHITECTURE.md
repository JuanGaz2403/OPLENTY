# ARCHITECTURE.md — O'Plenty: Smart Crop & Field Intelligence

## 1. Visión del Sistema
O'Plenty es una plataforma multiplataforma de agricultura de precisión para pequeños y medianos agricultores. Combina telemetría de suelo (humedad y temperatura), monitoreo visual de cultivos, mapas geoespaciales, alertas tempranas, proyecciones básicas de rentabilidad e inteligencia artificial fitosanitaria con bajo consumo de tokens.

## 2. Stack Tecnológico Estricto (NO sustituir)
- **Backend Central:** ASP.NET Core Web API, Entity Framework Core, SQL Server (LocalDB / Express para desarrollo).
- **Aplicación Web (Administrador Agrícola):** ASP.NET Core MVC con vistas Razor (.cshtml), CSS personalizado local (`wwwroot/css/oplenty-theme.css`) y JavaScript vanilla con mapa interactivo (Leaflet.js satelital o Google Maps JS API).
  - **PROHIBIDO:** React, Vue, Angular, Next.js, Node.js o estilos por defecto de Bootstrap sin personalizar.
- **Aplicación Móvil (Técnico de Campo):** .NET MAUI (XAML + C#, patrón MVVM), persistencia local offline en SQLite (`sqlite-net-pcl`), cámara nativa y extracción cromática local HSV con `SkiaSharp`.
- **Librería Compartida:** `OPlenty.Shared` (DTOs, Enums y contratos JSON compartidos entre API, MVC y MAUI).
- **APIs Externas:**
  - **IA Fitosanitaria y Asistente:** Groq Cloud API (`openai/gpt-oss-20b`) recibiendo contexto de sensores + histograma/promedios HSV extraídos localmente (con fallback determinístico local si no hay API Key o conexión).
  - **Clima:** OpenWeatherMap API (con fallback simulado local si no hay API Key).
- **Seguridad:** No guardar API Keys en `appsettings.json` ni subirlas a Git. Leer desde User Secrets o variables de entorno (`GROQ_API_KEY`, `OPENWEATHER_API_KEY`).

## 3. Estructura del Monorepo

    OPlenty/
    ├── OPlenty.sln
    ├── ARCHITECTURE.md
    ├── DESIGN_SYSTEM.md
    ├── design-refs/
    │   ├── web/
    │   └── mobile/
    ├── src/
    │   ├── OPlenty.Shared/       # DTOs, Enums, constantes
    │   ├── OPlenty.Api/          # Web API, EF Core, SQL Server, SeedData, Servicios IA/Clima
    │   ├── OPlenty.Web/          # ASP.NET Core MVC (Admin Agrícola)
    │   └── OPlenty.Mobile/       # .NET MAUI (Técnico de Campo, MVVM, SQLite, SkiaSharp)
    └── simulator/                # Script o consola ligera para disparar telemetría IoT en demo

## 4. Roles y Distribución de Responsabilidades
- **Administrador Agrícola (Web MVC):** Gestión completa CRUD de finca, terrenos/lotes, cultivos, nodos IoT, umbrales de alertas, auditoría de cámaras, diagnóstico IA y asistente conversacional.
- **Técnico de Campo (Móvil MAUI):** Login, resumen de lotes, mapa satelital (`WebView` reutilizable), captura de foto de hoja con cámara nativa + cálculo HSV local (SkiaSharp) + diagnóstico IA, asistente móvil, alertas y respaldo/sincronización offline en SQLite.

## 5. Modelo de Datos y 3 Módulos CRUD Obligatorios

### Enums Unificados (en `OPlenty.Shared`)
- `LotHealthStatus`: `Optimo`, `Alerta`, `Critico`
- `AlertSeverity`: `Alerta`, `Alta`, `Critica`
- `AlertStatus`: `Pendiente`, `EnRevision`, `Atendida`, `Descartada` (cubre seguimiento/tratamiento y descarte de falsos positivos)
- `NodeType`: `SensorSuelo`, `CamaraCultivo`
- `NodeStatus`: `Activo`, `Mantenimiento`, `Inactivo`

### Entidades Principales (SQL Server + EF Core)
1. **Farm (Finca):** `Id`, `Name`, `Location`, `TotalHectares`.
2. **User (Auth simple / Identity):** `Id`, `FullName`, `Email`, `PasswordHash`, `Role` (`Administrador` | `Tecnico`).
3. **LandLot (Terreno/Lote — Módulo 1 CRUD):** `Id`, `FarmId`, `Name`, `AreaHectares`, `Location`, `BoundaryGeoJson` (polígono de coordenadas), `HealthStatus`, `MoistureThresholdPct`, `EstimatedMonthlyProfitUsd`.
4. **Crop (Cultivo — Módulo 1 CRUD):** `Id`, `LandLotId`, `Name`, `Variety`, `AreaHectares`, `PlantingDate`, `PhenologicalStage`, `RecommendedAction`.
5. **IoTNode (Sensores y Cámaras — Módulo 2 CRUD):** `Id`, `LandLotId`, `Code` (ej. `CAM-01`, `SEN-01`), `Type`, `Status`, `Latitude`, `Longitude`, `SamplingIntervalMinutes`, `LastSeenAt`.
6. **SensorReading (Telemetría):** `Id`, `IoTNodeId`, `LandLotId`, `SoilMoisturePct`, `TemperatureC`, `RecordedAt`.
7. **CameraCapture (Galería):** `Id`, `IoTNodeId`, `LandLotId`, `ImageUrl`, `AiSummaryTitle`, `AiSummaryDetail`, `Severity`, `ReviewStatus` (`PorRevisar` | `Revisada`), `CapturedAt`.
8. **PhytosanitaryDiagnostic (Módulo 3 CRUD):** `Id`, `LandLotId`, `CropName`, `ImageUrl`, `SymptomsText`, `DurationText`, `HsvJsonSummary`, `SoilMoistureSnapshot`, `TemperatureSnapshot`, `AiResultTitle`, `AiResultDetail`, `OtherPossibleCauses`, `RecommendedStepsJson`, `LatencyMs`, `EstimatedTokenSavingsPct`, `CreatedAt`.
9. **FieldAlert (Módulo 3 CRUD):** `Id`, `LandLotId`, `Title`, `Description`, `Severity`, `Status`, `SoilMoisturePct`, `TemperatureC`, `TechnicianNotes`, `CreatedAt`, `ResolvedAt`.
10. **AlertSettings (Umbrales):** `Id`, `LandLotId`, `MoistureThresholdPct`, `SeverityLevel`, `NotifyInApp`, `NotifyEmail`, `RecipientEmail`.

## 6. Datos Semilla Obligatorios (`SeedData`)
Al iniciar `OPlenty.Api` con base vacía, precargar exactamente el escenario del prototipo:
- **Finca:** `Finca La Esperanza` — `Santo Domingo de Los Tsáchilas` (`27.4 ha` totales).
- **Usuarios demo:**
  - Admin: `admin@tufinca.com` / `OPlenty2026!` (María Rodríguez - Administradora)
  - Técnico: `tecnico@tufinca.com` / `OPlenty2026!` (Técnico de Campo)
- **Lotes, Cultivos y Telemetría inicial:**
  1. **Lote 1** — Maíz (`12.4 ha`), Humedad `68%`, Temp `24 °C`, Estado `Optimo`, Umbral `50%`, Cámara `CAM-01`, Sensor `SEN-01`, Acción: "Crecimiento saludable. Mantener el riego."
  2. **Lote 2** — Trigo (`8.2 ha`), Humedad `42%`, Temp `27 °C`, Estado `Alerta`, Umbral `45%`, Cámara `CAM-02`, Sensor `SEN-02`, Acción: "Humedad baja. Programar riego hoy."
  3. **Lote 3** — Tomate (`6.8 ha`), Humedad `28%`, Temp `31 °C`, Estado `Critico`, Umbral `30%`, Cámara `CAM-03`, Sensor `SEN-03`, Acción: "Estrés hídrico. Revisar riego y hojas."
- **Alertas iniciales activas (2):**
  - Crítica / Pendiente en Lote 3 (Tomate): "Estrés hídrico — 28 % de humedad · 31 °C".
  - Alta / En revisión en Lote 2 (Trigo): "Humedad baja — 42 % de humedad · 27 °C".
- **Capturas de cámara iniciales (3):** `CAM-03` (Posible estrés hídrico, Por revisar), `CAM-02` (Humedad baja; vigilar el cultivo, En revisión), `CAM-01` (Sin anomalías visibles relevantes, Revisada).

## 7. Endpoints Clave de `OPlenty.Api`
- `POST /api/auth/login` y `POST /api/auth/recover` (simulado limpio)
- `GET /api/dashboard/summary` (promedios: 46% humedad, 27.3 °C, clima + lista de lotes + proyección económica)
- CRUD completo: `/api/lots`, `/api/crops`, `/api/nodes`, `/api/alerts`, `/api/alerts/settings`, `/api/cameras`
- `POST /api/telemetry/ingest` (recibe lecturas IoT o del simulador, recalcula estado del lote y crea alerta automática si baja del umbral)
- `POST /api/ai/diagnose` (recibe lote, síntomas y resumen HSV o imagen; consulta Groq Cloud `openai/gpt-oss-20b` con JSON estructurado + fallback)
- `POST /api/ai/chat` (O'Plenty Assistant: inyecta telemetría real actual de todos los lotes en el system prompt)