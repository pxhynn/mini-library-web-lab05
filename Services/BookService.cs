using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MiniLibrary.Web.Models;
using MiniLibrary.Web.Options;
using MiniLibrary.Web.Repositories;
using MiniLibrary.Web.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MiniLibrary.Web.Services
{
    public class BookService : IBookService
    {
        private readonly IBookRepository _bookRepository;
        private readonly LibrarySettings _settings;
        private readonly ILogger<BookService> _logger;

        public BookService(IBookRepository bookRepository, IOptions<LibrarySettings> options, ILogger<BookService> logger)
        {
            _bookRepository = bookRepository;
            _settings = options.Value;
            _logger = logger;
        }

        public async Task<List<BookListItemViewModel>> GetBooksAsync()
        {
            var books = await _bookRepository.GetAllReadOnlyAsync();
            return MapToViewModel(books);
        }

        public async Task<List<BookListItemViewModel>> FilterBooksAsync(int? categoryId, decimal? minPrice, decimal? maxPrice)
        {
            var books = await _bookRepository.FilterAsync(categoryId, minPrice, maxPrice);
            return MapToViewModel(books);
        }

        public Task<Book?> GetBookByIdAsync(int id) => _bookRepository.GetByIdAsync(id);

        public Task<List<Category>> GetCategoriesWithBooksAsync() => _bookRepository.GetCategoriesWithBooksAsync();

        public async Task CreateBookAsync(BookCreateViewModel model)
        {
            var book = new Book
            {
                BookCode = model.BookCode,
                Title = model.Title,
                Author = model.Author,
                RentalPrice = model.RentalPrice,
                AvailableCopies = model.AvailableCopies,
                CategoryId = model.CategoryId,
                CreatedAt = DateTime.Now
            };

            await _bookRepository.AddAsync(book);
            await _bookRepository.SaveChangesAsync();

            _logger.LogInformation("Book created successfully. BookId={BookId}, BookCode={BookCode}", book.Id, book.BookCode);
        }

        public async Task UpdateBookAsync(BookEditViewModel model)
        {
            await Task.CompletedTask;
        }

        public async Task SoftDeleteBookAsync(int id)
        {
            var book = await _bookRepository.GetByIdAsync(id);
            if (book != null)
            {
                book.IsDeleted = true;
                book.DeletedAt = DateTime.Now;
                await _bookRepository.SaveChangesAsync();

                _logger.LogWarning("Book soft deleted successfully. BookId={BookId}, BookCode={BookCode}", id, book.BookCode);
            }
        }

        public async Task<List<BookTrashItemViewModel>> GetTrashBooksAsync()
        {
            var deletedBooks = await _bookRepository.GetDeletedBooksAsync();
            return deletedBooks.Select(b => new BookTrashItemViewModel
            {
                Id = b.Id,
                BookCode = b.BookCode,
                Title = b.Title,
                DeletedAt = b.DeletedAt
            }).ToList();
        }

        public async Task MicrosoftRestoreBookAsync(int id)
        {
            await RestoreBookAsync(id);
        }

        public async Task RestoreBookAsync(int id)
        {
            var book = await _bookRepository.GetByIdWithFiltersIgnoredAsync(id);
            if (book != null && book.IsDeleted)
            {
                book.IsDeleted = false;
                book.DeletedAt = null;
                book.UpdatedAt = DateTime.Now;
                await _bookRepository.SaveChangesAsync();
                
                _logger.LogInformation("Book restored from Trash successfully. BookId={BookId}, BookCode={BookCode}", id, book.BookCode);
            }
        }

        public async Task<BookAdjustCopiesViewModel?> GetAdjustCopiesDataAsync(int id)
        {
            var book = await _bookRepository.GetByIdReadOnlyAsync(id);
            if (book == null) return null;

            return new BookAdjustCopiesViewModel
            {
                Id = book.Id,
                Title = book.Title,
                CurrentCopies = book.AvailableCopies,
                RowVersion = Convert.ToBase64String(book.RowVersion)
            };
        }

        public async Task AdjustCopiesAsync(BookAdjustCopiesViewModel model)
        {
            var book = await _bookRepository.GetByIdAsync(model.Id);
            if (book == null)
            {
                _logger.LogWarning("Attempted to adjust copies for non-existing book. BookId={BookId}", model.Id);
                throw new KeyNotFoundException("Không tìm thấy thông tin sách cần điều chỉnh.");
            }

            int newCopies = book.AvailableCopies + model.AdjustmentAmount;
            if (newCopies < 0)
            {
                throw new ArgumentException("Số lượng bản sao khả dụng sau điều chỉnh không được nhỏ hơn 0.");
            }

            book.AvailableCopies = newCopies;
            book.UpdatedAt = DateTime.Now;

            await _bookRepository.SaveChangesAsync();
            _logger.LogInformation("Copies adjusted quickly. BookId={BookId}, Delta={Delta}, NewTotal={NewTotal}", book.Id, model.AdjustmentAmount, newCopies);
        }

        private List<BookListItemViewModel> MapToViewModel(List<Book> books)
        {
            return books.Select(b => new BookListItemViewModel
            {
                Id = b.Id,
                BookCode = b.BookCode,
                Title = b.Title,
                Author = b.Author,
                CategoryName = b.Category?.Name ?? "N/A",
                RentalPrice = b.RentalPrice,
                AvailableCopies = b.AvailableCopies,
                CreatedAt = b.CreatedAt,
                StockStatus = b.AvailableCopies <= 0 ? "Out of Stock" : 
                              b.AvailableCopies <= _settings.LowAvailableCopyThreshold ? "Low Stock" : "Available",
                BadgeClass = b.AvailableCopies <= 0 ? "badge-danger" : 
                             b.AvailableCopies <= _settings.LowAvailableCopyThreshold ? "badge-warning" : "badge-success"
            }).ToList();
        }
    }
}