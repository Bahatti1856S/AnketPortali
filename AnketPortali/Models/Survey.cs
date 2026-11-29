namespace AnketPortali.Models
{
    public class Survey:BaseEntity
    {
        public string Title { get; set; }

        public string Description { get; set; }

        public int CategoryId { get; set; }
        public Category Category { get; set; }

        public int? UserId { get; set; }
        public User? User { get; set; }
    }
}
