using System.ComponentModel.DataAnnotations;

namespace TaskFlow.Models
{
    public class Board
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Le nom du tableau est requis")]
        [StringLength(100, ErrorMessage = "Le nom ne peut pas dépasser 100 caractères")]
        public string Name { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "La description ne peut pas dépasser 500 caractères")]
        public string? Description { get; set; }

        public string? Color { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        // Relations
        public virtual ICollection<Column> Columns { get; set; } = new List<Column>();
    }
}
