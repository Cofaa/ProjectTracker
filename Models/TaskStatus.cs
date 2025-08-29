using System.ComponentModel.DataAnnotations;

namespace ProjectTracker.Models
{
    public class TaskStatus
    {
        public int Id { get; set; }
        [Required, StringLength(40)]
        public string Name { get; set; } = ""; // e.g., To Do, In Progress, Done
        public ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>();
    }
}
