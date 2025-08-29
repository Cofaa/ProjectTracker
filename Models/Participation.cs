using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProjectTracker.Models
{
    public class Participation
    {
        [Required]
        public string UserId { get; set; } = "";
        [ValidateNever]
        public AppUser User { get; set; } = null!;
        [Required]
        public int ProjectId { get; set; }
        [ValidateNever]
        public Project Project { get; set; } = null!;

    
        [Required, StringLength(30)]
        public string RoleOnProject { get; set; } = "Member";
    }
}
