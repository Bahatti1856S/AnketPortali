using AspNetCoreHero.ToastNotification.Abstractions;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using AnketPortali.Models;
using AnketPortali.Repositories;
using AnketPortali.ViewModels;

namespace AnketPortali.Controllers
{
    [Authorize]
    public class QuestionController : Controller
    {
        private readonly QuestionRepository _questionRepository;
        private readonly SurveyRepository _surveyRepository;
        private readonly OptionRepository _optionRepository;
        private readonly AnswerRepository _answerRepository;
        private readonly IMapper _mapper;
        private readonly INotyfService _notify;
        ResultModel _result = new ResultModel();

        public QuestionController(QuestionRepository questionRepository, IMapper mapper, INotyfService notify, SurveyRepository surveyRepository, OptionRepository optionRepository, AnswerRepository answerRepository)
        {
            _answerRepository = answerRepository;
            _optionRepository = optionRepository;
            _questionRepository = questionRepository;
            _mapper = mapper;
            _notify = notify;
            _surveyRepository = surveyRepository;
        }
        public async Task<IActionResult> List(int surveyId)
        {
            if (!await IsOwner(surveyId))
            {
                return Json(new List<QuestionModel>());
            }

            var questions = _questionRepository.Where(s => s.SurveyId == surveyId).ToList();
            var questionModels = _mapper.Map<List<QuestionModel>>(questions);

            foreach (var question in questionModels)
            {
                var options = _optionRepository.Where(s => s.QuestionId == question.Id).ToList();
                question.Options = _mapper.Map<List<OptionModel>>(options);
            }

            return Json(questionModels);
        }

        public async Task<IActionResult> GetById(int id)
        {
            var question = await _questionRepository.GetByIdAsync(id);
            if (question == null || !await IsOwner(question.SurveyId))
            {
                _result.Status = false;
                _result.Message = "Bu işlem için yetkiniz yok!";
                return Json(_result);
            }
            var questionModel = _mapper.Map<QuestionModel>(question);
            return Json(questionModel);
        }

        public async Task<IActionResult> AddUpdate(QuestionModel model)
        {
            if (string.IsNullOrEmpty(model.Text))
            {
                _result.Status = false;
                _result.Message = "Soru Giriniz!";
                return Json(_result);
            }

            if (string.IsNullOrEmpty(model.QuestionType))
            {
                model.QuestionType = "Radio";
            }
            if (model.QuestionType != "Radio" && model.QuestionType != "Checkbox" && model.QuestionType != "Text")
            {
                _result.Status = false;
                _result.Message = "Geçersiz Cevap Tipi!";
                return Json(_result);
            }

            if (model.Id == 0)
            {
                if (!await IsOwner(model.SurveyId))
                {
                    _result.Status = false;
                    _result.Message = "Bu işlem için yetkiniz yok!";
                    return Json(_result);
                }
                var question = new Question();
                question.Text = model.Text;
                question.QuestionType = model.QuestionType;
                question.IsActive = model.IsActive;
                question.SurveyId = model.SurveyId;
                question.Created = DateTime.Now;
                question.Updated = DateTime.Now;
                await _questionRepository.AddAsync(question);
                _result.Status = true;
                _result.Message = "Soru Eklendi";
            }
            else
            {
                var question = await _questionRepository.GetByIdAsync(model.Id);
                if (question == null || !await IsOwner(question.SurveyId))
                {
                    _result.Status = false;
                    _result.Message = "Bu işlem için yetkiniz yok!";
                    return Json(_result);
                }
                question.Text = model.Text;
                question.QuestionType = model.QuestionType;
                question.IsActive = model.IsActive;
                question.Updated = DateTime.Now;
                await _questionRepository.UpdateAsync(question);

                if (question.QuestionType == "Text")
                {
                    var options = _optionRepository.Where(s => s.QuestionId == question.Id).ToList();
                    foreach (var option in options)
                    {
                        await DeleteAnswersOfOption(option.Id);
                        await _optionRepository.DeleteAsync(option.Id);
                    }
                }
                _result.Status = true;
                _result.Message = "Soru Güncellendi";
            }

            return Json(_result);
        }

        public async Task<IActionResult> Remove(int id)
        {
            var question = await _questionRepository.GetByIdAsync(id);
            if (question == null || !await IsOwner(question.SurveyId))
            {
                _result.Status = false;
                _result.Message = "Bu işlem için yetkiniz yok!";
                return Json(_result);
            }
            var optionIds = _optionRepository.Where(s => s.QuestionId == id).Select(s => s.Id).ToList();
            var answers = _answerRepository.Where(s => s.QuestionId == id || (s.OptionId != null && optionIds.Contains(s.OptionId.Value))).ToList();
            foreach (var answer in answers)
            {
                await _answerRepository.DeleteAsync(answer.Id);
            }
            await _questionRepository.DeleteAsync(id);
            _result.Status = true;
            _result.Message = "Soru Silindi";
            return Json(_result);
        }

        private async Task DeleteAnswersOfOption(int optionId)
        {
            var answers = _answerRepository.Where(s => s.OptionId == optionId).ToList();
            foreach (var answer in answers)
            {
                await _answerRepository.DeleteAsync(answer.Id);
            }
        }

        private async Task<bool> IsOwner(int surveyId)
        {
            if (User.IsInRole("Admin"))
            {
                return true;
            }
            var survey = await _surveyRepository.GetByIdAsync(surveyId);
            if (survey == null)
            {
                return false;
            }
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
            return survey.UserId == userId;
        }

    }
}
