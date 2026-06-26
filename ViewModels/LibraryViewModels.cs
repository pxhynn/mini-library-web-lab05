using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MiniLibrary.Web.ViewModels
{
    public class BookListItemViewModel
    {
        public int Id { get; set; }
        public string BookCode { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public string CategoryName { get; set; } = "N/A";
        public decimal RentalPrice { get; set; }
        public int AvailableCopies { get; set; }
        public string StockStatus { get; set; } = string.Empty;
        public string BadgeClass { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    public class BorrowCreateViewModel
    {
        [Required(ErrorMessage = "Borrower Name is required.")]
        [Display(Name = "Borrower Full Name")]
        public string BorrowerName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Borrower Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid Email Address format.")]
        [Display(Name = "Borrower Email Address")]
        public string BorrowerEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a target book.")]
        [Display(Name = "Select Target Book")]
        public int? BookId { get; set; }

        [Required(ErrorMessage = "Quantity is required.")]
        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1 unit.")]
        [Display(Name = "Quantity to Borrow")]
        public int? Quantity { get; set; }

        public List<SelectListItem> BookOptions { get; set; } = new List<SelectListItem>();
    }

    public class BookCreateViewModel
    {
        [Required(ErrorMessage = "Mã sách là bắt buộc.")]
        [StringLength(20, MinimumLength = 3, ErrorMessage = "Mã sách từ 3 đến 20 ký tự.")]
        [RegularExpression(@"^[A-Z0-9\-]+$", ErrorMessage = "Mã sách chỉ gồm chữ in hoa, số và dấu -.")]
        public string BookCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tiêu đề sách không được bỏ trống.")]
        [StringLength(200, ErrorMessage = "Tiêu đề không dài quá 200 ký tự.")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tên tác giả là bắt buộc.")]
        [StringLength(100, ErrorMessage = "Tên tác giả không vượt quá 100 ký tự.")]
        public string Author { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn danh mục.")]
        public int CategoryId { get; set; }

        [Range(1000, 500000, ErrorMessage = "Giá thuê phải nằm trong khoảng từ 1.000đ đến 500.000đ.")]
        public decimal RentalPrice { get; set; }

        [Range(0, 1000, ErrorMessage = "Số lượng bản sao khả dụng từ 0 đến 1.000.")]
        public int AvailableCopies { get; set; }
    }

    public class BookEditViewModel : BookCreateViewModel
    {
        public int Id { get; set; }

        [Required]
        public string RowVersion { get; set; } = string.Empty;
    }

    public class BookTrashItemViewModel
    {
        public int Id { get; set; }
        public string BookCode { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public DateTime? DeletedAt { get; set; }
    }

    public class BookAdjustCopiesViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public int CurrentCopies { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số lượng thay đổi.")]
        public int AdjustmentAmount { get; set; } 

        [Required]
        public string RowVersion { get; set; } = string.Empty;
    }
}