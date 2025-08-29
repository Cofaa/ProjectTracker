using System.ComponentModel.DataAnnotations;
namespace ProjectTracker.Models
{
    public class TaskItem
    {
        public int Id { get; set; }
        [Required, StringLength(200)]
        public string Title { get; set; }
        [StringLength(1000)]
        public string? Description { get; set; }
        [Range(1, 10)]
        public int? storyPoints { get; set; }
        [Required]
        public int ProjectId { get; set; }
        public Project Project { get; set; } = null!;

        public int TaskStatusId { get; set; }
        public TaskStatus TaskStatus { get; set; } = null!;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? DueDate { get; set; }

        public ICollection<TaskComment> Comments { get; set; } = new List<TaskComment>();

    }
}
