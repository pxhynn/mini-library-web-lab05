using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MiniLibrary.Web.Data; 
using MiniLibrary.Web.Models;
using MiniLibrary.Web.Services;
using MiniLibrary.Web.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MiniLibrary.Web.Controllers
{
    public class BooksController : Controller
    {
        private readonly IBookService _bookService;
        private readonly AppDbContext _context; 
        private readonly ILogger<BooksController> _logger;

        public BooksController(IBookService bookService, AppDbContext context, ILogger<BooksController> logger)
        {
            _bookService = bookService;
            _context = context;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            var books = await _bookService.GetBooksAsync();
            return View(books);
        }


        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(BookCreateViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var codeExists = await _context.Books.IgnoreQueryFilters().AnyAsync(b => b.BookCode == model.BookCode);
            if (codeExists)
            {
                ModelState.AddModelError(nameof(model.BookCode), "Mã sách này đã tồn tại trong hệ thống thư viện.");
                return View(model);
            }

            await _bookService.CreateBookAsync(model);
            TempData["Success"] = "Thêm mới đầu sách vào thư viện thành công!";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var book = await _context.Books.FirstOrDefaultAsync(b => b.Id == id);
            if (book == null) return NotFound();

            var model = new BookEditViewModel
            {
                Id = book.Id,
                BookCode = book.BookCode,
                Title = book.Title,
                Author = book.Author,
                CategoryId = book.CategoryId,
                RentalPrice = book.RentalPrice,
                AvailableCopies = book.AvailableCopies,
                RowVersion = Convert.ToBase64String(book.RowVersion) 
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, BookEditViewModel model)
        {
            if (id != model.Id) return NotFound();
            if (!ModelState.IsValid) return View(model);

            var book = await _context.Books.FirstOrDefaultAsync(b => b.Id == id);
            if (book == null) return NotFound();

            book.Title = model.Title;
            book.Author = model.Author;
            book.RentalPrice = model.RentalPrice;
            book.AvailableCopies = model.AvailableCopies;
            book.CategoryId = model.CategoryId;
            book.UpdatedAt = DateTime.Now;

            _context.Entry(book).Property("RowVersion").OriginalValue = Convert.FromBase64String(model.RowVersion);

            try
            {
                await _context.SaveChangesAsync();
                _logger.LogInformation("Book structural info updated. BookId={BookId}", id);
                TempData["Success"] = "Cập nhật dữ liệu sách thành công.";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                ModelState.AddModelError(string.Empty, "Dữ liệu sách đã được thay đổi bởi một thủ thư khác trước đó. Vui lòng tải lại trang để cập nhật thông tin mới nhất.");
                _logger.LogWarning("Concurrency conflict triggered on updating Book. BookId={BookId}", id);
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            await _bookService.SoftDeleteBookAsync(id);
            TempData["Success"] = "Đầu sách đã được di chuyển vào danh mục Tạm ngưng phục vụ (Xóa mềm).";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Trash()
        {
            var trashBooks = await _bookService.GetTrashBooksAsync();
            return View(trashBooks);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restore(int id)
        {
            await _bookService.RestoreBookAsync(id);
            TempData["Success"] = "Đã khôi phục trạng thái hoạt động và đưa sách trở lại kệ phục vụ.";
            return RedirectToAction(nameof(Trash));
        }

        public async Task<IActionResult> AdjustCopies(int id)
        {
            var data = await _bookService.GetAdjustCopiesDataAsync(id);
            if (data == null) return NotFound();
            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AdjustCopies(BookAdjustCopiesViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var book = await _context.Books.FirstOrDefaultAsync(b => b.Id == model.Id);
            if (book == null) return NotFound();

            int finalCopies = book.AvailableCopies + model.AdjustmentAmount;
            if (finalCopies < 0)
            {
                ModelState.AddModelError(nameof(model.AdjustmentAmount), "Thao tác không hợp lệ! Số lượng tồn kho khả dụng còn lại không được phép nhỏ hơn 0.");
                return View(model);
            }

            book.AvailableCopies = finalCopies;
            book.UpdatedAt = DateTime.Now;

            _context.Entry(book).Property("RowVersion").OriginalValue = Convert.FromBase64String(model.RowVersion);

            try
            {
                await _context.SaveChangesAsync();
                _logger.LogInformation("Book copies updated via Quick Form. BookId={BookId}, Delta={Delta}", model.Id, model.AdjustmentAmount);
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                ModelState.AddModelError(string.Empty, "Số lượng bản sao đã thay đổi đồng thời trên hệ thống khác. Vui lòng thử lại.");
                return View(model);
            }
        }

        public async Task<IActionResult> Filter(int? categoryId, decimal? minPrice, decimal? maxPrice)
        {
            var filteredBooks = await _bookService.FilterBooksAsync(categoryId, minPrice, maxPrice);
            return View(filteredBooks);
        }

        public async Task<IActionResult> Categories() => View(await _bookService.GetCategoriesWithBooksAsync());

        public async Task<IActionResult> DataHealth() => View();

        public async Task<IActionResult> Detail(int id)
        {
            var book = await _bookService.GetBookByIdAsync(id); 
            if (book == null) return NotFound($"Book entry with ID = {id} cannot be found.");
            return View(book);
        }

        public async Task<IActionResult> Stats()
        {
            var books = await _bookService.GetBooksAsync(); 
            ViewBag.TotalTitles = books.Count;
            ViewBag.TotalCopies = books.Sum(b => b.AvailableCopies);
            ViewBag.OutOfStockCount = books.Count(b => b.AvailableCopies <= 0);
            return View(books);
        }
    }
}