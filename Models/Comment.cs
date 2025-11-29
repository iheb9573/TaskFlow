using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TaskFlow.Models
{
    public class Comment
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Le contenu du commentaire est requis")]
        [StringLength(1000, ErrorMessage = "Le commentaire ne peut pas dépasser 1000 caractères")]
        public string Content { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Relation avec TaskItem
        [Required]
        public int TaskItemId { get; set; }
        [ForeignKey("TaskItemId")]
        public virtual TaskItem TaskItem { get; set; } = null!;

        // Relation avec Member (Auteur)
        [Required]
        public int AuthorId { get; set; }
        [ForeignKey("AuthorId")]
        public virtual Member Author { get; set; } = null!;
    }
}
