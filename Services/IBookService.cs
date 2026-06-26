using Microsoft.Extensions.Options;
using MiniLibrary.Web.Models;
using MiniLibrary.Web.Options;
using MiniLibrary.Web.Repositories;
using MiniLibrary.Web.ViewModels;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MiniLibrary.Web.Services
{
    public interface IBookService
    {
        Task<List<BookListItemViewModel>> GetBooksAsync();
        Task<List<BookListItemViewModel>> FilterBooksAsync(int? categoryId, decimal? minPrice, decimal? maxPrice);
        Task<Book?> GetBookByIdAsync(int id);
        Task<List<Category>> GetCategoriesWithBooksAsync();
        Task CreateBookAsync(BookCreateViewModel model);
        Task UpdateBookAsync(BookEditViewModel model);
        Task SoftDeleteBookAsync(int id);
        Task<List<BookTrashItemViewModel>> GetTrashBooksAsync();
        Task RestoreBookAsync(int id);
        Task<BookAdjustCopiesViewModel?> GetAdjustCopiesDataAsync(int id);
        Task AdjustCopiesAsync(BookAdjustCopiesViewModel model);
    }
}