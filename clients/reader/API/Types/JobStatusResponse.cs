using reader.ReportGeneration.ReportDocument;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace reader.API.Types
{
    public class JobStatusResponse<T>
    {
        public string status { get; set; }
        public T result { get; set; }
        public string error { get; set; }
    }
}
