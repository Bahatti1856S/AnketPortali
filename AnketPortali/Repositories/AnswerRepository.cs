using AnketPortali.Models;

namespace AnketPortali.Repositories
{
    public class AnswerRepository : GenericRepository<Answer>
    {
        public AnswerRepository(AppDbContext context) : base(context)
        {
        }
    }
}
