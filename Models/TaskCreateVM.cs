using System.ComponentModel.DataAnnotations;

namespace ProjectTracker.Models
{
    public class TaskCreateVM
    {
        public int ProjectId { get; set; }
        [Required] public string Title { get; set; } = "";
        public string? Description { get; set; }
        public int? TaskStatusId { get; set; }
        public DateTime? DueDate { get; set; }
        public int? StoryPoints { get; set; } // samo za formu
    }
}
