# DESIGN_SYSTEM.md — Identidad Visual O'Plenty

## 1. Personalidad Visual
Estética limpia, agrícola moderna y editorial ("Smart Crop & Field Intelligence"). Mucho aire visual, contraste entre un menú lateral verde abisal oscuro y un lienzo crema muy suave con tarjetas blancas nítidas. Evitar el look genérico de plantilla Bootstrap.

## 2. Paleta de Colores (Tokens)
Usar estas mismas variables en `OPlenty.Web/wwwroot/css/oplenty-theme.css` y en `OPlenty.Mobile/Resources/Styles/Colors.xaml`:

| Token | Hex | Uso |
| :--- | :--- | :--- |
| `--bg-sidebar` | `#122B20` | Menú lateral fijo Web, barra lateral/splash Móvil |
| `--bg-sidebar-active` | `#234535` | Ítem activo en menú lateral (píldora redondeada) |
| `--brand-primary` | `#1F6E43` | Botones primarios ("Iniciar Sesión", "Analizar con IA", "+ Añadir terreno") |
| `--brand-primary-hover` | `#185735` | Estado hover de botones primarios |
| `--bg-canvas` | `#F6F7F4` | Fondo general de la aplicación |
| `--bg-card` | `#FFFFFF` | Tarjetas de KPIs, lotes, formularios y alertas |
| `--border-subtle` | `#E6E8E3` | Bordes suaves de 1px en tarjetas e inputs |
| `--text-primary` | `#18221D` | Títulos y cifras principales |
| `--text-secondary` | `#5B6660` | Subtítulos, etiquetas y metadatos |
| `--status-optimo-bg` | `#E6F4EA` | Fondo badge "Óptimo" / Sin alerta |
| `--status-optimo-text` | `#1B6E43` | Texto y borde polígono Óptimo (`#22C55E` en mapa) |
| `--status-alerta-bg` | `#FEF3C7` | Fondo badge "Alerta" / Banner "Hoy, prioriza el agua" |
| `--status-alerta-text` | `#B45309` | Texto y borde polígono Alerta (`#EAB308` en mapa) |
| `--status-critico-bg` | `#FEE2E2` | Fondo badge "Crítico" |
| `--status-critico-text` | `#B91C1C` | Texto y borde polígono Crítico (`#EF4444` en mapa) |

## 3. Tipografía y Geometría
- **Fuente:** `Inter` o `Plus Jakarta Sans` (con fallback `system-ui, -apple-system, sans-serif`). Cargar en local si es posible para funcionar offline.
- **Radios de borde:** Tarjetas `14px`, botones e inputs `10px`, badges/píldoras `999px`.
- **Sombras:** Muy sutiles (`0 2px 8px rgba(18, 43, 32, 0.04)`).
- **Logo:** Icono minimalista lineal de brote/hoja + texto `O'Plenty` (subtítulo `INTELIGENCIA DE CAMPO` en sidebar).

## 4. Estructura de Pantallas Web (ASP.NET Core MVC)
1. **Login / Recuperar Acceso:** Split screen 50/50. Izquierda: foto de cultivo a sangre completa con overlay verde oscuro y texto "Cada dato cuenta. Cada cosecha importa." Derecha: fondo `--bg-canvas` con tarjeta blanca centrada "Tu campo te espera".
2. **Shell Principal (`_Layout.cshtml`):**
   - Sidebar izquierdo fijo (`240px`, fondo `--bg-sidebar`) con secciones principales (`Inicio`, `Mapa Interactivo`, `Asistente IA`) y `GESTIÓN DEL CAMPO` (`Diagnóstico IA`, `Cámaras y monitoreo`, `Alertas`, `Terrenos y cultivos`). Pie del sidebar con tarjeta oscura `Campo conectado · Finca La Esperanza · 27,4 ha · 3 lotes`.
   - Topbar limpia con ubicación (`Finca La Esperanza / Santo Domingo de Los Tsáchilas`), hora de actualización, campana de alertas y avatar `MR`.
3. **Inicio (Dashboard):** Saludo "Una mirada a tu campo", 3 KPIs grandes (Humedad media `46%`, Temperatura media `27,3 °C`, Clima `Soleado`), grilla de 3 tarjetas de lotes con foto y badge de cámara `CAM-0X · EN VIVO`, y banner inferior amarillo "Hoy, prioriza el agua" con botón `Consultar al asistente →`.
4. **Mapa Interactivo:** "Tu campo, en perspectiva", mapa satelital con polígonos coloreados (verde/amarillo/rojo), marcadores de sensores/cámaras, tarjeta flotante al hacer clic con botón `Diagnosticar con IA` y panel derecho `Tus lotes`.
5. **Asistente IA (`O'Plenty Assistant`):** Drawer lateral derecho superpuesto (o vista dedicada) mostrando chip `Conectado a Groq IA · HSV`, resumen de lotes, soporte de foto + pregunta, y chips rápidos (`Estado Lote 1`, `Riego hoy`).
6. **Diagnóstico Fitosanitario IA:** Dos columnas: izquierda formulario (`Analiza una planta`: terreno, cultivo, subida de foto, síntomas, duración, botón `Analizar con IA`); derecha `Resultado orientativo` con evidencia de sensores, métricas técnicas (latencia y ahorro de tokens HSV), otras causas y bloque `Qué hacer ahora`.
7. **Gestión de Alertas:** 3 contadores superiores (Crítica, Alta, Activas), barra de filtros, listado de alertas a la izquierda (botones `Revisar`, `Marcar atendida`, `Descartar`) y panel derecho `Umbrales y notificaciones` editable.
8. **Terrenos y Cultivos:** 3 métricas (`27,4 ha`, `3 Terrenos`, `3 Cultivos`), listado de tarjetas de lotes a la izquierda y formularios simultáneos a la derecha (`Añadir terreno` y `Añadir cultivo`).
9. **Centro de Monitoreo de Cámaras:** 3 métricas, pestañas (`Todas`, `Por revisar`, `Revisadas`) y tarjetas de capturas con dictamen orientativo de IA y botón `Marcar revisada`.

## 5. Estructura Móvil (.NET MAUI)
- Misma paleta exacta en `Colors.xaml`.
- Login en columna vertical única con botón amplio para una sola mano.
- Navegación con riel lateral compacto de íconos verde oscuro (`#122B20`) o tab bar inferior, manteniendo el pie de contexto `Finca La Esperanza / Santo Domingo de Los Tsáchilas`.
- Pantallas en columna única vertical optimizada para toque rápido en terreno.

## 6. Regla de Coherencia de Textos
En todas las etiquetas reales de la aplicación mostrar **O'Plenty IA (Groq + Análisis HSV)** en lugar de etiquetas antiguas de prototipo que digan "Google AI / Gemini" o "Datos de ejemplo".