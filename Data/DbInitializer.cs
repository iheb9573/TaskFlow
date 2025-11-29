using Microsoft.EntityFrameworkCore;
using TaskFlow.Models;

namespace TaskFlow.Data
{
    public static class DbInitializer
    {
        public static void Initialize(ApplicationDbContext context)
        {
            // Appliquer les migrations si nécessaire
            try
            {
                context.Database.Migrate();
            }
            catch
            {
                // Les migrations peuvent échouer si la base de données n'existe pas encore
                // Dans ce cas, elle sera créée au premier accès
            }

            // Vérifier si des données existent déjà
            if (context.Boards.Any())
            {
                return; // La base de données a déjà été initialisée
            }

            // Créer des membres de test
            var members = new Member[]
            {
                new Member { Name = "Jean Dupont", Email = "jean.dupont@example.com", CreatedAt = DateTime.Now },
                new Member { Name = "Marie Martin", Email = "marie.martin@example.com", CreatedAt = DateTime.Now },
                new Member { Name = "Pierre Durand", Email = "pierre.durand@example.com", CreatedAt = DateTime.Now }
            };

            context.Members.AddRange(members);
            context.SaveChanges();

            // Créer un tableau de test avec colonnes par défaut
            var board = new Board
            {
                Name = "Projet Exemple",
                Description = "Un tableau de projet exemple pour démarrer",
                Color = "#3498db",
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };

            context.Boards.Add(board);
            context.SaveChanges();

            // Créer les colonnes par défaut
            var columns = new Column[]
            {
                new Column { Name = "À faire", Position = 0, BoardId = board.Id },
                new Column { Name = "En cours", Position = 1, BoardId = board.Id },
                new Column { Name = "Terminé", Position = 2, BoardId = board.Id }
            };

            context.Columns.AddRange(columns);
            context.SaveChanges();

            // Créer quelques tâches de test
            var tasks = new TaskItem[]
            {
                new TaskItem
                {
                    Title = "Bienvenue dans TaskFlow !",
                    Description = "Ceci est une tâche d'exemple. Vous pouvez la modifier ou la supprimer.",
                    Priority = Priority.Medium,
                    ColumnId = columns[0].Id,
                    AssignedToId = members[0].Id,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                },
                new TaskItem
                {
                    Title = "Créer votre premier tableau",
                    Description = "Utilisez le bouton 'Nouveau tableau' pour créer votre propre projet.",
                    Priority = Priority.High,
                    ColumnId = columns[0].Id,
                    AssignedToId = members[1].Id,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                },
                new TaskItem
                {
                    Title = "Tâche en cours",
                    Description = "Cette tâche est dans la colonne 'En cours'.",
                    Priority = Priority.Medium,
                    ColumnId = columns[1].Id,
                    AssignedToId = members[0].Id,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                }
            };

            context.TaskItems.AddRange(tasks);
            context.SaveChanges();
        }
    }
}
