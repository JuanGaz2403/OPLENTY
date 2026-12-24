using OPlenty.Shared.Constants;
using OPlenty.Shared.Dtos;
using OPlenty.Shared.Enums;

namespace OPlenty.Mobile.Services;

public class SessionService
{
    private const string ApiUrlKey = "oplenty_api_url";

    public static string DefaultApiBaseUrl
    {
        get
        {
#if ANDROID
            return "http://10.0.2.2:5147";
#else
            return "http://localhost:5147";
#endif
        }
    }

    public string ApiBaseUrl
    {
        get => Preferences.Default.Get(ApiUrlKey, DefaultApiBaseUrl);
        set => Preferences.Default.Set(ApiUrlKey, (value ?? DefaultApiBaseUrl).TrimEnd('/'));
    }

    public UserDto? CurrentUser { get; set; } = new()
    {
        FullName = "Técnico de Campo",
        Email = "tecnico@tufinca.com",
        Role = UserRole.Tecnico,
        Initials = "TC"
    };

    public string? Token { get; set; }
    public bool IsOnline { get; set; } = true;
    public int PendingSyncCount { get; set; }
    public string FarmName { get; set; } = OPlentyConstants.DefaultFarmName;
    public string FarmLocation { get; set; } = OPlentyConstants.DefaultFarmLocation;
    public int? PreselectedLotId { get; set; }
}
