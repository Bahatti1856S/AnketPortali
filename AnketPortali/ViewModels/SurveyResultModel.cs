namespace AnketPortali.ViewModels
{
    public class SurveyResultModel
    {
        public int SurveyId { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public int UserCount { get; set; }
        public List<UserResultModel> Users { get; set; } = new List<UserResultModel>();
    }

    public class UserResultModel
    {
        public string UserFullName { get; set; }
        public string UserName { get; set; }
        public DateTime Date { get; set; }
        public List<UserAnswerModel> Answers { get; set; } = new List<UserAnswerModel>();
    }

    public class UserAnswerModel
    {
        public string QuestionText { get; set; }
        public string Answer { get; set; }
    }
}
