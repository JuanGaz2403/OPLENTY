using OPlenty.Mobile.ViewModels;

namespace OPlenty.Mobile.Views;

public partial class MapPage : ContentPage
{
    private readonly MapViewModel _vm;

    public MapPage(MapViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadAsync();
    }

    private void OnMapNavigating(object? sender, WebNavigatingEventArgs e)
    {
        const string prefix = "oplenty://select-lot/";
        if (e.Url.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            e.Cancel = true;
            if (int.TryParse(e.Url[prefix.Length..], out var lotId))
                _vm.SelectLot(lotId);
        }
    }
}
