using System.Diagnostics;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using NETCore.Encrypt.Extensions;
using AnketPortali.Models;
using AnketPortali.ViewModels;
using AspNetCoreHero.ToastNotification.Abstractions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using AutoMapper;
using AnketPortali.Repositories;
using Microsoft.AspNetCore.SignalR;
using AnketPortali.Hubs;

namespace AnketPortali.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IConfiguration _config;
        private readonly INotyfService _notyf;

        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;
        private readonly RoleManager<AppRole> _roleManager;

        private readonly SurveyRepository _surveyRepository;
        private readonly CategoryRepository _categoryRepository;
        private readonly QuestionRepository _questionRepository;
        private readonly OptionRepository _optionRepository;
        private readonly AnswerRepository _answerRepository;
        private readonly IMapper _mapper;
        private readonly IHubContext<GeneralHub> _generalHub;
        public HomeController(ILogger<HomeController> logger, IConfiguration config, INotyfService notyf, UserManager<AppUser> userManager, SignInManager<AppUser> signInManager, RoleManager<AppRole> roleManager, SurveyRepository surveyRepository, CategoryRepository categoryRepository, QuestionRepository questionRepository, OptionRepository optionRepository, AnswerRepository answerRepository, IMapper mapper, IHubContext<GeneralHub> generalHub)
        {
            _surveyRepository = surveyRepository;
            _categoryRepository = categoryRepository;
            _questionRepository = questionRepository;
            _optionRepository = optionRepository;
            _answerRepository = answerRepository;
            _mapper = mapper;
            _logger = logger;
            _config = config;
            _notyf = notyf;
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _generalHub = generalHub;
        }

        public async Task<IActionResult> Index(int categoryId)
        {
            // Yalnız aktif kategorilerdeki aktif anketler listelenir
            var categories = await _categoryRepository.Where(s => s.IsActive).ToListAsync();
            var categoryIds = categories.Select(s => s.Id).ToList();
            ViewBag.Categories = _mapper.Map<List<CategoryModel>>(categories);
            ViewBag.CategoryId = categoryId;

            var surveys = await _surveyRepository.Where(s => s.IsActive && categoryIds.Contains(s.CategoryId)).ToListAsync();
            if (categoryId > 0)
            {
                surveys = surveys.Where(s => s.CategoryId == categoryId).ToList();
            }
            var surveyModels = _mapper.Map<List<SurveyModel>>(surveys.OrderByDescending(s => s.Created).ToList());

            foreach (var survey in surveyModels)
            {
                var category = categories.FirstOrDefault(s => s.Id == survey.CategoryId);
                survey.CategoryName = category != null ? category.Name : "-";
                survey.QuestionCount = await _questionRepository.Where(s => s.SurveyId == survey.Id && s.IsActive).CountAsync();
            }
            return View(surveyModels);
        }

        [Authorize]
        public async Task<IActionResult> Survey(int id)
        {
            var survey = await _surveyRepository.GetByIdAsync(id);
            if (survey == null || !survey.IsActive)
            {
                _notyf.Error("Anket Bulunamadı!");
                return RedirectToAction("Index");
            }
            var category = await _categoryRepository.GetByIdAsync(survey.CategoryId);
            if (category == null || !category.IsActive)
            {
                _notyf.Error("Anket Bulunamadı!");
                return RedirectToAction("Index");
            }

            var model = await GetFillModelAsync(survey.Id);
            return View(model);
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Survey(int id, IFormCollection form)
        {
            var survey = await _surveyRepository.GetByIdAsync(id);
            if (survey == null || !survey.IsActive)
            {
                _notyf.Error("Anket Bulunamadı!");
                return RedirectToAction("Index");
            }
            var category = await _categoryRepository.GetByIdAsync(survey.CategoryId);
            if (category == null || !category.IsActive)
            {
                _notyf.Error("Anket Bulunamadı!");
                return RedirectToAction("Index");
            }

            var model = await GetFillModelAsync(survey.Id);
            if (model.IsAnswered)
            {
                _notyf.Error("Bu ankete daha önce katıldınız!");
                return View(model);
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var answers = new List<Answer>();

            foreach (var question in model.Questions)
            {
                if (question.QuestionType == "Text")
                {
                    var text = form["t_" + question.Id].ToString().Trim();
                    if (!string.IsNullOrEmpty(text))
                    {
                        answers.Add(NewAnswer(userId, question.Id, null, text));
                    }
                }
                else
                {
                    // Seçeneğin gerçekten bu soruya ait olduğu kontrol edilir
                    var optionIds = question.Options.Select(s => s.Id).ToList();
                    var values = form["q_" + question.Id];
                    var added = new List<int>();
                    foreach (var value in values)
                    {
                        if (!int.TryParse(value, out int optionId) || !optionIds.Contains(optionId))
                        {
                            ViewBag.Error = "Geçersiz seçenek gönderildi!";
                            _notyf.Error("Geçersiz seçenek gönderildi!");
                            return View(model);
                        }
                        if (!added.Contains(optionId))
                        {
                            added.Add(optionId);
                        }
                    }

                    if (question.QuestionType == "Radio" && optionIds.Count > 0 && added.Count != 1)
                    {
                        ViewBag.Error = "\"" + question.Text + "\" sorusu için bir seçenek işaretleyiniz!";
                        _notyf.Error("Lütfen tüm tek seçimli soruları cevaplayınız!");
                        return View(model);
                    }

                    foreach (var optionId in added)
                    {
                        answers.Add(NewAnswer(userId, question.Id, optionId, null));
                    }
                }
            }

            if (answers.Count == 0)
            {
                ViewBag.Error = "Lütfen soruları cevaplayınız!";
                _notyf.Error("Lütfen soruları cevaplayınız!");
                return View(model);
            }

            foreach (var answer in answers)
            {
                await _answerRepository.AddAsync(answer);
            }

            // Cevaplanan anket sayısı: en az bir sorusuna cevap verilmiş anket
            var allAnswers = await _answerRepository.GetAllAsync();
            var answeredQuestionIds = allAnswers.Select(s => s.QuestionId).Distinct().ToList();
            int answeredCount = await _questionRepository.Where(s => answeredQuestionIds.Contains(s.Id)).Select(s => s.SurveyId).Distinct().CountAsync();
            await _generalHub.Clients.All.SendAsync("onAnswerAdd", answeredCount, survey.Title);
            _notyf.Success("Anket cevaplarınız kaydedildi.");
            return RedirectToAction("MySurveys");
        }

        [Authorize]
        public async Task<IActionResult> MySurveys()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var answers = await _answerRepository.Where(s => s.UserId == userId).ToListAsync();
            var questionIds = answers.Select(s => s.QuestionId).Distinct().ToList();
            var questions = await _questionRepository.Where(s => questionIds.Contains(s.Id)).ToListAsync();
            var surveyIds = questions.Select(s => s.SurveyId).Distinct().ToList();

            var model = new List<MySurveyModel>();
            foreach (var surveyId in surveyIds)
            {
                var survey = await _surveyRepository.GetByIdAsync(surveyId);
                if (survey == null)
                {
                    continue;
                }
                var category = await _categoryRepository.GetByIdAsync(survey.CategoryId);
                var surveyQuestionIds = questions.Where(s => s.SurveyId == surveyId).Select(s => s.Id).ToList();

                var mySurvey = new MySurveyModel();
                mySurvey.SurveyId = survey.Id;
                mySurvey.Title = survey.Title;
                mySurvey.CategoryName = category != null ? category.Name : "-";
                mySurvey.Date = answers.Where(s => surveyQuestionIds.Contains(s.QuestionId)).Min(s => s.Created);
                model.Add(mySurvey);
            }
            model = model.OrderByDescending(s => s.Date).ToList();
            return View(model);
        }


        public IActionResult Privacy()
        {
            return View();
        }

        public IActionResult Login(string? returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        public IActionResult Register()
        {
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> Login(LoginModel model, string? returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByNameAsync(model.UserName);
            if (user == null)
            {
                _notyf.Error("Girilen Kullanıcı Adı Kayıtlı Değildir!");
                return View(model);
            }
            var signInResult = await _signInManager.PasswordSignInAsync(user, model.Password, model.KeepMe, true);

            if (signInResult.Succeeded)
            {
                // Giriş sayfasına bir anketten yönlendirildiyse o sayfaya dönülür
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }
                return RedirectToAction("Index", "Admin");
            }
            if (signInResult.IsLockedOut)
            {
                _notyf.Error("Kullanıcı Girişi " + user.LockoutEnd + " kadar kısıtlanmıştır!");

                return View(model);
            }
            _notyf.Error("Geçersiz Kullanıcı Adı veya Parola Başarısız Giriş Sayısı :" + await _userManager.GetAccessFailedCountAsync(user) + "/3");
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Register(RegisterModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }
            if (model.Password != model.PasswordConfirm)
            {
                _notyf.Error("Parolalar Uyuşmuyor!");
                return View(model);
            }

            var identityResult = await _userManager.CreateAsync(new() { UserName = model.UserName, Email = model.Email, FullName = model.FullName }, model.Password);

            if (!identityResult.Succeeded)
            {
                foreach (var item in identityResult.Errors)
                {
                    ModelState.AddModelError("", item.Description);


                    _notyf.Error(item.Description);
                }

                return View(model);
            }

            // default olarak Uye rolü ekleme
            var user = await _userManager.FindByNameAsync(model.UserName);
            var roleExist = await _roleManager.RoleExistsAsync("Uye");
            if (!roleExist)
            {
                var role = new AppRole { Name = "Uye" };
                await _roleManager.CreateAsync(role);
            }

            await _userManager.AddToRoleAsync(user, "Uye");

            int userCount = (await _userManager.GetUsersInRoleAsync("Uye")).Count;
            await _generalHub.Clients.All.SendAsync("onUserAdd", userCount);

            _notyf.Success("Üye Kaydı Yapılmıştır. Oturum Açınız");
            return RedirectToAction("Login");
        }
        public async Task<IActionResult> LogoutAsync()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login");
        }
        public IActionResult AccessDenied()
        {
            return View();
        }


        public string MD5Hash(string pass)
        {
            var salt = _config.GetValue<string>("AppSettings:MD5Salt");
            var password = pass + salt;
            var hashed = password.MD5();
            return hashed;
        }




        private async Task<FillModel> GetFillModelAsync(int surveyId)
        {
            var survey = await _surveyRepository.GetByIdAsync(surveyId);
            var model = new FillModel();
            model.SurveyId = survey.Id;
            model.Title = survey.Title;
            model.Description = survey.Description;

            var questions = await _questionRepository.Where(s => s.SurveyId == survey.Id && s.IsActive).ToListAsync();
            model.Questions = _mapper.Map<List<QuestionModel>>(questions);
            foreach (var question in model.Questions)
            {
                var options = await _optionRepository.Where(s => s.QuestionId == question.Id && s.IsActive).ToListAsync();
                question.Options = _mapper.Map<List<OptionModel>>(options);
            }

            // Kullanıcı bu anketin herhangi bir sorusunu cevapladıysa ankete katılmış sayılır
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var questionIds = await _questionRepository.Where(s => s.SurveyId == survey.Id).Select(s => s.Id).ToListAsync();
            model.IsAnswered = await _answerRepository.Where(s => s.UserId == userId && questionIds.Contains(s.QuestionId)).AnyAsync();
            return model;
        }

        private Answer NewAnswer(string userId, int questionId, int? optionId, string? text)
        {
            var answer = new Answer();
            answer.UserId = userId;
            answer.QuestionId = questionId;
            answer.OptionId = optionId;
            answer.Text = text;
            answer.IsActive = true;
            answer.Created = DateTime.Now;
            answer.Updated = DateTime.Now;
            return answer;
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
