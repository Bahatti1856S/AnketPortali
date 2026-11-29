using System.ComponentModel.DataAnnotations;

namespace AnketPortali.ViewModels
{
    public class QuestionModel:BaseModel
    {


        [Display(Name = "Soru")]
        [Required(ErrorMessage = "Soru Giriniz!")]
        public string Text { get; set; }


        [Display(Name = "Cevap Tipi")]
        public string? QuestionType { get; set; }


        [Display(Name = "Anket")]
        public int SurveyId { get; set; }

        public string ? SurveyTitle { get; set; }

        public List<OptionModel>? Options { get; set; }

    }
}
