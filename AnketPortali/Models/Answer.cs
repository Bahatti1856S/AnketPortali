namespace AnketPortali.Models
{
    public class Answer:BaseEntity
    {
        public string UserId { get; set; }
        public AppUser User { get; set; }

        public int QuestionId { get; set; }
        public Question Question { get; set; }

        public int? OptionId { get; set; }
        public Option? Option { get; set; }

        public string? Text { get; set; }
    }
}
