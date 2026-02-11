namespace XRFramework.Auth.Shared.Models
{
    public class AddUserModel
    {
        public string? UserName { get; set; }
        public string? Password { get; set; }
        public long Permissions { get; set; }
    }
}