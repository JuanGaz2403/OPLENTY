using OPlenty.Mobile.ViewModels;

namespace OPlenty.Mobile.Views;

public partial class DiagnosticPage : ContentPage
{
    private readonly DiagnosticViewModel _vm;

    public DiagnosticPage(DiagnosticViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadAsync();
    }
}
