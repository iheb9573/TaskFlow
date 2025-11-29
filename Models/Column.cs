using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TaskFlow.Models
{
    public class Column
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Le nom de la colonne est requis")]
        [StringLength(50, ErrorMessage = "Le nom ne peut pas dépasser 50 caractères")]
        public string Name { get; set; } = string.Empty;

        public int Position { get; set; } = 0;

        // Relation avec Board
        [Required]
        public int BoardId { get; set; }
        [ForeignKey("BoardId")]
        public virtual Board Board { get; set; } = null!;

        // Relations
        public virtual ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>();
    }
}
