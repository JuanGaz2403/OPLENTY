using OPlenty.Mobile.ViewModels;

namespace OPlenty.Mobile.Views;

public partial class AssistantPage : ContentPage
{
    public AssistantPage(AssistantViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}
