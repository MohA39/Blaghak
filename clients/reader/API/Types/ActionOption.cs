using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace reader.API.Types
{
    public enum ActionType
    {
        Status,
        Priority,
        Department,
        Category
    }

    public class ActionOption
    {
        public static Dictionary<string, string> Actions = new Dictionary<string, string>
{
    { "Open", "مفتوح" },
    { "On Hold", "معلّق" },
    { "Resolved", "تم الحل" },
    { "Closed", "مغلق" },
    { "Update Priority", "تحديث الأولوية" },
    { "Redirect to Department", "تحويل للقسم" },
    { "Update Category", "تحديث الفئة" },
};

        public ActionType Type { get; set; }
        public string DisplayName { get; set; }
        public string DisplayNameArabic => Actions[DisplayName];
        public override string ToString() => DisplayNameArabic;
    }
}
