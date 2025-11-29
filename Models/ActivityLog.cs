using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TaskFlow.Models
{
    public class ActivityLog
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string Action { get; set; } = string.Empty; // "Created", "Moved", "Updated", "Deleted"

        [Required]
        [StringLength(500)]
        public string Description { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Relation avec TaskItem
        [Required]
        public int TaskItemId { get; set; }
        [ForeignKey("TaskItemId")]
        public virtual TaskItem TaskItem { get; set; } = null!;

        // Relation avec Member (Utilisateur qui a effectué l'action)
        [Required]
        public int UserId { get; set; }
        [ForeignKey("UserId")]
        public virtual Member User { get; set; } = null!;
    }
}
