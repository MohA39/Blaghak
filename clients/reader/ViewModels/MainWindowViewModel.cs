using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.ReactiveUI;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DynamicData;
using DynamicData.Alias;
using DynamicData.Binding;
using Flurl.Http;
using Newtonsoft.Json;
using QuestPDF.Fluent;
using reader.API;
using reader.API.Types;
using reader.Lang;
using reader.ReportGeneration.ReportDocument;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Mail;
using System.Reactive.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
namespace reader.ViewModels
{
    public partial class MainWindowViewModel : ViewModelBase
    {
        public ICommand CellDoubleTappedCommand { get; }

        public event Action? ScrollToEndRequested;

        [ObservableProperty]
        private Report _selectedReport;

        [ObservableProperty]
        private int _selectedTabIndex;

        [ObservableProperty]
        private bool _viewReportEnabled = false;

        [ObservableProperty]
        private string _newCommentText = "";

        [ObservableProperty]
        private string[] _timeframeOptions = new[] { "أسبوعي", "شهري", "سنوي", "مخصص" };

        private List<Department> departments = new List<Department>();

        private List<Category> categories = new List<Category>();
        public string[] DepartmentOptions => departments.Select(x => x.Name).ToArray();

        public string[] CategoryOptions => categories.Select(x => x.Arabic_name).ToArray();


        [ObservableProperty]
        private bool _englishToggleChecked = false;

        [ObservableProperty]
        private bool _summaryToggleChecked = false;

        public string ReportBody =>
            (SelectedReport is null)
                ? ""
                : SummaryToggleChecked ? SelectedReport.Summary : SelectedReport.Content;


        private SourceCache<Report, string> _reportCache = new(x => x.Id);
        private readonly ReadOnlyObservableCollection<Report> _reports;
        public ReadOnlyObservableCollection<Report> Reports => _reports;


        private static Dictionary<string, string> _regions = Region.regions;

        [ObservableProperty]
        private ObservableCollection<string> _arabicRegions = new ObservableCollection<string>(_regions.Values);

        [ObservableProperty]
        private int _regionFilterSelectedIndex = 0;

        [ObservableProperty]
        private int _statusFilterSelectedIndex = 0;

        [ObservableProperty]
        private int _selectedAnalyticsRegion = 0;

        [ObservableProperty]
        private DateTimeOffset? _analyticsStartDate;
        [ObservableProperty]
        private DateTimeOffset? _analyticsEndDate;

        [ObservableProperty]
        private int _analyticsSelectedTimeframe = 0;

        public bool IsCustomTimeframe => AnalyticsSelectedTimeframe == 3;

        [ObservableProperty]
        private string _searchBarText = "";

        public ObservableCollection<ActionOption> ActionOptions { get; } = new()
{
    new ActionOption { Type = ActionType.Status, DisplayName = "Open" },
        new ActionOption { Type = ActionType.Status, DisplayName = "On Hold" },
    new ActionOption { Type = ActionType.Status, DisplayName = "Resolved" },
    new ActionOption { Type = ActionType.Status, DisplayName = "Closed"    },
    new ActionOption { Type = ActionType.Priority, DisplayName = "Update Priority"},
    new ActionOption { Type = ActionType.Department, DisplayName = "Redirect to Department" },
    new ActionOption { Type = ActionType.Category, DisplayName = "Update Category" }
};

        public List<string> ArabicActions => new List<string>() { "الجميع" }.Union(ActionOptions.Where(x => x.Type == ActionType.Status).Select(x => x.DisplayNameArabic)).ToList();


        [ObservableProperty]
        private ActionOption _selectedAction;


        [ObservableProperty]
        private double _selectedPriority;

        [ObservableProperty]
        private int _selectedDepartmentIndex;

        [ObservableProperty]
        private int _selectedCategoryIndex;


        [ObservableProperty]
        private string _reportGenerationStatusText = "";

        public MainWindowViewModel()
        {
            _arabicRegions.Insert(0, "الجميع");
            CellDoubleTappedCommand = new RelayCommand<Report>(OnCellDoubleTapped);

            // Fill DataGrid
            _reportCache.AddOrUpdate(Requests.GetReports());

            // Initialize data stores from API
            departments = Requests.GetDepartments();
            categories = Requests.GetCategories();
            
            // Filtering, sorting, and localization
            _reportCache.Connect()
            .Filter(x => StatusFilterSelectedIndex == 0 ? true : x.Status == ActionOptions[StatusFilterSelectedIndex - 1].DisplayName)
            .Filter(x => RegionFilterSelectedIndex == 0 ? true : x.Region == _regions.Keys.ToArray()[RegionFilterSelectedIndex - 1])
            .Filter(x => _searchBarText == "" ? true : x.Title.Contains(_searchBarText))
        .Sort(
    SortExpressionComparer<Report>
        .Descending(r => r.Priority)
        //.ThenByAscending(r => r.Id)
        )
        .Select(x => x with { Region = _regions.ContainsKey(x.Region) ? _regions[x.Region] : x.Region })
        .Bind(out _reports)
        .Subscribe();

            // Refresh datagrid every 10s
            RunInBackground(TimeSpan.FromSeconds(10), () => {
                List<Report> reports = Requests.GetReports();
                var ids = reports.Select(r => r.Id).ToHashSet();

                _reportCache.Edit(innerCache =>
                {
                   
                    innerCache.AddOrUpdate(reports);
                    innerCache.RemoveKeys(innerCache.Keys.Except(ids));
                });
            });
        }

