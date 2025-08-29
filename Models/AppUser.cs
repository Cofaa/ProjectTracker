using Microsoft.AspNetCore.Identity;

namespace ProjectTracker.Models
{
    public class AppUser : IdentityUser
    {
        public string? DisplayName { get; set; }
        public ICollection<Participation> Participations { get; set; } = new List<Participation>();
    }
}
