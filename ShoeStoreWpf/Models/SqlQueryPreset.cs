using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ShoeStoreWpf.Models
{
    public class SqlQueryPreset
    {
        public string Title { get; set; }
        public string Description { get; set; }
        public string SqlText { get; set; }

        public override string ToString()
        {
            return Title;
        }
    }
}
