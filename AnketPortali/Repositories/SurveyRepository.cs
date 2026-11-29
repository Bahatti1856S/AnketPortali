using AnketPortali.Models;

namespace AnketPortali.Repositories
{
    public class SurveyRepository : GenericRepository<Survey>
    {
        public SurveyRepository(AppDbContext context) : base(context)
        {
        }
    }
}
