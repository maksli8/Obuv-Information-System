
using System.Windows.Media;

namespace ObuvCompanyApp.Models
{
    public class Product
    {
        public string Article { get; set; } = "";
        public string Name { get; set; } = "";
        public string Category { get; set; } = "";
        public string Manufacturer { get; set; } = "";
        public string Composition { get; set; } = "";

        public decimal Price { get; set; }
        public int Discount { get; set; }
        public decimal DiscountedPrice { get; set; }

        public int TotalQuantity { get; set; }

        public string StockText =>
            TotalQuantity > 5 ? "много" : "мало";


        public bool LowStock =>
            TotalQuantity <= 3;

        public string DiscountText =>
            $"Скидка {Discount}%";
        public bool HighDiscount => Discount > 15;

        public ImageSource? Photo { get; set; }
    }
}
