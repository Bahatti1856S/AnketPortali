namespace AnketPortali.ViewModels
{
    public class DashboardModel
    {
        public int SurveyCount { get; set; }
        public int ActiveSurveyCount { get; set; }
        public int UserCount { get; set; }
        public int AdminCount { get; set; }
        public int AnsweredSurveyCount { get; set; }
        public int QuestionCount { get; set; }
        public int CategoryCount { get; set; }
        public List<SurveyModel> LastSurveys { get; set; } = new List<SurveyModel>();
    }
}
