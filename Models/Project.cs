using System.ComponentModel.DataAnnotations;

namespace ProjectTracker.Models
{
    public class Project
    {
        public int Id { get; set; }
        [Required, StringLength(120)]
        public string Name { get; set; } = "";
        [StringLength(500)]
        public string? Description { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>();

        public ICollection<Participation> Participants { get; set; } = new List<Participation>();
        //public object Participants { get; internal set; }
    }
}
