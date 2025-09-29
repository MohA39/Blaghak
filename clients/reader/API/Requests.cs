using Flurl.Http;
using reader.API.Helpers;
using reader.API.Types;
using reader.KeyManager;
using reader.ReportGeneration.ReportDocument;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using Tmds.DBus.Protocol;
using static System.Collections.Specialized.BitVector32;


namespace reader.API
{
    public static class Requests
    {
        const string serverUrl = "localhost:5000";

        // Gets all the reports in a basic form, used for populating the datagrid
        public static List<Report> GetReports()
        {
            
            return $"http://{serverUrl}/api/reports".Sign().GetJsonAsync<List<Report>>().GetAwaiter().GetResult();
        }

        // Used to get all report details, used when a report is opened or when a report is refreshed
        public static Report GetReportDetails(string ReportID)
        {
            Report report = $"http://{serverUrl}/api/report/{ReportID}".Sign().GetJsonAsync<Report>().GetAwaiter().GetResult();
            
            // NULL is needed to trigger default values in XAML
            report.FullName = report.FullName == "" ? null : report.FullName;
            report.GovId = report.GovId == "" ? null : report.GovId;
            report.Phone = report.Phone == "" ? null : report.Phone;
            report.Address = report.Address == "" ? null : report.Address;
            return report;
        }

        // Adds a comment to a report, with an associated action
        public static void AddComment(string reportID, string comment, string action, string? new_dept_id = null, string? new_category = null, double? new_priority = null, string? new_status = null)
        {
            object body = new { ReportID = reportID, Comment = comment, Action = action, New_dept_id = new_dept_id, New_category = new_category, New_priority = new_priority, New_status = new_status };

            $"http://{serverUrl}/api/comment".Sign(body).PostJsonAsync(body);
        }

        // Used to register for the first time
        public static UserKeyData Register(ECDsa key)
        {
            var payload = new
            {
                device_name = Environment.MachineName,
                public_key = key.ExportSubjectPublicKeyInfo()
            };
            return $"http://{serverUrl}/api/register"
                    .PostJsonAsync(payload)
                    .Result.GetJsonAsync<UserKeyData>().Result;

        }

        // Lists all departments
        public static List<Department> GetDepartments()
        {
            return $"http://{serverUrl}/api/departments".Sign().GetJsonAsync<List<Department>>().GetAwaiter().GetResult();

        }


        public static List<Category> GetCategories()
        {
            return $"http://{serverUrl}/api/categories".Sign().GetJsonAsync<List<Category>>().GetAwaiter().GetResult();

        }

        public static string StartAnalyticalReport(DateTime start, DateTime end)
        {
            var payload = new { startDate = start, endDate =  end };
            var startResponse = $"http://{serverUrl}/api/start-analytics"
    .Sign(payload).PostJsonAsync(payload)
    .ReceiveJson<StartJobResponse>().GetAwaiter().GetResult();

            return $"http://{serverUrl}{startResponse.StatusUrl}";

        }

        public static JobStatusResponse<AnalyticsModel> GetAnalyticalReport(string statusUrl)
        {
            return statusUrl.Sign().GetJsonAsync<JobStatusResponse<AnalyticsModel>>().GetAwaiter().GetResult();

        }
    }
}
