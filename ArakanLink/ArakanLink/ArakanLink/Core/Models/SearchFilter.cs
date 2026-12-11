using System;
using System.Collections.Generic;
using System.Text;

namespace ArakanLink.Core.Models
{
    public enum SearchScope
    {
        All = 0,
        FCN = 1,
        ProGresId = 2,
        MoHaId = 3,
        Name = 4
    }

    public class SearchFilter
    {
        public string Query { get; set; } = string.Empty;
        public SearchScope Scope { get; set; } = SearchScope.All;
        public string? CampAddress { get; set; }
        public string? Sex { get; set; }
        public int PageSize { get; set; } = 50;
        public int PageIndex { get; set; } = 0;
    }
}
