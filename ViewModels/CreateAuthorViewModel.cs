using System.ComponentModel.DataAnnotations;

namespace Library.ViewModels;

public class CreateAuthorViewModel
{
    [Required(ErrorMessage = "Введите ФИО автора")]
    [StringLength(200,
        ErrorMessage = "ФИО автора не должно превышать 200 символов")]
    public string FullName { get; set; } = string.Empty;
}