using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ShoeStoreWpf.Models
{
    public class LookupItem
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string ExtraInfo { get; set; }

        public override string ToString()
        {
            return Name;
        }
    }
}
