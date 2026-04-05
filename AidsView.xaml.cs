using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Printing;
using System.Windows.Input;

namespace AccountingApp
{
    public partial class AidsView : UserControl
    {
        private readonly string _connectionString = "Data Source=invoices.db";
        private AidEntry _aidToEdit = null;
        private readonly List<string> _projectNames = new List<string> { "الطرود الغذائية", "الملابس والأحذية", "معونة الشتاء", "الحقيبة المدرسية", "كسوة العيد", "إفطار صائم", "الأضاحي" };

        public AidsView()
        {
            InitializeComponent();
            InitializeDatabase();
            PopulateComboBoxes();
        }

        private void InitializeDatabase()
        {
            using (var conn = new SqliteConnection(_connectionString))
            {
                conn.Open();
                string sql = @"CREATE TABLE IF NOT EXISTS Aids (Id INTEGER PRIMARY KEY AUTOINCREMENT, ProjectName TEXT NOT NULL, DonorName TEXT, Date DATETIME NOT NULL, Amount REAL NOT NULL, Quantity INTEGER NOT NULL, DonationType TEXT, Year INTEGER NOT NULL);";
                using (var cmd = new SqliteCommand(sql, conn)) { cmd.ExecuteNonQuery(); }
            }
        }

        private void PopulateComboBoxes()
        {
            for (int year = 2020; year <= 2035; year++) { YearComboBox.Items.Add(year.ToString()); }
            YearComboBox.SelectedItem = DateTime.Now.Year.ToString();
            var searchProjects = new List<string> { "جميع المشاريع" };
            searchProjects.AddRange(_projectNames);
            SearchProjectComboBox.ItemsSource = searchProjects;
            SearchProjectComboBox.SelectedItem = "جميع المشاريع";
        }

        #region Event Handlers
        private void AidsView_Loaded(object sender, RoutedEventArgs e)
        {
            int currentYear = DateTime.Now.Year;
            SearchFromDateTextBox.Text = new DateTime(currentYear, 1, 1).ToString(AppSettings.DateFormat);
            SearchToDateTextBox.Text = DateTime.Now.ToString(AppSettings.DateFormat);
            RefreshSummaryGrid();
        }

        private void YearComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e) { if (IsLoaded) RefreshSummaryGrid(); }

        private void Search_Click(object sender, RoutedEventArgs e)
        {
            RefreshSummaryGrid();
        }

        private void ShowAll_Click(object sender, RoutedEventArgs e)
        {
            SearchProjectComboBox.SelectedItem = "جميع المشاريع";
            int currentYear = DateTime.Now.Year;
            SearchFromDateTextBox.Text = new DateTime(currentYear, 1, 1).ToString(AppSettings.DateFormat);
            SearchToDateTextBox.Text = DateTime.Now.ToString(AppSettings.DateFormat);
            RefreshSummaryGrid();
        }

        private void ProjectsSummaryDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            DateTime? fromDate = null, toDate = null;
            if (TryParseDate(SearchFromDateTextBox.Text, out DateTime fromDt, false)) fromDate = fromDt;
            if (TryParseDate(SearchToDateTextBox.Text, out DateTime toDt, false)) toDate = toDt;

