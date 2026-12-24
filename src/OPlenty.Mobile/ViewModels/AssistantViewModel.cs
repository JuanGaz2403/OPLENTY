using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OPlenty.Mobile.Models;
using OPlenty.Mobile.Services;
using OPlenty.Shared.Constants;
using OPlenty.Shared.Dtos;

namespace OPlenty.Mobile.ViewModels;

public partial class AssistantViewModel(IApiClientService api) : ObservableObject
{
    private readonly List<ChatMessageDto> _history = new();

    public ObservableCollection<ChatBubbleItem> Messages { get; } = new()
    {
        new ChatBubbleItem
        {
            Role = "assistant",
            Content = "Hola, soy O'Plenty Assistant. Conozco la humedad, temperatura y estado actual de tus lotes en Finca La Esperanza. ¿Qué deseas revisar?",
            Meta = OPlentyConstants.AiEngineLabel
        }
    };

    [ObservableProperty] private string _inputText = string.Empty;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _statusChip = "O'Plenty IA (Groq + Análisis HSV)";

    [RelayCommand]
    private Task SendChipAsync(string? prompt) => string.IsNullOrWhiteSpace(prompt) ? Task.CompletedTask : SendInternalAsync(prompt);

    [RelayCommand]
    private async Task SendAsync()
    {
        var text = InputText.Trim();
        if (string.IsNullOrWhiteSpace(text)) return;
        InputText = string.Empty;
        await SendInternalAsync(text);
    }

    private async Task SendInternalAsync(string text)
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            Messages.Add(new ChatBubbleItem { Role = "user", Content = text, Meta = "Ahora" });
            _history.Add(new ChatMessageDto { Role = "user", Content = text });

            var res = await api.ChatAsync(new ChatRequestDto { Message = text, History = _history.TakeLast(8).ToList() });
            if (res.Success && res.Data is not null)
            {
                var m = res.Data.Metrics;
                var mode = m.UsedFallback ? "Fallback local" : "Groq Cloud";
                Messages.Add(new ChatBubbleItem
                {
                    Role = "assistant",
                    Content = res.Data.Reply,
                    Meta = $"{mode} · {m.LatencyMs} ms"
                });
                _history.Add(new ChatMessageDto { Role = "assistant", Content = res.Data.Reply });
                StatusChip = $"{OPlentyConstants.AiEngineLabel} · {m.LatencyMs} ms";
            }
            else
            {
                Messages.Add(new ChatBubbleItem
                {
                    Role = "assistant",
                    Content = res.ErrorMessage ?? "No se pudo consultar al asistente sin conexión.",
                    Meta = "Offline"
                });
            }
        }
        finally
        {
            IsBusy = false;
        }
    }
}
