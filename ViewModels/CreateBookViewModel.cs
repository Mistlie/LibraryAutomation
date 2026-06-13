using System.ComponentModel.DataAnnotations;

namespace Library.ViewModels;

public class CreateBookViewModel
{
    [Required(ErrorMessage = "Введите название книги")]
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    [Range(1000, 2026,
        ErrorMessage = "Год должен быть в диапазоне от 1000 до 2026")]
    public short? YearPublished { get; set; }

    [RegularExpression(
        @"^\d{10}(\d{3})?$",
        ErrorMessage = "ISBN должен содержать 10 или 13 цифр")]
    public string? Isbn { get; set; }

    [Required(ErrorMessage = "Выберите автора")]
    public int AuthorId { get; set; }

    [Required(ErrorMessage = "Выберите жанр")]
    public int GenreId { get; set; }

    [Range(1, 1000,
        ErrorMessage = "Количество экземпляров должно быть от 1 до 1000")]
    public int CopiesCount { get; set; } = 1;
}