            if (ProjectsSummaryDataGrid.SelectedItem is ProjectSummary selectedProject)
            {
                AidsDataGrid.ItemsSource = LoadAidDetails(selectedProject.ProjectName, fromDate, toDate);

                switch (selectedProject.ProjectName)
                {
                    case "الطرود الغذائية": QuantityColumn.Header = "عدد الطرود"; DonationTypeColumn.Header = "نوع التبرع"; QuantityColumn.Visibility = Visibility.Visible; DonationTypeColumn.Visibility = Visibility.Visible; break;
                    case "الملابس والأحذية": QuantityColumn.Header = "عدد الأسر"; DonationTypeColumn.Header = ""; QuantityColumn.Visibility = Visibility.Visible; DonationTypeColumn.Visibility = Visibility.Collapsed; break;
                    case "معونة الشتاء": QuantityColumn.Header = "عدد الأسر"; DonationTypeColumn.Header = "نوع التبرع"; QuantityColumn.Visibility = Visibility.Visible; DonationTypeColumn.Visibility = Visibility.Visible; break;
                    case "الحقيبة المدرسية": QuantityColumn.Header = "عدد الحقائب"; DonationTypeColumn.Header = "عدد الأسر"; QuantityColumn.Visibility = Visibility.Visible; DonationTypeColumn.Visibility = Visibility.Visible; break;
                    case "كسوة العيد": case "الأضاحي": QuantityColumn.Header = "عدد الأسر"; DonationTypeColumn.Header = ""; QuantityColumn.Visibility = Visibility.Visible; DonationTypeColumn.Visibility = Visibility.Collapsed; break;
                    case "إفطار صائم": QuantityColumn.Header = "عدد الوجبات"; DonationTypeColumn.Header = "عدد الأسر"; QuantityColumn.Visibility = Visibility.Visible; DonationTypeColumn.Visibility = Visibility.Visible; break;
                    default: QuantityColumn.Header = "الكمية/العدد"; DonationTypeColumn.Header = "نوع التبرع"; QuantityColumn.Visibility = Visibility.Visible; DonationTypeColumn.Visibility = Visibility.Visible; break;
                }
            }
            else
            {
                AidsDataGrid.ItemsSource = null;
                QuantityColumn.Header = "الكمية/العدد";
                DonationTypeColumn.Header = "نوع التبرع";
                QuantityColumn.Visibility = Visibility.Visible;
                DonationTypeColumn.Visibility = Visibility.Visible;
            }
        }

        private void AidsDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e) { }

        private void AddAid_Click(object sender, RoutedEventArgs e)
        {
            var tab = AidEntryTabControl.SelectedItem as TabItem;
            if (tab == null) return;
            string projectName = tab.Header.ToString();
            var entry = new AidEntry { ProjectName = projectName, Year = int.Parse(YearComboBox.SelectedItem.ToString()) };

            try
            {
                bool success = PopulateAidEntry(entry, projectName);
                if (!success) return;
            }
            catch (FormatException)
            {
                MessageBox.Show("الرجاء التأكد من إدخال أرقام صحيحة في حقلي المبلغ والكمية.", "خطأ في الإدخال", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (_aidToEdit == null)
            {
                SaveAidEntry(entry);
                MessageBox.Show("تمت إضافة الإدخال بنجاح.", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                entry.Id = _aidToEdit.Id;
                UpdateAidEntry(entry);
                MessageBox.Show("تم تحديث الإدخال بنجاح.", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            RefreshSummaryGrid();
            ClearInputFields(projectName);
            ExitEditMode();
        }

        private void EditAid_Click(object sender, RoutedEventArgs e)
        {
            var selectedAid = (sender as FrameworkElement)?.DataContext as AidEntry;
            if (selectedAid != null)
            {
                _aidToEdit = selectedAid;
                var tabToSelect = AidEntryTabControl.Items.OfType<TabItem>().FirstOrDefault(t => t.Header.ToString() == selectedAid.ProjectName);
                if (tabToSelect != null)
                {
                    AidEntryTabControl.SelectedItem = tabToSelect;
                    PopulateUIForEdit(selectedAid);
                    SetButtonContent(selectedAid.ProjectName, "تحديث الإدخال");
                    tabToSelect.BringIntoView();
                }
            }
            else
            {
                MessageBox.Show("لم يتم العثور على بيانات السجل المحدد.", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DeleteAid_Click(object sender, RoutedEventArgs e)
        {
            var selectedAid = (sender as FrameworkElement)?.DataContext as AidEntry;
            if (selectedAid != null)
            {
                if (MessageBox.Show("هل أنت متأكد من رغبتك في حذف هذا السجل؟", "تأكيد الحذف", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
                {
                    DeleteAidEntry(selectedAid.Id);
                    RefreshSummaryGrid();
                }
            }
        }

        private void Print_Click(object sender, RoutedEventArgs e)
        {
            string filterProject = SearchProjectComboBox.SelectedItem as string;
            if (filterProject == "جميع المشاريع") filterProject = null;

            DateTime? fromDate = null, toDate = null;
            if (TryParseDate(SearchFromDateTextBox.Text, out DateTime fromDt, false)) fromDate = fromDt;
            if (TryParseDate(SearchToDateTextBox.Text, out DateTime toDt, false)) toDate = toDt;

            var allEntries = LoadAllAidDetailsForPrinting(filterProject, fromDate, toDate);
            if (!allEntries.Any()) { MessageBox.Show("لا توجد بيانات للطباعة."); return; }
            PrintDialog printDialog = new PrintDialog();
            if (printDialog.ShowDialog() == true)
            {
                FlowDocument doc = CreatePrintDocument(allEntries, filterProject, fromDate, toDate);
                doc.PagePadding = new Thickness(50);
                doc.ColumnWidth = printDialog.PrintableAreaWidth;
                printDialog.PrintDocument(((IDocumentPaginatorSource)doc).DocumentPaginator, "تقرير المساعدات");
            }
        }
        #endregion

        #region Database Interaction
        private void SaveAidEntry(AidEntry entry)
        {
            using (var conn = new SqliteConnection(_connectionString))
            {
                conn.Open();
                var sql = "INSERT INTO Aids (ProjectName, DonorName, Date, Amount, Quantity, DonationType, Year) VALUES (@ProjectName, @DonorName, @Date, @Amount, @Quantity, @DonationType, @Year)";
                using (var cmd = new SqliteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@ProjectName", entry.ProjectName);
                    cmd.Parameters.AddWithValue("@DonorName", (object)entry.DonorName ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Date", entry.Date.ToString("yyyy-MM-dd"));
                    cmd.Parameters.AddWithValue("@Amount", entry.Amount);
                    cmd.Parameters.AddWithValue("@Quantity", entry.Quantity);
                    cmd.Parameters.AddWithValue("@DonationType", (object)entry.DonationType ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Year", entry.Year);
                    cmd.ExecuteNonQuery();
                }
            }
        }
        private void UpdateAidEntry(AidEntry entry)
        {
            try
            {
                using (var conn = new SqliteConnection(_connectionString))
                {
                    conn.Open();
                    var sql = "UPDATE Aids SET ProjectName = @ProjectName, DonorName = @DonorName, Date = @Date, Amount = @Amount, Quantity = @Quantity, DonationType = @DonationType, Year = @Year WHERE Id = @Id";
                    using (var cmd = new SqliteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@ProjectName", entry.ProjectName);
                        cmd.Parameters.AddWithValue("@DonorName", (object)entry.DonorName ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Date", entry.Date.ToString("yyyy-MM-dd"));
                        cmd.Parameters.AddWithValue("@Amount", entry.Amount);
                        cmd.Parameters.AddWithValue("@Quantity", entry.Quantity);
                        cmd.Parameters.AddWithValue("@DonationType", (object)entry.DonationType ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Year", entry.Year);
                        cmd.Parameters.AddWithValue("@Id", entry.Id);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (SqliteException ex)
            {
                MessageBox.Show("حدث خطأ أثناء تحديث البيانات: " + ex.Message, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void DeleteAidEntry(int id)
        {
            try
            {
                using (var conn = new SqliteConnection(_connectionString))
                {
                    conn.Open();
                    var sql = "DELETE FROM Aids WHERE Id = @Id";
                    using (var cmd = new SqliteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (SqliteException ex)
            {
                MessageBox.Show("حدث خطأ أثناء حذف البيانات: " + ex.Message, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private List<ProjectSummary> LoadProjectsSummary(string filterProject, DateTime? fromDate, DateTime? toDate)
        {
            var list = new List<ProjectSummary>();
            using (var conn = new SqliteConnection(_connectionString))
            {
                conn.Open();
                var sql = new StringBuilder("SELECT ProjectName, SUM(Amount), SUM(Quantity) FROM Aids WHERE Year = @Year");
                var parameters = new Dictionary<string, object> { { "@Year", YearComboBox.SelectedItem.ToString() } };
                if (!string.IsNullOrEmpty(filterProject) && filterProject != "جميع المشاريع") { sql.Append(" AND ProjectName = @ProjectName"); parameters.Add("@ProjectName", filterProject); }
                if (fromDate.HasValue) { sql.Append(" AND date(Date) >= date(@FromDate)"); parameters.Add("@FromDate", fromDate.Value.ToString("yyyy-MM-dd")); }
                if (toDate.HasValue) { sql.Append(" AND date(Date) <= date(@ToDate)"); parameters.Add("@ToDate", toDate.Value.ToString("yyyy-MM-dd")); }

                sql.Append(" GROUP BY ProjectName");
                using (var cmd = new SqliteCommand(sql.ToString(), conn))
                {
                    foreach (var p in parameters) cmd.Parameters.AddWithValue(p.Key, p.Value);
                    using (var reader = cmd.ExecuteReader()) { while (reader.Read()) list.Add(new ProjectSummary { ProjectName = reader.GetString(0), TotalAmount = reader.IsDBNull(1) ? 0 : Convert.ToDecimal(reader.GetDouble(1)), TotalQuantity = reader.IsDBNull(2) ? 0 : reader.GetInt32(2) }); }
                }
            }
            return list;
        }

        private List<AidEntry> LoadAidDetails(string projectName, DateTime? fromDate, DateTime? toDate)
        {
            var list = new List<AidEntry>();
            using (var conn = new SqliteConnection(_connectionString))
            {
                conn.Open();
                var sql = new StringBuilder("SELECT Id, DonorName, Date, Amount, Quantity, DonationType, ProjectName FROM Aids WHERE ProjectName = @ProjectName AND Year = @Year");
                var parameters = new Dictionary<string, object> { { "@ProjectName", projectName }, { "@Year", YearComboBox.SelectedItem.ToString() } };
                if (fromDate.HasValue) { sql.Append(" AND date(Date) >= date(@FromDate)"); parameters.Add("@FromDate", fromDate.Value.ToString("yyyy-MM-dd")); }
                if (toDate.HasValue) { sql.Append(" AND date(Date) <= date(@ToDate)"); parameters.Add("@ToDate", toDate.Value.ToString("yyyy-MM-dd")); }
                sql.Append(" ORDER BY Date DESC");
                using (var cmd = new SqliteCommand(sql.ToString(), conn))
                {
                    foreach (var p in parameters) cmd.Parameters.AddWithValue(p.Key, p.Value);
                    using (var reader = cmd.ExecuteReader()) { while (reader.Read()) list.Add(new AidEntry { Id = reader.GetInt32(0), DonorName = reader.IsDBNull(1) ? "" : reader.GetString(1), Date = DateTime.Parse(reader.GetString(2)), Amount = reader.IsDBNull(3) ? 0 : Convert.ToDecimal(reader.GetDouble(3)), Quantity = reader.IsDBNull(4) ? 0 : reader.GetInt32(4), DonationType = reader.IsDBNull(5) ? "" : reader.GetString(5), ProjectName = reader.GetString(6) }); }
                }
            }
            return list;
        }

        private List<AidEntry> LoadAllAidDetailsForPrinting(string projectFilter, DateTime? fromDate, DateTime? toDate)
        {
            var list = new List<AidEntry>();
            using (var conn = new SqliteConnection(_connectionString))
            {
                conn.Open();
                var sql = new StringBuilder("SELECT ProjectName, DonorName, Date, Amount, Quantity, DonationType FROM Aids WHERE Year = @Year");
                var parameters = new Dictionary<string, object> { { "@Year", YearComboBox.SelectedItem.ToString() } };
                if (!string.IsNullOrEmpty(projectFilter)) { sql.Append(" AND ProjectName = @ProjectName"); parameters.Add("@ProjectName", projectFilter); }
                if (fromDate.HasValue) { sql.Append(" AND date(Date) >= date(@FromDate)"); parameters.Add("@FromDate", fromDate.Value.ToString("yyyy-MM-dd")); }
                if (toDate.HasValue) { sql.Append(" AND date(Date) <= date(@ToDate)"); parameters.Add("@ToDate", toDate.Value.ToString("yyyy-MM-dd")); }
                sql.Append(" ORDER BY ProjectName, Date");
                using (var cmd = new SqliteCommand(sql.ToString(), conn))
                {
                    foreach (var p in parameters) cmd.Parameters.AddWithValue(p.Key, p.Value);
                    using (var reader = cmd.ExecuteReader()) { while (reader.Read()) list.Add(new AidEntry { ProjectName = reader.GetString(0), DonorName = reader.IsDBNull(1) ? "" : reader.GetString(1), Date = DateTime.Parse(reader.GetString(2)), Amount = reader.IsDBNull(3) ? 0 : Convert.ToDecimal(reader.GetDouble(3)), Quantity = reader.IsDBNull(4) ? 0 : reader.GetInt32(4), DonationType = reader.IsDBNull(5) ? "" : reader.GetString(5) }); }
                }
            }
            return list;
        }
        #endregion

        #region UI & Helpers
        private bool TryParseDate(string dateText, out DateTime date, bool showMessage = true)
        {
            date = default;
            if (string.IsNullOrWhiteSpace(dateText))
            {
                if (showMessage) MessageBox.Show("الرجاء إدخال التاريخ.");
                return !showMessage;
            }

            if (DateTime.TryParse(dateText, CultureInfo.GetCultureInfo("ar-JO"), DateTimeStyles.None, out date) ||
                DateTime.TryParseExact(dateText, AppSettings.DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
            {
                return true;
            }

            if (showMessage)
                MessageBox.Show($"صيغة التاريخ غير صحيحة. الرجاء استخدام الصيغة '{AppSettings.DateFormat}'.", "خطأ في التاريخ", MessageBoxButton.OK, MessageBoxImage.Error);

            return false;
        }

        private bool PopulateAidEntry(AidEntry entry, string projectName)
        {
            DateTime date;
            switch (projectName)
            {
                case "الطرود الغذائية":
                    if (!TryParseDate(FoodDateTextBox.Text, out date)) { return false; }
                    entry.Date = date; entry.DonorName = FoodDonor.Text; entry.DonationType = FoodType.Text;
                    entry.Quantity = ParseInt(FoodQuantity.Text); entry.Amount = ParseDecimal(FoodAmount.Text);
                    break;
                case "الملابس والأحذية":
                    if (!TryParseDate(ClothesDateTextBox.Text, out date)) { return false; }
                    entry.Date = date; entry.DonorName = ClothesDonor.Text;
                    entry.Quantity = ParseInt(ClothesQuantity.Text); entry.Amount = ParseDecimal(ClothesAmount.Text);
                    break;
                case "معونة الشتاء":
                    if (!TryParseDate(WinterDateTextBox.Text, out date)) { return false; }
                    entry.Date = date; entry.DonorName = WinterDonor.Text; entry.DonationType = WinterType.Text;
                    entry.Quantity = ParseInt(WinterQuantity.Text); entry.Amount = ParseDecimal(WinterAmount.Text);
                    break;
                case "الحقيبة المدرسية":
                    if (!TryParseDate(BagDateTextBox.Text, out date)) { return false; }
                    entry.Date = date; entry.DonorName = BagDonor.Text; entry.Quantity = ParseInt(BagQuantity.Text);
                    entry.DonationType = $"أسر: {ParseInt(BagFamilies.Text)}"; entry.Amount = ParseDecimal(BagAmount.Text);
                    break;
                case "كسوة العيد":
                    if (!TryParseDate(EidDateTextBox.Text, out date)) { return false; }
                    entry.Date = date; entry.DonorName = EidDonor.Text;
                    entry.Quantity = ParseInt(EidQuantity.Text); entry.Amount = ParseDecimal(EidAmount.Text);
                    break;
                case "إفطار صائم":
                    if (!TryParseDate(IftarDateTextBox.Text, out date)) { return false; }
                    entry.Date = date; entry.DonorName = IftarDonor.Text; entry.Quantity = ParseInt(IftarQuantity.Text);
                    entry.DonationType = $"أسر: {ParseInt(IftarFamilies.Text)}"; entry.Amount = ParseDecimal(IftarAmount.Text);
                    break;
                case "الأضاحي":
                    if (!TryParseDate(UdhiyahDateTextBox.Text, out date)) { return false; }
                    entry.Date = date; entry.DonorName = UdhiyahDonor.Text;
                    entry.Quantity = ParseInt(UdhiyahQuantity.Text); entry.Amount = ParseDecimal(UdhiyahAmount.Text);
                    break;
                default: MessageBox.Show("نوع المشروع غير معروف."); return false;
            }
            return true;
        }

        private void PopulateUIForEdit(AidEntry entry)
        {
            string dateString = entry.Date.ToString(AppSettings.DateFormat);
            switch (entry.ProjectName)
            {
                case "الطرود الغذائية":
                    FoodDateTextBox.Text = dateString; FoodDonor.Text = entry.DonorName; FoodType.Text = entry.DonationType;
                    FoodQuantity.Text = entry.Quantity == 0 ? string.Empty : entry.Quantity.ToString();
                    FoodAmount.Text = entry.Amount == 0 ? string.Empty : entry.Amount.ToString("G29");
                    break;
                case "الملابس والأحذية":
                    ClothesDateTextBox.Text = dateString; ClothesDonor.Text = entry.DonorName;
                    ClothesQuantity.Text = entry.Quantity == 0 ? string.Empty : entry.Quantity.ToString();
                    ClothesAmount.Text = entry.Amount == 0 ? string.Empty : entry.Amount.ToString("G29");
                    break;
                case "معونة الشتاء":
                    WinterDateTextBox.Text = dateString; WinterDonor.Text = entry.DonorName; WinterType.Text = entry.DonationType;
                    WinterQuantity.Text = entry.Quantity == 0 ? string.Empty : entry.Quantity.ToString();
                    WinterAmount.Text = entry.Amount == 0 ? string.Empty : entry.Amount.ToString("G29");
                    break;
                case "الحقيبة المدرسية":
                    BagDateTextBox.Text = dateString; BagDonor.Text = entry.DonorName;
                    BagQuantity.Text = entry.Quantity == 0 ? string.Empty : entry.Quantity.ToString();
                    if (entry.DonationType != null && entry.DonationType.StartsWith("أسر: ")) { BagFamilies.Text = entry.DonationType.Replace("أسر: ", "").Trim(); } else { BagFamilies.Clear(); }
                    BagAmount.Text = entry.Amount == 0 ? string.Empty : entry.Amount.ToString("G29");
                    break;
                case "كسوة العيد":
                    EidDateTextBox.Text = dateString; EidDonor.Text = entry.DonorName;
                    EidQuantity.Text = entry.Quantity == 0 ? string.Empty : entry.Quantity.ToString();
                    EidAmount.Text = entry.Amount == 0 ? string.Empty : entry.Amount.ToString("G29");
                    break;
                case "إفطار صائم":
                    IftarDateTextBox.Text = dateString; IftarDonor.Text = entry.DonorName;
                    IftarQuantity.Text = entry.Quantity == 0 ? string.Empty : entry.Quantity.ToString();
                    if (entry.DonationType != null && entry.DonationType.StartsWith("أسر: ")) { IftarFamilies.Text = entry.DonationType.Replace("أسر: ", "").Trim(); } else { IftarFamilies.Clear(); }
                    IftarAmount.Text = entry.Amount == 0 ? string.Empty : entry.Amount.ToString("G29");
                    break;
                case "الأضاحي":
                    UdhiyahDateTextBox.Text = dateString; UdhiyahDonor.Text = entry.DonorName;
                    UdhiyahQuantity.Text = entry.Quantity == 0 ? string.Empty : entry.Quantity.ToString();
                    UdhiyahAmount.Text = entry.Amount == 0 ? string.Empty : entry.Amount.ToString("G29");
                    break;
            }
        }

        private int ParseInt(string text) { return string.IsNullOrWhiteSpace(text) ? 0 : int.Parse(text); }
        private decimal ParseDecimal(string text) { return string.IsNullOrWhiteSpace(text) ? 0 : decimal.Parse(text); }

        private void RefreshSummaryGrid()
        {
            if (YearComboBox.SelectedItem == null) return;

            DateTime? fromDate = null, toDate = null;
            if (TryParseDate(SearchFromDateTextBox.Text, out DateTime fromDt, false)) fromDate = fromDt;
            if (TryParseDate(SearchToDateTextBox.Text, out DateTime toDt, false)) toDate = toDt;
            string filterProject = SearchProjectComboBox.SelectedItem as string;
            var selectedProjectSummary = ProjectsSummaryDataGrid.SelectedItem as ProjectSummary;

            ProjectsSummaryDataGrid.ItemsSource = LoadProjectsSummary(filterProject, fromDate, toDate);

            if (selectedProjectSummary != null)
            {
                var itemToReselect = ProjectsSummaryDataGrid.Items.OfType<ProjectSummary>().FirstOrDefault(p => p.ProjectName == selectedProjectSummary.ProjectName);
                if (itemToReselect != null)
                {
                    ProjectsSummaryDataGrid.SelectedItem = itemToReselect;
                }
            }

            if (ProjectsSummaryDataGrid.SelectedItem == null && ProjectsSummaryDataGrid.Items.Count > 0)
            {
                ProjectsSummaryDataGrid.SelectedIndex = 0;
            }
            else if (ProjectsSummaryDataGrid.Items.Count == 0)
            {
                AidsDataGrid.ItemsSource = null;
            }

            ProjectsSummaryDataGrid_SelectionChanged(null, null);
        }

        private void ClearInputFields(string projectName)
        {
            switch (projectName)
            {
                case "الطرود الغذائية": FoodDateTextBox.Clear(); FoodDonor.Clear(); FoodType.Clear(); FoodQuantity.Clear(); FoodAmount.Clear(); break;
                case "الملابس والأحذية": ClothesDateTextBox.Clear(); ClothesDonor.Clear(); ClothesQuantity.Clear(); ClothesAmount.Clear(); break;
                case "معونة الشتاء": WinterDateTextBox.Clear(); WinterDonor.Clear(); WinterType.Clear(); WinterQuantity.Clear(); WinterAmount.Clear(); break;
                case "الحقيبة المدرسية": BagDateTextBox.Clear(); BagDonor.Clear(); BagQuantity.Clear(); BagFamilies.Clear(); BagAmount.Clear(); break;
                case "كسوة العيد": EidDateTextBox.Clear(); EidDonor.Clear(); EidQuantity.Clear(); EidAmount.Clear(); break;
                case "إفطار صائم": IftarDateTextBox.Clear(); IftarDonor.Clear(); IftarQuantity.Clear(); IftarFamilies.Clear(); IftarAmount.Clear(); break;
                case "الأضاحي": UdhiyahDateTextBox.Clear(); UdhiyahDonor.Clear(); UdhiyahQuantity.Clear(); UdhiyahAmount.Clear(); break;
            }
        }

        private void SetButtonContent(string projectName, string content)
        {
            switch (projectName)
            {
                case "الطرود الغذائية": AddFoodButton.Content = content; break;
                case "الملابس والأحذية": AddClothesButton.Content = content; break;
                case "معونة الشتاء": AddWinterButton.Content = content; break;
                case "الحقيبة المدرسية": AddBagButton.Content = content; break;
                case "كسوة العيد": AddEidButton.Content = content; break;
                case "إفطار صائم": AddIftarButton.Content = content; break;
                case "الأضاحي": AddUdhiyahButton.Content = content; break;
            }
        }

        private void ExitEditMode()
        {
            if (_aidToEdit != null)
            {
                SetButtonContent(_aidToEdit.ProjectName, "إضافة إدخال");
            }
            _aidToEdit = null;
        }

        // --- NEW & MODIFIED METHODS FOR DATE AUTO-COMPLETE ---

        // هذه الدالة الجديدة لمعالجة الضغط على Enter في حقول التواريخ
        private void DateInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                TextBox txt = sender as TextBox;
                if (txt != null && !string.IsNullOrWhiteSpace(txt.Text))
                {
                    // 1. تنسيق التاريخ
                    txt.Text = FormatDateString(txt.Text);

                    // 2. نقل التركيز للحقل التالي (مثل MoveFocusOnEnter)
                    e.Handled = true;
                    TraversalRequest request = new TraversalRequest(FocusNavigationDirection.Next);
                    request.Wrapped = true;
                    ((UIElement)sender).MoveFocus(request);
                }
            }
        }

        // الدالة المساعدة لتحويل النص إلى تاريخ كامل
        private string FormatDateString(string input)
        {
            try
            {
                input = input.Trim();
                // التقسيم بناء على الفواصل المشهورة
                string[] parts = input.Split(new char[] { '/', '.', '-' }, StringSplitOptions.RemoveEmptyEntries);

                int day, month, year;

                // نحاول أخذ السنة من الكومبو بوكس الخاص بالسنة، وإلا نستخدم السنة الحالية
                int selectedYear = DateTime.Now.Year;
                if (YearComboBox.SelectedItem != null)
                {
                    int.TryParse(YearComboBox.SelectedItem.ToString(), out selectedYear);
                }

                if (parts.Length == 2)
                {
                    // الحالة: يوم/شهر (1/6)
                    day = int.Parse(parts[0]);
                    month = int.Parse(parts[1]);
                    year = selectedYear; // إكمال السنة تلقائياً من السنة المختارة
                }
                else if (parts.Length == 3)
                {
                    // الحالة: تاريخ كامل
                    day = int.Parse(parts[0]);
                    month = int.Parse(parts[1]);
                    year = int.Parse(parts[2]);
                    // تصحيح السنة المختصرة (25 -> 2025)
                    if (year < 100) year += 2000;
                }
                else if (parts.Length == 1)
                {
                    // الحالة: رقم واحد (اليوم فقط) - اختياري
                    day = int.Parse(parts[0]);
                    month = DateTime.Now.Month;
                    year = selectedYear;
                }
                else
                {
                    return input;
                }

                // إنشاء تاريخ للتحقق من صحته وتنسيقه
                DateTime dt = new DateTime(year, month, day);
                // استخدام تنسيق التطبيق الموحد أو تنسيق قياسي
                return dt.ToString(AppSettings.DateFormat);
            }
            catch
            {
                // في حال حدوث خطأ في التحويل، نرجع النص كما هو
                return input;
            }
        }

        private void MoveFocusOnEnter(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                var request = new TraversalRequest(FocusNavigationDirection.Next);
                if (Keyboard.FocusedElement is UIElement elementWithFocus && elementWithFocus.MoveFocus(request))
                {
                    e.Handled = true;
                }
            }
        }

        private void LastField_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                AddAid_Click(sender, new RoutedEventArgs());
                e.Handled = true;
            }
        }

        private FlowDocument CreatePrintDocument(List<AidEntry> data, string project, DateTime? fromDate, DateTime? toDate)
        {
            var doc = new FlowDocument { FlowDirection = FlowDirection.RightToLeft, FontFamily = new FontFamily("Arial") };
            string title = "تقرير المساعدات" + (!string.IsNullOrEmpty(project) ? $" - {project}" : "");
            doc.Blocks.Add(new Paragraph(new Run(title)) { FontSize = 20, FontWeight = FontWeights.Bold, TextAlignment = TextAlignment.Center });
            doc.Blocks.Add(new Paragraph(new Run($"من: {(fromDate.HasValue ? fromDate.Value.ToString(AppSettings.DateFormat) : "البداية")}  إلى: {(toDate.HasValue ? toDate.Value.ToString(AppSettings.DateFormat) : "النهاية")}")) { FontSize = 12, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 0, 20) });
            var table = new Table { CellSpacing = 0, BorderBrush = Brushes.Gray, BorderThickness = new Thickness(1) };
            doc.Blocks.Add(table);

            table.Columns.Add(new TableColumn { Width = new GridLength(1.5, GridUnitType.Star) });
            table.Columns.Add(new TableColumn { Width = new GridLength(1.5, GridUnitType.Star) });
            table.Columns.Add(new TableColumn { Width = new GridLength(1, GridUnitType.Star) });
            table.Columns.Add(new TableColumn { Width = new GridLength(1.2, GridUnitType.Star) });
            table.Columns.Add(new TableColumn { Width = new GridLength(1, GridUnitType.Star) });

            var headerRowGroup = new TableRowGroup();
            table.RowGroups.Add(headerRowGroup);
            var headerRow = new TableRow { Background = Brushes.LightGray, FontWeight = FontWeights.Bold };
            headerRowGroup.Rows.Add(headerRow);

            headerRow.Cells.Add(new TableCell(new Paragraph(new Run("المشروع"))) { Padding = new Thickness(5), BorderBrush = Brushes.Gray, BorderThickness = new Thickness(0, 0, 1, 1) });
            headerRow.Cells.Add(new TableCell(new Paragraph(new Run("المتبرع"))) { Padding = new Thickness(5), BorderBrush = Brushes.Gray, BorderThickness = new Thickness(0, 0, 1, 1) });
            headerRow.Cells.Add(new TableCell(new Paragraph(new Run("التاريخ"))) { Padding = new Thickness(5), BorderBrush = Brushes.Gray, BorderThickness = new Thickness(0, 0, 1, 1) });
            headerRow.Cells.Add(new TableCell(new Paragraph(new Run("الكمية/النوع"))) { Padding = new Thickness(5), BorderBrush = Brushes.Gray, BorderThickness = new Thickness(0, 0, 1, 1) });
            headerRow.Cells.Add(new TableCell(new Paragraph(new Run("المبلغ"))) { Padding = new Thickness(5), BorderBrush = Brushes.Gray, BorderThickness = new Thickness(0, 0, 0, 1) });

            var dataGroup = new TableRowGroup();
            table.RowGroups.Add(dataGroup);
            foreach (var item in data)
            {
                var dataRow = new TableRow();
                dataGroup.Rows.Add(dataRow);
                dataRow.Cells.Add(new TableCell(new Paragraph(new Run(item.ProjectName))) { Padding = new Thickness(5), BorderBrush = Brushes.Gainsboro, BorderThickness = new Thickness(0, 0, 1, 1) });
                dataRow.Cells.Add(new TableCell(new Paragraph(new Run(item.DonorName))) { Padding = new Thickness(5), BorderBrush = Brushes.Gainsboro, BorderThickness = new Thickness(0, 0, 1, 1) });
                dataRow.Cells.Add(new TableCell(new Paragraph(new Run(item.Date.ToString(AppSettings.DateFormat)))) { Padding = new Thickness(5), BorderBrush = Brushes.Gainsboro, BorderThickness = new Thickness(0, 0, 1, 1) });
                string qty = item.Quantity > 0 ? item.Quantity.ToString() : "";
                if (!string.IsNullOrWhiteSpace(item.DonationType))
                {
                    qty += string.IsNullOrEmpty(qty) ? item.DonationType : $" ({item.DonationType})";
                }
                dataRow.Cells.Add(new TableCell(new Paragraph(new Run(qty))) { Padding = new Thickness(5), BorderBrush = Brushes.Gainsboro, BorderThickness = new Thickness(0, 0, 1, 1) });
                dataRow.Cells.Add(new TableCell(new Paragraph(new Run(item.Amount > 0 ? item.Amount.ToString("N3") : ""))) { Padding = new Thickness(5), BorderBrush = Brushes.Gainsboro, BorderThickness = new Thickness(0, 0, 0, 1) });
            }
            return doc;
        }
        #endregion
    }
}