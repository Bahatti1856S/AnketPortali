using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using AnketPortali.Models;
using AnketPortali.Repositories;
using AnketPortali.ViewModels;

namespace AnketPortali.Controllers
{

    [Authorize]
    public class AdminController : Controller
    {
        private readonly SurveyRepository _surveyRepository;
        private readonly CategoryRepository _categoryRepository;
        private readonly QuestionRepository _questionRepository;
        private readonly AnswerRepository _answerRepository;
        private readonly UserRepository _userRepository;
        private readonly IMapper _mapper;

        public AdminController(SurveyRepository surveyRepository, CategoryRepository categoryRepository, QuestionRepository questionRepository, AnswerRepository answerRepository, UserRepository userRepository, IMapper mapper)
        {
            _surveyRepository = surveyRepository;
            _categoryRepository = categoryRepository;
            _questionRepository = questionRepository;
            _answerRepository = answerRepository;
            _userRepository = userRepository;
            _mapper = mapper;
        }

        public async Task<IActionResult> Index()
        {
            var userId = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));

            // Admin tüm anketleri, üye sadece kendi anketlerini görür
            var surveys = new List<Survey>();
            if (User.IsInRole("Admin"))
            {
                surveys = await _surveyRepository.GetAllAsync();
            }
            else
            {
                surveys = await _surveyRepository.Where(s => s.UserId == userId).ToListAsync();
            }
            var surveyIds = surveys.Select(s => s.Id).ToList();

            var model = new DashboardModel();
            model.SurveyCount = surveys.Count;
            model.ActiveSurveyCount = surveys.Count(s => s.IsActive);
            model.QuestionCount = await _questionRepository.Where(s => surveyIds.Contains(s.SurveyId)).CountAsync();
            model.UserCount = await _userRepository.Where(s => s.Role == "Uye").CountAsync();
            model.AdminCount = await _userRepository.Where(s => s.Role == "Admin").CountAsync();
            model.CategoryCount = await _categoryRepository.Where(s => s.IsActive).CountAsync();

            // Cevaplanan anket: en az bir sorusuna cevap verilmiş anket
            var answers = await _answerRepository.GetAllAsync();
            var answeredQuestionIds = answers.Select(s => s.QuestionId).Distinct().ToList();
            model.AnsweredSurveyCount = await _questionRepository.Where(s => answeredQuestionIds.Contains(s.Id) && surveyIds.Contains(s.SurveyId)).Select(s => s.SurveyId).Distinct().CountAsync();

            // Son eklenen 5 anket
            var lastSurveys = surveys.OrderByDescending(s => s.Created).Take(5).ToList();
            model.LastSurveys = _mapper.Map<List<SurveyModel>>(lastSurveys);
            foreach (var survey in model.LastSurveys)
            {
                var category = await _categoryRepository.GetByIdAsync(survey.CategoryId);
                survey.CategoryName = category != null ? category.Name : "-";
                if (survey.UserId != null)
                {
                    var user = await _userRepository.GetByIdAsync(survey.UserId.Value);
                    survey.UserFullName = user != null ? user.FullName : "-";
                }
                else
                {
                    survey.UserFullName = "-";
                }
            }

            return View(model);
        }
    }
}
