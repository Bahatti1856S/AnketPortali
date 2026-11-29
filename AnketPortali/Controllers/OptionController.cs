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
    public class OptionController : Controller
    {
        private readonly OptionRepository _optionRepository;
        private readonly QuestionRepository _questionRepository;
        private readonly SurveyRepository _surveyRepository;
        private readonly AnswerRepository _answerRepository;
        private readonly IMapper _mapper;
        ResultModel _result = new ResultModel();
        public OptionController(OptionRepository optionRepository, QuestionRepository questionRepository, IMapper mapper, SurveyRepository surveyRepository, AnswerRepository answerRepository)
        {
            _answerRepository = answerRepository;
            _surveyRepository = surveyRepository;
            _optionRepository = optionRepository;
            _questionRepository = questionRepository;
            _mapper = mapper;
        }

        public async Task<IActionResult> List(int questionId)
        {
            if (!await IsOwner(questionId))
            {
                return Json(new List<OptionModel>());
            }

            var options = _optionRepository.Where(s => s.QuestionId == questionId).ToList();
            var optionModels = _mapper.Map<List<OptionModel>>(options);

            return Json(optionModels);
        }

        public async Task<IActionResult> GetById(int id)
        {
            var option = await _optionRepository.GetByIdAsync(id);
            if (option == null || !await IsOwner(option.QuestionId))
            {
                _result.Status = false;
                _result.Message = "Bu işlem için yetkiniz yok!";
                return Json(_result);
            }
            var optionModel = _mapper.Map<OptionModel>(option);
            return Json(optionModel);
        }

        public async Task<IActionResult> AddUpdate(OptionModel model)
        {
            if (string.IsNullOrEmpty(model.Text))
            {
                _result.Status = false;
                _result.Message = "Seçenek Giriniz!";
                return Json(_result);
            }

            if (model.Id == 0)
            {
                if (!await IsOwner(model.QuestionId))
                {
                    _result.Status = false;
                    _result.Message = "Bu işlem için yetkiniz yok!";
                    return Json(_result);
                }
                var question = await _questionRepository.GetByIdAsync(model.QuestionId);
                if (question != null && question.QuestionType == "Text")
                {
                    _result.Status = false;
                    _result.Message = "Metin tipindeki soruya seçenek eklenemez!";
                    return Json(_result);
                }
                var option = _mapper.Map<Option>(model);
                option.Created = DateTime.Now;
                option.Updated = DateTime.Now;
                await _optionRepository.AddAsync(option);
                _result.Status = true;
                _result.Message = "Seçenek Eklendi";
            }
            else
            {
                var option = await _optionRepository.GetByIdAsync(model.Id);
                if (option == null || !await IsOwner(option.QuestionId))
                {
                    _result.Status = false;
                    _result.Message = "Bu işlem için yetkiniz yok!";
                    return Json(_result);
                }
                option.Text = model.Text;
                option.IsActive = model.IsActive;
                option.Updated = DateTime.Now;
                await _optionRepository.UpdateAsync(option);
                _result.Status = true;
                _result.Message = "Seçenek Güncellendi";

            }

            return Json(_result);
        }

        public async Task<IActionResult> Delete(int id)
        {
            var option = await _optionRepository.GetByIdAsync(id);
            if (option == null || !await IsOwner(option.QuestionId))
            {
                _result.Status = false;
                _result.Message = "Bu işlem için yetkiniz yok!";
                return Json(_result);
            }
            var answers = _answerRepository.Where(s => s.OptionId == id).ToList();
            foreach (var answer in answers)
            {
                await _answerRepository.DeleteAsync(answer.Id);
            }
            await _optionRepository.DeleteAsync(id);
            _result.Status = true;
            _result.Message = "Seçenek Silindi";
            return Json(_result);
        }

        private async Task<bool> IsOwner(int questionId)
        {
            if (User.IsInRole("Admin"))
            {
                return true;
            }
            var question = await _questionRepository.GetByIdAsync(questionId);
            if (question == null)
            {
                return false;
            }
            var survey = await _surveyRepository.GetByIdAsync(question.SurveyId);
            if (survey == null)
            {
                return false;
            }
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
            return survey.UserId == userId;
        }
    }
}
