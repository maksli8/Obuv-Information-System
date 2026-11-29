using System;
using System.Collections.Generic;
using System.Linq;

namespace ObuvCompanyApp.Models
{
    public class Order
    {
        public int OrderId { get; set; }
        public int ClientId { get; set; }
        public string ClientName { get; set; } = "";
        public DateTime OrderDate { get; set; }

        public List<OrderItem> Items { get; set; } = new();

        public decimal Total => Items.Sum(x => x.Quantity * x.Price);
    }

    public class OrderItem
    {
        public string Article { get; set; } = "";
        public decimal Size { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; }
    }
}