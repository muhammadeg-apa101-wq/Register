using EntityFrameworkProject.Areas.Admin.ViewModels.ProductVMs;
using EntityFrameworkProject.Data;
using EntityFrameworkProject.Helpers;
using EntityFrameworkProject.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace EntityFrameworkProject.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class ProductController : Controller
    {

        private readonly AppDbContext _context;
        private IWebHostEnvironment _env;

        public ProductController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }
        public IActionResult Index()
        {
            IEnumerable<GetAllProductVM> getAllProductVMs = _context.Products
                .Where(p => !p.IsDeleted)
                .Select(p => new GetAllProductVM
                {
                    Id = p.Id,
                    MainImage = p.ProductImages.FirstOrDefault(m => m.IsMain).Image,
                    Name = p.Name,
                    Price = p.Price,
                    CategoryName = p.Category.Name
                }).ToList();
            return View(getAllProductVMs);
        }

        public async Task<IActionResult> Create()
        {
            ViewBag.Categories = await GetAllCategories();

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(CreateProductVM request)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Categories = await GetAllCategories();
                return View(request);
            }
            if (!request.MainImage.CheckFileType("image/"))
            {
                ModelState.AddModelError("MainImage", "File type must be image");
                ViewBag.Categories = await GetAllCategories();
                return View(request);
            }
            if (!request.MainImage.CheckFileSize(2000))
            {
                ModelState.AddModelError("MainImage", "Image size must be max 2000kb");
                ViewBag.Categories = await GetAllCategories();
                return View(request);
            }

            foreach (var image in request.AdditionalImages)
            {
                if (!image.CheckFileType("image/"))
                {
                    ModelState.AddModelError("AdditionalImages", "File type must be image");
                    ViewBag.Categories = await GetAllCategories();
                    return View(request);
                }
                if (!image.CheckFileSize(2000))
                {
                    ModelState.AddModelError("AdditionalImages", "Image size must be max 2000kb");
                    ViewBag.Categories = await GetAllCategories();
                    return View(request);
                }
            }

            bool isExistCategory = await _context.Categories
                .AnyAsync(c => c.Id == request.CategoryId && !c.IsDeleted);

            if (!isExistCategory)
            {
                ModelState.AddModelError("CategoryId", "Category is not found");
                ViewBag.Categories = await GetAllCategories();
                return View(request);
            }


            string MainFileName = request.MainImage.GenerateFileName();
            string MainPath = _env.WebRootPath.GetFilePath("img", MainFileName);
            request.MainImage.SaveFile(MainPath);

            List<ProductImage> productImages = new List<ProductImage>();

            ProductImage newMainImage = new ProductImage
            {
                Image = MainFileName,
                IsMain = true
            };
            productImages.Add(newMainImage);

            foreach (var image in request.AdditionalImages)
            {
                string addFileName = image.GenerateFileName();
                string addPath = _env.WebRootPath.GetFilePath("img", addFileName);
                image.SaveFile(addPath);


                ProductImage addProductImage = new ProductImage
                {
                    Image = addFileName,
                    IsMain = false
                };


                productImages.Add(addProductImage);
            }

            Product newProduct = new Product
            {
                Name = request.Name,
                Price = request.Price,
                CategoryId = request.CategoryId,
                ProductImages = productImages
            };

            await _context.Products.AddAsync(newProduct);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        public async Task<SelectList> GetAllCategories()
        {
            var categories = await _context.Categories
                   .Where(c => !c.IsDeleted)
                   .ToListAsync();
            return new SelectList(categories, "Id", "Name");
        }

        public async Task<IActionResult> Update(int? id)
        {
            if (id == null) return BadRequest();

            Product product = await _context.Products
                .Include(p => p.ProductImages)
                .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);

            if (product == null) return NotFound();

            UpdateProductVM vm = new UpdateProductVM
            {
                Id = product.Id,
                Name = product.Name,
                Price = product.Price,
                CategoryId = product.CategoryId,
                MainPhoto = product.ProductImages
                    .FirstOrDefault(p => p.IsMain)?.Image,
                AdditionalPhotos = product.ProductImages
                    .Where(p => !p.IsMain)
                    .Select(p => p.Image)
                    .ToList()
            };

            ViewBag.Categories = await GetAllCategories();

            return View(vm);
        }


        [HttpPost]
        public async Task<IActionResult> Update(UpdateProductVM request)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Categories = await GetAllCategories();
                return await ReturnViewWithImages(request);
            }

            Product product = await _context.Products
                .Include(p => p.ProductImages)
                .FirstOrDefaultAsync(p => p.Id == request.Id && !p.IsDeleted);

            if (product == null) return NotFound();


            if (request.MainImage != null)
            {
                if (!request.MainImage.CheckFileType("image/"))
                {
                    ModelState.AddModelError("MainImage", "File type must be image");
                    ViewBag.Categories = await GetAllCategories();
                    return await ReturnViewWithImages(request);
                }

                if (!request.MainImage.CheckFileSize(2000))
                {
                    ModelState.AddModelError("MainImage", "Image size must be max 2000kb");
                    ViewBag.Categories = await GetAllCategories();
                    return await ReturnViewWithImages(request);
                }

                var oldMain = product.ProductImages.FirstOrDefault(p => p.IsMain);
                if (oldMain != null)
                {
                    string oldPath = _env.WebRootPath.GetFilePath("img", oldMain.Image);
                    oldPath.DeleteFile();
                }

                string mainFileName = request.MainImage.GenerateFileName();
                string mainPath = _env.WebRootPath.GetFilePath("img", mainFileName);
                request.MainImage.SaveFile(mainPath);

                oldMain.Image = mainFileName;
            }


            if (request.AdditionalImages != null)
            {
                foreach (var image in request.AdditionalImages)
                {
                    if (!image.CheckFileType("image/"))
                    {
                        ModelState.AddModelError("AdditionalImages", "File type must be image");
                        ViewBag.Categories = await GetAllCategories();
                        return await ReturnViewWithImages(request);
                    }

                    if (!image.CheckFileSize(2000))
                    {
                        ModelState.AddModelError("AdditionalImages", "Image size must be max 2000kb");
                        ViewBag.Categories = await GetAllCategories();
                        return await ReturnViewWithImages(request);
                    }
                }

                var oldAdditionalImages = product.ProductImages
                    .Where(p => !p.IsMain)
                    .ToList();

                foreach (var oldImage in oldAdditionalImages)
                {
                    string oldPath = _env.WebRootPath.GetFilePath("img", oldImage.Image);
                    oldPath.DeleteFile();
                }

                _context.ProductImages.RemoveRange(oldAdditionalImages);

                foreach (var image in request.AdditionalImages)
                {
                    string fileName = image.GenerateFileName();
                    string path = _env.WebRootPath.GetFilePath("img", fileName);
                    image.SaveFile(path);

                    ProductImage productImage = new ProductImage
                    {
                        Image = fileName,
                        IsMain = false,
                        ProductId = product.Id
                    };

                    await _context.ProductImages.AddAsync(productImage);
                }
            }


            product.Name = request.Name;
            product.Price = request.Price;
            product.CategoryId = request.CategoryId;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
        private async Task<IActionResult> ReturnViewWithImages(UpdateProductVM request)
        {
            Product product = await _context.Products
                .Include(p => p.ProductImages)
                .FirstOrDefaultAsync(p => p.Id == request.Id && !p.IsDeleted);

            if (product != null)
            {
                request.MainPhoto = product.ProductImages
                    .FirstOrDefault(p => p.IsMain)?.Image;

                request.AdditionalPhotos = product.ProductImages
                    .Where(p => !p.IsMain)
                    .Select(p => p.Image)
                    .ToList();
            }

            return View(request);
        }

        public async Task<IActionResult> Detail(int? id)
        {
            if (id == null) return BadRequest();
            Product product = await _context.Products
                .Include(p => p.ProductImages)
                .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);
            if (product == null) return NotFound();
            DetailProductVM vm = new DetailProductVM
            {
                Name = product.Name,
                Price = product.Price,
                CategoryId = product.CategoryId,
                Photo = product.ProductImages
                    .FirstOrDefault(p => p.IsMain)?.Image,
                AdditionalPhotos = product.ProductImages
                    .Where(p => !p.IsMain)
                    .Select(p => p.Image)
                    .ToList(),
                CategoryName = (await _context.Categories
                    .FirstOrDefaultAsync(c => c.Id == product.CategoryId))?.Name
            };
            return View(vm);
        }
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            Product? product = await _context.Products
                .Include(p => p.ProductImages)
                .FirstOrDefaultAsync(m => m.Id == id && !m.IsDeleted);
            if (product == null) return NotFound();
            foreach (var image in product.ProductImages)
            {
                string path = _env.WebRootPath.GetFilePath("img", image.Image);
                path.DeleteFile();
            }
            _context.Products.Remove(product);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
    }
}
