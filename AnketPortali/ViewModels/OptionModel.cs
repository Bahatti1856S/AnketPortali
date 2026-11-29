namespace AnketPortali.ViewModels
{
    public class OptionModel
    {

        public int Id { get; set; }
        public string Text { get; set; }
        public bool IsActive { get; set; }
        public int QuestionId { get; set; }
    }
}
