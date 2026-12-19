using System.ComponentModel.DataAnnotations;

namespace AspCoreFirstApp.Models
{
    public class Genre
    {
        public Guid Id { get; set; }

        [Required(ErrorMessage = "Le nom du genre est obligatoire.")]
        [Display(Name = "Nom")]
        public string Name { get; set; } = string.Empty;

        public ICollection<Movie> Movies { get; set; } = new List<Movie>();
    }
}
