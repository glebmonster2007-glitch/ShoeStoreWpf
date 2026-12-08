using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ShoeStoreWpf.Models
{
    public class ShoeItemDto
    {
        public int SizeItemID { get; set; }
        public int ShoeID { get; set; }
        public string SkuCode { get; set; }
        public string ModelName { get; set; }
        public string BrandName { get; set; }
        public string CategoryName { get; set; }
        public string Season { get; set; }
        public string Gender { get; set; }
        public double SizeValue { get; set; }
        public int StockQuantity { get; set; }
        public double BasePrice { get; set; }
    }
}
