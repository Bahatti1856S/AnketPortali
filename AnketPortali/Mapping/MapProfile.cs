using AutoMapper;
using AnketPortali.Models;
using AnketPortali.ViewModels;

namespace AnketPortali.Mapping
{
    public class MapProfile:Profile
    {
        public MapProfile()
        {
            CreateMap<Category, CategoryModel>().ReverseMap();
            CreateMap<Survey, SurveyModel>().ReverseMap();
            CreateMap<Question, QuestionModel>().ReverseMap();
            CreateMap<Option, OptionModel>().ReverseMap();
            CreateMap<AppUser, UserModel>().ReverseMap();
        }
    }
}
