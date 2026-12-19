using System.ComponentModel.DataAnnotations;

namespace AnketPortali.ViewModels
{
    public class RoleModel
    {
        public string? Id { get; set; }

        [Display(Name = "Rol Adı")]
        [Required(ErrorMessage = "Rol Adı Giriniz!")]
        public string Name { get; set; }

        [Display(Name = "Kullanıcı Sayısı")]
        public int UserCount { get; set; }
    }
}
