using OPlenty.Mobile.ViewModels;

namespace OPlenty.Mobile.Views;

public partial class RecoverPage : ContentPage
{
    public RecoverPage(RecoverViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}
