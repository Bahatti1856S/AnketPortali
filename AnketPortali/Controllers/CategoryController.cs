using AspNetCoreHero.ToastNotification.Abstractions;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using AnketPortali.Hubs;
using AnketPortali.Models;
using AnketPortali.Repositories;
using AnketPortali.ViewModels;

namespace AnketPortali.Controllers
{
    [Authorize(Roles = "Admin")]
    public class CategoryController : Controller

    {
        private readonly CategoryRepository _categoryRepository;
        private readonly SurveyRepository _surveyRepository;
        private readonly IMapper _mapper;
        private readonly INotyfService _notify;
        private readonly IHubContext<GeneralHub> _generalHub;

        public CategoryController(CategoryRepository categoryRepository, IMapper mapper, INotyfService notify, SurveyRepository surveyRepository, IHubContext<GeneralHub> generalHub)
        {
            _categoryRepository = categoryRepository;
            _surveyRepository = surveyRepository;
            _mapper = mapper;
            _notify = notify;
            _generalHub = generalHub;
        }

        public async Task<IActionResult> Index()
        {
            var categories = await _categoryRepository.GetAllAsync();
            var categoryModels = _mapper.Map<List<CategoryModel>>(categories);
            return View(categoryModels);
        }
        public IActionResult Add()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Add(CategoryModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (_categoryRepository.Where(s => s.Name == model.Name).Count() > 0)
            {
                _notify.Error("Girilen Kategori Adı Kayıtlıdır!");
                return View(model);
            }


            var category = _mapper.Map<Category>(model);
            category.Created = DateTime.Now;
            category.Updated = DateTime.Now;
            await _categoryRepository.AddAsync(category);

            int catCount = _categoryRepository.Where(c => c.IsActive == true).Count();
            await _generalHub.Clients.All.SendAsync("onCategoryAdd", catCount);
            _notify.Success("Kategori Eklendi.");

            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Update(int id)
        {
            var category = await _categoryRepository.GetByIdAsync(id);
            var categoryModel = _mapper.Map<CategoryModel>(category);
            return View(categoryModel);
        }

        [HttpPost]
        public async Task<IActionResult> Update(CategoryModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var category = await _categoryRepository.GetByIdAsync(model.Id);
            category.Name = model.Name;
            category.IsActive = model.IsActive;
            category.Updated = DateTime.Now;
            await _categoryRepository.UpdateAsync(category);
            int catCount = _categoryRepository.Where(c => c.IsActive == true).Count();
            await _generalHub.Clients.All.SendAsync("onCategoryUpdate", catCount);
            _notify.Success("Kategori Güncellendi.");
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Delete(int id)
        {
            var category = await _categoryRepository.GetByIdAsync(id);
            var categoryModel = _mapper.Map<CategoryModel>(category);
            return View(categoryModel);
        }

        [HttpPost]

        public async Task<IActionResult> Delete(CategoryModel model)
        {
            if (_surveyRepository.Where(s => s.CategoryId == model.Id).Count() > 0)
            {
                _notify.Error("Bu kategoriye ait anketler var, kategori silinemez!");
                var category = await _categoryRepository.GetByIdAsync(model.Id);
                var categoryModel = _mapper.Map<CategoryModel>(category);
                return View(categoryModel);
            }

            await _categoryRepository.DeleteAsync(model.Id);
            int catCount = _categoryRepository.Where(c => c.IsActive == true).Count();
            await _generalHub.Clients.All.SendAsync("onCategoryDelete", catCount);
            _notify.Success("Kategori Silindi.");
            return RedirectToAction("Index");
        }
    }
}
