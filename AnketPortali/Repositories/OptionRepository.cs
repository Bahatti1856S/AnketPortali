using AnketPortali.Models;

namespace AnketPortali.Repositories
{
    public class OptionRepository : GenericRepository<Option>
    {
        public OptionRepository(AppDbContext context) : base(context)
        {
        }
    }
}
