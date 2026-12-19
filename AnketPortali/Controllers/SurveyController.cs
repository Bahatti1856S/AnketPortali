using AspNetCoreHero.ToastNotification.Abstractions;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using AnketPortali.Hubs;
using AnketPortali.Models;
using AnketPortali.Repositories;
using AnketPortali.ViewModels;

namespace AnketPortali.Controllers
{
    [Authorize]
    public class SurveyController : Controller
    {
        private readonly SurveyRepository _surveyRepository;
        private readonly CategoryRepository _categoryRepository;
        private readonly UserManager<AppUser> _userManager;
        private readonly QuestionRepository _questionRepository;
        private readonly AnswerRepository _answerRepository;
        private readonly OptionRepository _optionRepository;
        private readonly IMapper _mapper;
        private readonly INotyfService _notify;
        private readonly IHubContext<GeneralHub> _generalHub;

        public SurveyController(SurveyRepository surveyRepository, IMapper mapper, INotyfService notify, CategoryRepository categoryRepository, UserManager<AppUser> userManager, QuestionRepository questionRepository, AnswerRepository answerRepository, OptionRepository optionRepository, IHubContext<GeneralHub> generalHub)
        {
            _optionRepository = optionRepository;
            _questionRepository = questionRepository;
            _answerRepository = answerRepository;
            _surveyRepository = surveyRepository;
            _mapper = mapper;
            _notify = notify;
            _categoryRepository = categoryRepository;
            _userManager = userManager;
            _generalHub = generalHub;
        }
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var surveys = new List<Survey>();
            if (User.IsInRole("Admin"))
            {
                surveys = await _surveyRepository.GetAllAsync();
            }
            else
            {
                surveys = await _surveyRepository.Where(s => s.UserId == userId).ToListAsync();
            }
            var surveyModels = _mapper.Map<List<SurveyModel>>(surveys);

            foreach (var survey in surveyModels)
            {
                var category = await _categoryRepository.GetByIdAsync(survey.CategoryId);
                survey.CategoryName = category.Name;

                survey.UserFullName = "-";
                if (survey.UserId != null)
                {
                    var user = await _userManager.FindByIdAsync(survey.UserId);
                    if (user != null)
                    {
                        survey.UserFullName = user.FullName;
                    }
                }
            }
            return View(surveyModels);
        }
        public async Task<IActionResult> Add()
        {
            var categories = await _categoryRepository.Where(s => s.IsActive).ToListAsync();
            var categoryList = categories.Select(x => new SelectListItem
            {
                Text = x.Name,
                Value = x.Id.ToString()
            }).ToList();
            ViewBag.Categories = categoryList;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Add(SurveyModel model)
        {
            var categories = await _categoryRepository.Where(s => s.IsActive).ToListAsync();
            var categoryList = categories.Select(x => new SelectListItem
            {
                Text = x.Name,
                Value = x.Id.ToString()
            }).ToList();
            ViewBag.Categories = categoryList;

            if (!ModelState.IsValid)
            {
                return View(model);

            }

            var selectedCategory = await _categoryRepository.Where(c => c.IsActive && c.Id == model.CategoryId).ToListAsync();
            if (selectedCategory.Count() == 0)
            {
                _notify.Error("Geçerli bir kategori seçiniz!");
                return View(model);
            }

            var surveys = await _surveyRepository.Where(s => s.Title == model.Title && s.CategoryId == model.CategoryId).ToListAsync();
            if (surveys.Count() > 0)
            {
                _notify.Error(model.Title + " adlı anket kayıtlıdır!");
                return View(model);
            }
            var survey = new Survey();
            survey.Title = model.Title;
            survey.Description = model.Description;
            survey.IsActive = model.IsActive;
            survey.CategoryId = model.CategoryId;
            survey.UserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            survey.Created = DateTime.Now;
            survey.Updated = DateTime.Now;
            await _surveyRepository.AddAsync(survey);

            int surveyCount = (await _surveyRepository.GetAllAsync()).Count;
            await _generalHub.Clients.All.SendAsync("onSurveyAdd", surveyCount);
            _notify.Success("Anket Oluşturuldu, şimdi soruları ekleyebilirsiniz.");
            return RedirectToAction("Update", new { id = survey.Id });
        }
        public async Task<IActionResult> Update(int id)
        {
            var survey = await _surveyRepository.GetByIdAsync(id);
            if (survey == null)
            {
                _notify.Error("Anket Bulunamadı!");
                return RedirectToAction("Index");
            }
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!User.IsInRole("Admin") && survey.UserId != userId)
            {
                return RedirectToAction("AccessDenied", "Home");
            }
            var surveyModel = _mapper.Map<SurveyModel>(survey);

            var categories = await _categoryRepository.Where(s => s.IsActive || s.Id == survey.CategoryId).ToListAsync();
            var categoryList = categories.Select(x => new SelectListItem
            {
                Text = x.Name,
                Value = x.Id.ToString()
            }).ToList();
            ViewBag.Categories = categoryList;

            return View(surveyModel);
        }

        [HttpPost]
        public async Task<IActionResult> Update(SurveyModel model)
        {
            var survey = await _surveyRepository.GetByIdAsync(model.Id);
            if (survey == null)
            {
                _notify.Error("Anket Bulunamadı!");
                return RedirectToAction("Index");
            }
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!User.IsInRole("Admin") && survey.UserId != userId)
            {
                return RedirectToAction("AccessDenied", "Home");
            }