        // Report is clicked
        private void OnCellDoubleTapped(Report item)
        {
            
            SelectedReport = Requests.GetReportDetails(item.Id);
            ScrollToEndRequested?.Invoke();
            SelectedTabIndex = 1;
            ViewReportEnabled = true;
        }


        async Task RunInBackground(TimeSpan timeSpan, Action action)
        {
            var periodicTimer = new PeriodicTimer(timeSpan);
            while (await periodicTimer.WaitForNextTickAsync())
            {
                action();
            }
        }

        [RelayCommand]
        private async Task GenerateReportAsync()
        {
            var Timeframe = GetAnalyticsTimeframe();
            string statusURL = Requests.StartAnalyticalReport(Timeframe.startDate, Timeframe.endDate);

            ReportGenerationStatusText = "بدأ إنشاء التقرير.";

            int Count = 0;
            while (true)
            {
                var status = Requests.GetAnalyticalReport(statusURL);
                ReportGenerationStatusText = "جارٍ إنشاء التقرير" + new string('.', Count % 4);
                if (status.status == "done")
                {
                    // Normalize result and return
                    RegionMapper.NormalizeRegions(status.result);
                    var analytics = status.result;

                    var charts = ChartGenerator.GenerateCharts(analytics);
                    var doc = new AnalyticsReportDocument(analytics, charts);

                    // Save to reports by date
                    var outputPath = Path.Combine(Environment.CurrentDirectory, "reports", $"report-{DateTime.Now.ToString("dd-MM-yyyy HH-mm-ss")}.pdf");
                    Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
                    doc.GeneratePdf(outputPath);

                    ReportGenerationStatusText = $"تم حفظ التقرير في {outputPath}";

                    Process.Start("explorer", "\"" + outputPath + "\"");
                    return;
                }
                else if (status.status == "failed")
                {

                    ReportGenerationStatusText = $"فشل إنشاء التقرير: {status.error}";
                    return;
                }
                Count++;
                await Task.Delay(3000); // wait 3s before polling again
            }
        }

        (DateTime startDate,  DateTime endDate) GetAnalyticsTimeframe()
        {
            switch (AnalyticsSelectedTimeframe)
            {
                // Weekly
                case 0:
                    return (DateTime.Now.AddDays(-7), DateTime.Now);
                // Monthly
                case 1:
                    return (DateTime.Now.AddMonths(-1), DateTime.Now);
                // Yearly
                case 2:
                    return (DateTime.Now.AddYears(-1), DateTime.Now);
                // Custom
                case 3:
                    DateTime[] dates = { AnalyticsStartDate.Value.DateTime, AnalyticsEndDate.Value.DateTime };
                    return (dates.Min(), dates.Max() );

            }

            throw new InvalidOperationException("Invalid selected time frame.");
        }

        [RelayCommand]
        private async Task SubmitCommentAsync()
        {
            switch (SelectedAction.Type)
            {
                case ActionType.Status:
                    Requests.AddComment(SelectedReport.Id, NewCommentText, "Status", null, null, null, SelectedAction.DisplayName);

                    break;
                case ActionType.Priority:
                    Requests.AddComment(SelectedReport.Id, NewCommentText, "Priority", null, null, Convert.ToDouble(SelectedPriority), null);

                    break;
                case ActionType.Department:
                    Requests.AddComment(SelectedReport.Id, NewCommentText, "Department", departments[SelectedDepartmentIndex].Id, null, null, null);

                    break;
                case ActionType.Category:
                    Requests.AddComment(SelectedReport.Id, NewCommentText, "Category", null, categories[SelectedCategoryIndex].Name, null, null);

                    break;
            }

            NewCommentText = "";

            await Task.Delay(1000);
            // refresh
            SelectedReport = Requests.GetReportDetails(SelectedReport.Id);
        }

        partial void OnSelectedReportChanged(Report value)
        {

            // Set the variables in the view report tab to the ones the report already has
            SelectedAction = ActionOptions.First(x => x.DisplayName == value.Status);
            SelectedPriority = value.Priority;
            SelectedCategoryIndex = categories.FindIndex(x => x.Name == value.Category);
            OnPropertyChanged(nameof(ReportBody));
        }

        partial void OnSummaryToggleCheckedChanged(bool value)
        {
            OnPropertyChanged(nameof(ReportBody));
        }

        partial void OnRegionFilterSelectedIndexChanged(int oldValue, int newValue)
        {
            _reportCache.Refresh();

        }

        partial void OnSearchBarTextChanged(string? oldValue, string newValue)
        {
            _reportCache.Refresh();
        }

        partial void OnStatusFilterSelectedIndexChanged(int oldValue, int newValue)
        {
            _reportCache.Refresh();
        }

        partial void OnAnalyticsSelectedTimeframeChanged(int oldValue, int newValue)
        {
            OnPropertyChanged(nameof(IsCustomTimeframe));
        }

    }
}
