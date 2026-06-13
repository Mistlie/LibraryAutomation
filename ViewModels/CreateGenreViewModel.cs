using System.ComponentModel.DataAnnotations;

namespace Library.ViewModels;

public class CreateGenreViewModel
{
    [Required(ErrorMessage = "Введите название жанра")]
    [StringLength(100,
        ErrorMessage = "Название жанра не должно превышать 100 символов")]
    public string Name { get; set; } = string.Empty;
}