using Microsoft.AspNetCore.Html;

namespace OPlenty.Web.Infrastructure;

/// <summary>Íconos SVG lineales locales (cero dependencia de CDN).</summary>
public static class SvgIcons
{
    private static IHtmlContent Svg(string body, int size = 18, string css = "") =>
        new HtmlString($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{size}\" height=\"{size}\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.8\" stroke-linecap=\"round\" stroke-linejoin=\"round\" class=\"{css}\" aria-hidden=\"true\">{body}</svg>");

    public static IHtmlContent Sprout(int size = 22) => Svg(
        "<path d=\"M7 20h10\"/><path d=\"M10 20c5.5-2.5.8-6.4 3-10\"/><path d=\"M9.5 9.4c1.1.8 1.8 2.2 2.3 3.7-2 .4-3.5.4-4.8-.3-1.2-.6-2.3-1.9-3-4.2 2.8-.5 4.4 0 5.5.8Z\"/><path d=\"M14.1 6a7 7 0 0 0-1.1 4c1.9-.1 3.3-.6 4.3-1.4 1-1 1.6-2.3 1.7-4.6-2.7.1-4 1-4.9 2Z\"/>",
        size);

    public static IHtmlContent Grid(int size = 18) => Svg(
        "<rect x=\"3\" y=\"3\" width=\"7\" height=\"7\" rx=\"1.5\"/><rect x=\"14\" y=\"3\" width=\"7\" height=\"7\" rx=\"1.5\"/><rect x=\"14\" y=\"14\" width=\"7\" height=\"7\" rx=\"1.5\"/><rect x=\"3\" y=\"14\" width=\"7\" height=\"7\" rx=\"1.5\"/>",
        size);

    public static IHtmlContent Map(int size = 18) => Svg(
        "<path d=\"M3 6l6-3 6 3 6-3v15l-6 3-6-3-6 3z\"/><path d=\"M9 3v15\"/><path d=\"M15 6v15\"/>",
        size);

    public static IHtmlContent Sparkles(int size = 18) => Svg(
        "<path d=\"M12 3l1.9 5.1L19 10l-5.1 1.9L12 17l-1.9-5.1L5 10l5.1-1.9L12 3z\"/><path d=\"M19 3v4M21 5h-4M5 17v4M7 19H3\"/>",
        size);

    public static IHtmlContent Scan(int size = 18) => Svg(
        "<path d=\"M3 7V5a2 2 0 0 1 2-2h2M17 3h2a2 2 0 0 1 2 2v2M21 17v2a2 2 0 0 1-2 2h-2M7 21H5a2 2 0 0 1-2-2v-2\"/><circle cx=\"12\" cy=\"12\" r=\"3\"/>",
        size);

    public static IHtmlContent Camera(int size = 18) => Svg(
        "<path d=\"M14.5 4h-5L7 7H4a2 2 0 0 0-2 2v9a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2V9a2 2 0 0 0-2-2h-3l-2.5-3z\"/><circle cx=\"12\" cy=\"13\" r=\"3\"/>",
        size);

    public static IHtmlContent Bell(int size = 18) => Svg(
        "<path d=\"M6 8a6 6 0 0 1 12 0c0 7 3 9 3 9H3s3-2 3-9\"/><path d=\"M10.3 21a1.94 1.94 0 0 0 3.4 0\"/>",
        size);

    public static IHtmlContent Cpu(int size = 18) => Svg(
        "<rect x=\"6\" y=\"6\" width=\"12\" height=\"12\" rx=\"2\"/><rect x=\"9\" y=\"9\" width=\"6\" height=\"6\"/><path d=\"M9 2v4M15 2v4M9 18v4M15 18v4M2 9h4M2 15h4M18 9h4M18 15h4\"/>",
        size);

    public static IHtmlContent Pin(int size = 16) => Svg(
        "<path d=\"M20 10c0 6-8 12-8 12s-8-6-8-12a8 8 0 0 1 16 0Z\"/><circle cx=\"12\" cy=\"10\" r=\"3\"/>",
        size);

    public static IHtmlContent Droplet(int size = 18) => Svg(
        "<path d=\"M12 2.7l5.7 5.7a8 8 0 1 1-11.3 0z\"/>",
        size);

    public static IHtmlContent Thermometer(int size = 18) => Svg(
        "<path d=\"M14 4v10.5a4 4 0 1 1-4 0V4a2 2 0 0 1 4 0Z\"/>",
        size);

    public static IHtmlContent Sun(int size = 18) => Svg(
        "<circle cx=\"12\" cy=\"12\" r=\"4\"/><path d=\"M12 2v2M12 20v2M4.93 4.93l1.41 1.41M17.66 17.66l1.41 1.41M2 12h2M20 12h2M6.34 17.66l-1.41 1.41M19.07 4.93l-1.41 1.41\"/>",
        size);

    public static IHtmlContent AlertTriangle(int size = 18) => Svg(
        "<path d=\"m21.73 18-8-14a2 2 0 0 0-3.48 0l-8 14A2 2 0 0 0 4 21h16a2 2 0 0 0 1.73-3Z\"/><path d=\"M12 9v4M12 17h.01\"/>",
        size);

    public static IHtmlContent Calendar(int size = 15) => Svg(
        "<rect x=\"3\" y=\"4\" width=\"18\" height=\"18\" rx=\"2\"/><path d=\"M16 2v4M8 2v4M3 10h18\"/>",
        size);

    public static IHtmlContent Check(int size = 16) => Svg(
        "<path d=\"M20 6 9 17l-5-5\"/>",
        size);

