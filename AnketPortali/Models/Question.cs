namespace AnketPortali.Models
{
    public class Question:BaseEntity
    {
        public string Text { get; set; }

        public string QuestionType { get; set; }

        public int SurveyId { get; set; }
        public Survey Survey { get; set; }
    }
}