            if (!ModelState.IsValid)
            {
                var categories = await _categoryRepository.Where(s => s.IsActive || s.Id == model.CategoryId).ToListAsync();
                var categoryList = categories.Select(x => new SelectListItem
                {
                    Text = x.Name,
                    Value = x.Id.ToString()
                }).ToList();
                ViewBag.Categories = categoryList;
                return View(model);

            }

            // kategori değiştirildiyse aktif bir kategori seçilmiş olmalı
            if (model.CategoryId != survey.CategoryId)
            {
                var selectedCategory = await _categoryRepository.Where(c => c.IsActive && c.Id == model.CategoryId).ToListAsync();
                if (selectedCategory.Count() == 0)
                {
                    var categories = await _categoryRepository.Where(s => s.IsActive || s.Id == survey.CategoryId).ToListAsync();
                    var categoryList = categories.Select(x => new SelectListItem
                    {
                        Text = x.Name,
                        Value = x.Id.ToString()
                    }).ToList();
                    ViewBag.Categories = categoryList;
                    _notify.Error("Geçerli bir kategori seçiniz!");
                    return View(model);
                }
            }
            survey.Title = model.Title;
            survey.Description = model.Description;
            survey.IsActive = model.IsActive;
            survey.CategoryId = model.CategoryId;
            survey.Updated = DateTime.Now;
            await _surveyRepository.UpdateAsync(survey);
            int surveyCount = (await _surveyRepository.GetAllAsync()).Count;
            await _generalHub.Clients.All.SendAsync("onSurveyUpdate", surveyCount);
            _notify.Success("Anket Güncellendi");
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Delete(int id)
        {
            var survey = await _surveyRepository.GetByIdAsync(id);
            if (survey == null)
            {
                _notify.Error("Anket Bulunamadı!");
                return RedirectToAction("Index");
            }
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!User.IsInRole("Admin") && survey.UserId != userId)
            {
                return RedirectToAction("AccessDenied", "Home");
            }
            var surveyModel = _mapper.Map<SurveyModel>(survey);
            return View(surveyModel);

        }

        [HttpPost]
        public async Task<IActionResult> Delete(SurveyModel model)
        {
            var survey = await _surveyRepository.GetByIdAsync(model.Id);
            if (survey == null)
            {
                _notify.Error("Anket Bulunamadı!");
                return RedirectToAction("Index");
            }
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!User.IsInRole("Admin") && survey.UserId != userId)
            {
                return RedirectToAction("AccessDenied", "Home");
            }
            var questionIds = await _questionRepository.Where(s => s.SurveyId == survey.Id).Select(s => s.Id).ToListAsync();
            var answers = await _answerRepository.Where(s => questionIds.Contains(s.QuestionId)).ToListAsync();
            foreach (var answer in answers)
            {
                await _answerRepository.DeleteAsync(answer.Id);
            }
            await _surveyRepository.DeleteAsync(model.Id);
            int surveyCount = (await _surveyRepository.GetAllAsync()).Count;
            await _generalHub.Clients.All.SendAsync("onSurveyDelete", surveyCount);
            _notify.Success("Anket Silindi");
            return RedirectToAction("Index");

        }

        public async Task<IActionResult> Results(int id)
        {
            var survey = await _surveyRepository.GetByIdAsync(id);
            if (survey == null)
            {
                _notify.Error("Anket Bulunamadı!");
                return RedirectToAction("Index");
            }
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!User.IsInRole("Admin") && survey.UserId != userId)
            {
                return RedirectToAction("AccessDenied", "Home");
            }

            var model = new SurveyResultModel();
            model.SurveyId = survey.Id;
            model.Title = survey.Title;
            model.Description = survey.Description;

            var questions = await _questionRepository.Where(s => s.SurveyId == survey.Id).ToListAsync();
            var questionIds = questions.Select(s => s.Id).ToList();
            var answers = await _answerRepository.Where(s => questionIds.Contains(s.QuestionId)).ToListAsync();
            var options = await _optionRepository.Where(s => questionIds.Contains(s.QuestionId)).ToListAsync();
            var userIds = answers.Select(s => s.UserId).Distinct().ToList();
            model.UserCount = userIds.Count;

            // Her katılımcının cevapları ayrı listelenir
            foreach (var answerUserId in userIds)
            {
                var user = await _userManager.FindByIdAsync(answerUserId);
                var userAnswers = answers.Where(s => s.UserId == answerUserId).ToList();

                var userResult = new UserResultModel();
                userResult.UserFullName = user != null ? user.FullName : "-";
                userResult.UserName = user != null ? user.UserName : "-";
                userResult.Date = userAnswers.Min(s => s.Created);

                foreach (var question in questions)
                {
                    var questionAnswers = userAnswers.Where(s => s.QuestionId == question.Id).ToList();
                    var userAnswer = new UserAnswerModel();
                    userAnswer.QuestionText = question.Text;

                    if (question.QuestionType == "Text")
                    {
                        userAnswer.Answer = string.Join(", ", questionAnswers.Select(s => s.Text));
                    }
                    else
                    {
                        var optionTexts = options.Where(s => questionAnswers.Any(x => x.OptionId == s.Id)).Select(s => s.Text);
                        userAnswer.Answer = string.Join(", ", optionTexts);
                    }

                    if (string.IsNullOrEmpty(userAnswer.Answer))
                    {
                        userAnswer.Answer = "-";
                    }
                    userResult.Answers.Add(userAnswer);
                }
                model.Users.Add(userResult);
            }
            return View(model);
        }

    }
}