    public static IHtmlContent Eye(int size = 16) => Svg(
        "<path d=\"M2 12s3-7 10-7 10 7 10 7-3 7-10 7-10-7-10-7Z\"/><circle cx=\"12\" cy=\"12\" r=\"3\"/>",
        size);

    public static IHtmlContent Logout(int size = 16) => Svg(
        "<path d=\"M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4\"/><polyline points=\"16 17 21 12 16 7\"/><line x1=\"21\" y1=\"12\" x2=\"9\" y2=\"12\"/>",
        size);

    public static IHtmlContent Upload(int size = 16) => Svg(
        "<path d=\"M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4\"/><polyline points=\"17 8 12 3 7 8\"/><line x1=\"12\" y1=\"3\" x2=\"12\" y2=\"15\"/>",
        size);

    public static IHtmlContent Trash(int size = 15) => Svg(
        "<path d=\"M3 6h18\"/><path d=\"M19 6v14a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V6\"/><path d=\"M8 6V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2\"/>",
        size);

    public static IHtmlContent Edit(int size = 15) => Svg(
        "<path d=\"M17 3a2.85 2.83 0 1 1 4 4L7.5 20.5 2 22l1.5-5.5Z\"/>",
        size);

    public static IHtmlContent Plus(int size = 16) => Svg(
        "<path d=\"M5 12h14M12 5v14\"/>",
        size);

    public static IHtmlContent X(int size = 18) => Svg(
        "<path d=\"M18 6 6 18M6 6l12 12\"/>",
        size);

    public static IHtmlContent Send(int size = 16) => Svg(
        "<path d=\"m5 12 7-7 7 7\"/><path d=\"M12 19V5\"/>",
        size);

    public static IHtmlContent Mail(int size = 16) => Svg(
        "<rect width=\"20\" height=\"16\" x=\"2\" y=\"4\" rx=\"2\"/><path d=\"m22 7-8.97 5.7a1.94 1.94 0 0 1-2.06 0L2 7\"/>",
        size);

    public static IHtmlContent Lock(int size = 16) => Svg(
        "<rect width=\"18\" height=\"11\" x=\"3\" y=\"11\" rx=\"2\"/><path d=\"M7 11V7a5 5 0 0 1 10 0v4\"/>",
        size);

    public static IHtmlContent Shield(int size = 15) => Svg(
        "<path d=\"M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10\"/><path d=\"m9 12 2 2 4-4\"/>",
        size);

    public static IHtmlContent Paperclip(int size = 16) => Svg(
        "<path d=\"m21.44 11.05-9.19 9.19a6 6 0 0 1-8.49-8.49l8.57-8.57A4 4 0 1 1 18 8.84l-8.59 8.57a2 2 0 0 1-2.83-2.83l8.49-8.48\"/>",
        size);

    public static IHtmlContent Sliders(int size = 16) => Svg(
        "<line x1=\"4\" x2=\"4\" y1=\"21\" y2=\"14\"/><line x1=\"4\" x2=\"4\" y1=\"10\" y2=\"3\"/><line x1=\"12\" x2=\"12\" y1=\"21\" y2=\"12\"/><line x1=\"12\" x2=\"12\" y1=\"8\" y2=\"3\"/><line x1=\"20\" x2=\"20\" y1=\"21\" y2=\"16\"/><line x1=\"20\" x2=\"20\" y1=\"12\" y2=\"3\"/><line x1=\"2\" x2=\"6\" y1=\"14\" y2=\"14\"/><line x1=\"10\" x2=\"14\" y1=\"8\" y2=\"8\"/><line x1=\"18\" x2=\"22\" y1=\"16\" y2=\"16\"/>",
        size);

    public static IHtmlContent Radio(int size = 16) => Svg(
        "<path d=\"M4.9 19.1C1 15.2 1 8.8 4.9 4.9\"/><path d=\"M7.8 16.2c-2.3-2.3-2.3-6.1 0-8.5\"/><circle cx=\"12\" cy=\"12\" r=\"2\"/><path d=\"M16.2 7.8c2.3 2.3 2.3 6.1 0 8.5\"/><path d=\"M19.1 4.9C23 8.8 23 15.1 19.1 19\"/>",
        size);

    public static IHtmlContent ArrowUpRight(int size = 14) => Svg(
        "<path d=\"M7 17 17 7\"/><path d=\"M7 7h10v10\"/>",
        size);

    public static IHtmlContent Menu(int size = 20) => Svg(
        "<line x1=\"4\" x2=\"20\" y1=\"12\" y2=\"12\"/><line x1=\"4\" x2=\"20\" y1=\"6\" y2=\"6\"/><line x1=\"4\" x2=\"20\" y1=\"18\" y2=\"18\"/>",
        size);

    public static IHtmlContent Maximize(int size = 14) => Svg(
        "<path d=\"M15 3h6v6M9 21H3v-6M21 3l-7 7M3 21l7-7\"/>",
        size);

    public static IHtmlContent Clock(int size = 14) => Svg(
        "<circle cx=\"12\" cy=\"12\" r=\"10\"/><polyline points=\"12 6 12 12 16 14\"/>",
        size);

    public static IHtmlContent Dollar(int size = 16) => Svg(
        "<line x1=\"12\" x2=\"12\" y1=\"2\" y2=\"22\"/><path d=\"M17 5H9.5a3.5 3.5 0 0 0 0 7h5a3.5 3.5 0 0 1 0 7H6\"/>",
        size);
}
