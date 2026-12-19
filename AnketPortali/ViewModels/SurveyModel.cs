using System.ComponentModel.DataAnnotations;

namespace AnketPortali.ViewModels
{
    public class SurveyModel:BaseModel
    {


        [Display(Name = "Anket Başlığı")]
        [Required(ErrorMessage = "Anket Başlığı Giriniz!")]
        public string Title { get; set; }



        [Display(Name = "Açıklama")]
        [Required(ErrorMessage = "Açıklama Giriniz!")]
        public string Description { get; set; }


        [Display(Name = "Kategori")]
        public int CategoryId { get; set; }

        public string ? CategoryName { get; set; }

        public string? UserId { get; set; }

        [Display(Name = "Oluşturan")]
        public string ? UserFullName { get; set; }

        [Display(Name = "Soru Sayısı")]
        public int QuestionCount { get; set; }

    }
}
