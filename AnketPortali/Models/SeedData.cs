using Microsoft.EntityFrameworkCore;

namespace AnketPortali.Models
{
    public static class SeedData
    {
        public static void Seed(this ModelBuilder modelBuilder)
        {
            var tarih = new DateTime(2026, 11, 26);

            modelBuilder.Entity<Category>().HasData(
                new Category() { Id = 1, Name = "Eğitim", IsActive = true, Created = tarih, Updated = tarih },
                new Category() { Id = 2, Name = "Teknoloji", IsActive = true, Created = tarih, Updated = tarih },
                new Category() { Id = 3, Name = "Spor", IsActive = true, Created = tarih, Updated = tarih },
                new Category() { Id = 4, Name = "Sağlık", IsActive = false, Created = tarih, Updated = tarih }
                );

            modelBuilder.Entity<Survey>().HasData(
                new Survey() { Id = 1, Title = "Ders Memnuniyet Anketi", Description = "Dönem sonu ders memnuniyet anketi", CategoryId = 1, IsActive = true, Created = tarih, Updated = tarih }
                );

            modelBuilder.Entity<Question>().HasData(
                new Question() { Id = 1, Text = "Dersin işlenişinden memnun musunuz?", QuestionType = "Radio", SurveyId = 1, IsActive = true, Created = tarih, Updated = tarih }
                );

            modelBuilder.Entity<Option>().HasData(
                new Option() { Id = 1, Text = "Evet", QuestionId = 1, IsActive = true, Created = tarih, Updated = tarih },
                new Option() { Id = 2, Text = "Hayır", QuestionId = 1, IsActive = true, Created = tarih, Updated = tarih }
                );

        }
    }
}
