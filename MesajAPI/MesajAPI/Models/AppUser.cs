using Microsoft.AspNetCore.Identity;

namespace MesajAPI.Models
{
    public class AppUser : IdentityUser
    {
        public string? FirstName { get; set; } = string.Empty;
        public string? LastName { get; set; } = string.Empty;

        public string? ProfileImageUrl { get; set; } = "noimage.jpg";
    }
}