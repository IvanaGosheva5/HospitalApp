namespace HospitalApp.ViewModels;

public class UserRoleViewModel
{
    public string Id { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public bool IsAdmin { get; init; }
    public bool IsCurrentUser { get; init; }
}