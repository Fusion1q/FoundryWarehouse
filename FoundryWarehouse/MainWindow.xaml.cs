using System;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace FoundryWarehouse
{
    public partial class MainWindow : Window
    {
        private readonly string connStr = "Data Source=DESKTOP-GKKTHD7;Initial Catalog=FoundryWarehouseDB;Integrated Security=True;";
        private DataTable materialsData;
        private string currentUser;
        private string currentRole;

        public MainWindow()
        {
            InitializeComponent();
            TxtLogin.Focus();
            TxtPassword.KeyDown += (s, e) => { if (e.Key == Key.Enter) BtnLogin_Click(s, e); };
        }

        // ========== АВТОРИЗАЦИЯ ==========
        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            string login = TxtLogin.Text.Trim();
            string pass = TxtPassword.Password.Trim();
            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(pass))
            { TxtError.Text = "Заполните все поля!"; return; }

            try
            {
                using (SqlConnection conn = new SqlConnection(connStr))
                {
                    conn.Open();
                    string query = "SELECT FullName, Role FROM Users WHERE Login=@l AND PasswordHash=@p";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@l", login);
                        cmd.Parameters.AddWithValue("@p", pass);
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                currentUser = r["FullName"].ToString();
                                currentRole = r["Role"].ToString();
                                ShowMainScreen();
                            }
                            else TxtError.Text = "Неверный логин или пароль!";
                        }
                    }
                }
            }
            catch (Exception ex) { TxtError.Text = "Ошибка подключения к БД!"; MessageBox.Show(ex.Message); }
        }

        private void ShowMainScreen()
        {
            LoginGrid.Visibility = Visibility.Collapsed;
            MainGrid.Visibility = Visibility.Visible;
            TxtWelcome.Text = $"Добро пожаловать, {currentUser}!";
            TxtRole.Text = currentRole;
            TxtDateTime.Text = DateTime.Now.ToString("dd MMMM yyyy, HH:mm");

            DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
            timer.Tick += (s, ev) => TxtDateTime.Text = DateTime.Now.ToString("dd MMMM yyyy, HH:mm");
            timer.Start();

            if (currentRole == "Администратор")
            {
                AdminSection.Visibility = Visibility.Visible;
                BtnUsers.Visibility = Visibility.Visible;
                BtnEditMaterials.Visibility = Visibility.Visible;
                BtnAddMaterial.Visibility = Visibility.Visible;
            }

            LoadDashboard();
            LoadMaterialsCombo();
        }

        // ========== НАВИГАЦИЯ ==========
        private void HideAllPanels()
        {
            PanelDashboard.Visibility = Visibility.Collapsed;
            PanelIncome.Visibility = Visibility.Collapsed;
            PanelOutcome.Visibility = Visibility.Collapsed;
            PanelReports.Visibility = Visibility.Collapsed;
            PanelInventory.Visibility = Visibility.Collapsed;
            PanelUsers.Visibility = Visibility.Collapsed;
            PanelEditMaterials.Visibility = Visibility.Collapsed;
        }

        private void BtnDashboard_Click(object sender, RoutedEventArgs e) { HideAllPanels(); PanelDashboard.Visibility = Visibility.Visible; LoadDashboard(); }
        private void BtnIncome_Click(object sender, RoutedEventArgs e) { HideAllPanels(); PanelIncome.Visibility = Visibility.Visible; LoadIncomeHistory(); }
        private void BtnOutcome_Click(object sender, RoutedEventArgs e) { HideAllPanels(); PanelOutcome.Visibility = Visibility.Visible; LoadOutcomeHistory(); }
        private void BtnReports_Click(object sender, RoutedEventArgs e) { HideAllPanels(); PanelReports.Visibility = Visibility.Visible; }
        private void BtnInventory_Click(object sender, RoutedEventArgs e) { HideAllPanels(); PanelInventory.Visibility = Visibility.Visible; LoadInventoryLog(); }
        private void BtnUsers_Click(object sender, RoutedEventArgs e) { HideAllPanels(); PanelUsers.Visibility = Visibility.Visible; LoadUsers(); }
        private void BtnEditMaterials_Click(object sender, RoutedEventArgs e) { HideAllPanels(); PanelEditMaterials.Visibility = Visibility.Visible; LoadEditMaterials(); }

        // ========== ЗАГРУЗКА ДАННЫХ ==========
        private DataTable ExecuteQuery(string query)
        {
            DataTable dt = new DataTable();
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                using (SqlDataAdapter adp = new SqlDataAdapter(query, conn))
                {
                    adp.Fill(dt);
                }
            }
            return dt;
        }

        private void LoadDashboard()
        {
            try
            {
                string query = @"SELECT MaterialID AS 'ID', Name AS 'Наименование', ISNULL(AlloyMark,'-') AS 'Марка', 
                                Unit AS 'Ед.', CurrentStock AS 'Остаток', MinStock AS 'Мин.запас', 
                                Price AS 'Цена', CAST(CurrentStock*Price AS DECIMAL(18,2)) AS 'Стоимость',
                                ISNULL(StorageLocation,'-') AS 'Расположение' FROM Materials ORDER BY Name";
                materialsData = ExecuteQuery(query);
                DgMaterials.ItemsSource = materialsData.DefaultView;

                TxtTotalItems.Text = materialsData.Rows.Count.ToString();
                TxtTotalStock.Text = materialsData.AsEnumerable().Sum(r => r.Field<decimal>("Остаток")).ToString("N1");
                TxtDeficit.Text = materialsData.AsEnumerable().Count(r => r.Field<decimal>("Остаток") < r.Field<decimal>("Мин.запас")).ToString();
                TxtNormal.Text = materialsData.AsEnumerable().Count(r => r.Field<decimal>("Остаток") >= r.Field<decimal>("Мин.запас")).ToString();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка загрузки: " + ex.Message); }
        }

        private void LoadMaterialsCombo()
        {
            try
            {
                DataTable dt = ExecuteQuery("SELECT MaterialID, Name FROM Materials ORDER BY Name");
                ComboBox[] combos = { CmbIncomeMaterial, CmbOutcomeMaterial, CmbInventoryMaterial };
                foreach (var combo in combos)
                {
                    combo.ItemsSource = dt.DefaultView;
                    combo.DisplayMemberPath = "Name";
                    combo.SelectedValuePath = "MaterialID";
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка загрузки справочника: " + ex.Message); }
        }

        // ========== ПРИХОД ==========
        private void BtnProcessIncome_Click(object sender, RoutedEventArgs e)
        {
            if (CmbIncomeMaterial.SelectedValue == null || string.IsNullOrEmpty(TxtIncomeQty.Text))
            { MessageBox.Show("Выберите материал и укажите количество!"); return; }

            try
            {
                int matId = (int)CmbIncomeMaterial.SelectedValue;
                decimal qty = decimal.Parse(TxtIncomeQty.Text);
                string supplier = TxtIncomeSupplier.Text.Trim();
                string doc = TxtIncomeDoc.Text.Trim();
                string comment = TxtIncomeComment.Text.Trim();

                using (SqlConnection conn = new SqlConnection(connStr))
                {
                    conn.Open();
                    using (SqlTransaction trans = conn.BeginTransaction())
                    {
                        try
                        {
                            SqlCommand cmd1 = new SqlCommand(
                                "UPDATE Materials SET CurrentStock+=@q, LastUpdated=GETDATE(), Supplier=ISNULL(NULLIF(@s,''),Supplier) WHERE MaterialID=@id", conn, trans);
                            cmd1.Parameters.AddWithValue("@q", qty);
                            cmd1.Parameters.AddWithValue("@s", supplier);
                            cmd1.Parameters.AddWithValue("@id", matId);
                            cmd1.ExecuteNonQuery();

                            SqlCommand cmd2 = new SqlCommand(
                                "INSERT INTO StockMovements (MaterialID,MovementType,Quantity,DocumentNumber,UserName,Comment) VALUES (@id,'Приход',@q,NULLIF(@d,''),@u,NULLIF(@c,''))", conn, trans);
                            cmd2.Parameters.AddWithValue("@id", matId);
                            cmd2.Parameters.AddWithValue("@q", qty);
                            cmd2.Parameters.AddWithValue("@d", doc);
                            cmd2.Parameters.AddWithValue("@u", currentUser);
                            cmd2.Parameters.AddWithValue("@c", comment);
                            cmd2.ExecuteNonQuery();

                            trans.Commit();
                            MessageBox.Show("Приход оформлен!", "Успех");
                            TxtIncomeQty.Text = ""; TxtIncomeDoc.Text = ""; TxtIncomeComment.Text = "";
                            LoadDashboard(); LoadIncomeHistory();
                        }
                        catch { trans.Rollback(); throw; }
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }

        private void LoadIncomeHistory()
        {
            string query = @"SELECT sm.MovementID AS 'ID', m.Name AS 'Материал', sm.Quantity AS 'Кол-во', 
                            sm.DocumentNumber AS 'Документ', sm.UserName AS 'Принял', 
                            sm.MovementDate AS 'Дата', sm.Comment AS 'Комментарий'
                            FROM StockMovements sm JOIN Materials m ON sm.MaterialID=m.MaterialID 
                            WHERE sm.MovementType='Приход' ORDER BY sm.MovementDate DESC";
            DgIncomeHistory.ItemsSource = ExecuteQuery(query).DefaultView;
        }

        // ========== ОТПУСК ==========
        private void BtnProcessOutcome_Click(object sender, RoutedEventArgs e)
        {
            if (CmbOutcomeMaterial.SelectedValue == null || string.IsNullOrEmpty(TxtOutcomeQty.Text))
            { MessageBox.Show("Выберите материал и укажите количество!"); return; }

            try
            {
                int matId = (int)CmbOutcomeMaterial.SelectedValue;
                decimal qty = decimal.Parse(TxtOutcomeQty.Text);
                string order = TxtOutcomeOrder.Text.Trim();
                string comment = TxtOutcomeComment.Text.Trim();

                using (SqlConnection conn = new SqlConnection(connStr))
                {
                    conn.Open();
                    decimal stock = (decimal)new SqlCommand("SELECT CurrentStock FROM Materials WHERE MaterialID=@id", conn)
                    { Parameters = { new SqlParameter("@id", matId) } }.ExecuteScalar();

                    if (stock < qty) { MessageBox.Show("Недостаточно материала на складе!"); return; }

                    using (SqlTransaction trans = conn.BeginTransaction())
                    {
                        try
                        {
                            new SqlCommand("UPDATE Materials SET CurrentStock-=@q WHERE MaterialID=@id", conn, trans)
                            { Parameters = { new SqlParameter("@q", qty), new SqlParameter("@id", matId) } }.ExecuteNonQuery();

                            new SqlCommand("INSERT INTO StockMovements (MaterialID,MovementType,Quantity,WorkOrder,UserName,Comment) VALUES (@id,'Расход',@q,NULLIF(@o,''),@u,NULLIF(@c,''))", conn, trans)
                            {
                                Parameters = {
                                    new SqlParameter("@id", matId), new SqlParameter("@q", qty),
                                    new SqlParameter("@o", order), new SqlParameter("@u", currentUser),
                                    new SqlParameter("@c", comment)
                                }
                            }.ExecuteNonQuery();

                            trans.Commit();
                            MessageBox.Show("Отпуск оформлен!", "Успех");
                            TxtOutcomeQty.Text = ""; TxtOutcomeOrder.Text = ""; TxtOutcomeComment.Text = "";
                            LoadDashboard(); LoadOutcomeHistory();
                        }
                        catch { trans.Rollback(); throw; }
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }

        private void LoadOutcomeHistory()
        {
            string query = @"SELECT sm.MovementID AS 'ID', m.Name AS 'Материал', sm.Quantity AS 'Кол-во', 
                            sm.WorkOrder AS 'Наряд-заказ', sm.UserName AS 'Выдал', 
                            sm.MovementDate AS 'Дата', sm.Comment AS 'Комментарий'
                            FROM StockMovements sm JOIN Materials m ON sm.MaterialID=m.MaterialID 
                            WHERE sm.MovementType='Расход' ORDER BY sm.MovementDate DESC";
            DgOutcomeHistory.ItemsSource = ExecuteQuery(query).DefaultView;
        }

        // ========== ОТЧЕТЫ ==========
        private void BtnReportTurnover_Click(object sender, RoutedEventArgs e)
        {
            string query = @"SELECT m.Name AS 'Материал', 
                            ISNULL(SUM(CASE WHEN sm.MovementType='Приход' THEN sm.Quantity END),0) AS 'Приход',
                            ISNULL(SUM(CASE WHEN sm.MovementType='Расход' THEN sm.Quantity END),0) AS 'Расход',
                            m.CurrentStock AS 'Остаток'
                            FROM Materials m LEFT JOIN StockMovements sm ON m.MaterialID=sm.MaterialID
                            GROUP BY m.Name, m.CurrentStock ORDER BY m.Name";
            DgReports.ItemsSource = ExecuteQuery(query).DefaultView;
            TxtExportStatus.Text = "Сформирован: Оборотная ведомость";
        }

        private void BtnReportStock_Click(object sender, RoutedEventArgs e)
        {
            LoadDashboard();
            DgReports.ItemsSource = materialsData?.DefaultView;
            TxtExportStatus.Text = "Сформирован: Остатки на складе";
        }

        private void BtnReportByOrders_Click(object sender, RoutedEventArgs e)
        {
            string query = @"SELECT WorkOrder AS 'Наряд-заказ', m.Name AS 'Материал', 
                            SUM(sm.Quantity) AS 'Расход', CONVERT(NVARCHAR,sm.MovementDate,104) AS 'Дата'
                            FROM StockMovements sm JOIN Materials m ON sm.MaterialID=m.MaterialID
                            WHERE sm.MovementType='Расход' AND sm.WorkOrder IS NOT NULL
                            GROUP BY WorkOrder, m.Name, sm.MovementDate ORDER BY sm.MovementDate DESC";
            DgReports.ItemsSource = ExecuteQuery(query).DefaultView;
            TxtExportStatus.Text = "Сформирован: Расход по плавкам";
        }

        private void BtnReportDeficit_Click(object sender, RoutedEventArgs e)
        {
            string query = @"SELECT Name AS 'Материал', CurrentStock AS 'Остаток', MinStock AS 'Мин.запас', 
                            (MinStock-CurrentStock) AS 'Нехватка', 
                            CAST(ROUND(CurrentStock*100.0/NULLIF(MinStock,0),1) AS NVARCHAR(10))+'%' AS 'Обеспеченность'
                            FROM Materials WHERE CurrentStock < MinStock ORDER BY (MinStock-CurrentStock) DESC";
            DgReports.ItemsSource = ExecuteQuery(query).DefaultView;
            TxtExportStatus.Text = "Сформирован: Дефицитные позиции";
        }

        // ========== ЭКСПОРТ ==========
        private void BtnExportDashboard_Click(object sender, RoutedEventArgs e) => ExportToExcel(DgMaterials, "Остатки_на_складе");
        private void BtnExportCSV_Click(object sender, RoutedEventArgs e) => ExportToExcel(DgReports, "Отчет");
        private void BtnExportXLS_Click(object sender, RoutedEventArgs e) => ExportToExcelXLS(DgReports, "Отчет");

        private void ExportToExcel(DataGrid dataGrid, string reportName)
        {
            if (dataGrid.ItemsSource == null || dataGrid.Items.Count == 0)
            { MessageBox.Show("Нет данных для экспорта!"); return; }

            try
            {
                var saveDialog = new Microsoft.Win32.SaveFileDialog
                {
                    FileName = $"{reportName}_{DateTime.Now:yyyy-MM-dd_HH-mm}",
                    DefaultExt = ".csv",
                    Filter = "CSV файлы (*.csv)|*.csv|Все файлы (*.*)|*.*"
                };

                if (saveDialog.ShowDialog() == true)
                {
                    using (System.IO.StreamWriter sw = new System.IO.StreamWriter(saveDialog.FileName, false, System.Text.Encoding.UTF8))
                    {
                        string headers = string.Join("\t", dataGrid.Columns.Select(c => $"\"{c.Header}\""));
                        sw.WriteLine(headers);

                        foreach (var item in dataGrid.Items)
                        {
                            if (item is DataRowView row)
                            {
                                string line = string.Join("\t", row.Row.ItemArray.Select(v => $"\"{v?.ToString()?.Replace("\"", "\"\"") ?? ""}\""));
                                sw.WriteLine(line);
                            }
                        }
                    }
                    TxtExportStatus.Text = $"Экспортировано: {DateTime.Now:HH:mm:ss}";
                    if (MessageBox.Show($"Файл сохранён:\n{saveDialog.FileName}\n\nОткрыть?", "Экспорт", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                        System.Diagnostics.Process.Start(saveDialog.FileName);
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка экспорта: " + ex.Message); }
        }

        private void ExportToExcelXLS(DataGrid dataGrid, string reportName)
        {
            if (dataGrid.ItemsSource == null || dataGrid.Items.Count == 0)
            { MessageBox.Show("Нет данных для экспорта!"); return; }

            try
            {
                var saveDialog = new Microsoft.Win32.SaveFileDialog
                {
                    FileName = $"{reportName}_{DateTime.Now:yyyy-MM-dd_HH-mm}",
                    DefaultExt = ".xls",
                    Filter = "Excel файлы (*.xls)|*.xls|Все файлы (*.*)|*.*"
                };

                if (saveDialog.ShowDialog() == true)
                {
                    using (System.IO.StreamWriter sw = new System.IO.StreamWriter(saveDialog.FileName, false, System.Text.Encoding.UTF8))
                    {
                        sw.WriteLine("<html xmlns:o=\"urn:schemas-microsoft-com:office:office\" xmlns:x=\"urn:schemas-microsoft-com:office:excel\" xmlns=\"http://www.w3.org/TR/REC-html40\">");
                        sw.WriteLine("<head><meta charset=\"UTF-8\"><!--[if gte mso 9]><xml><x:ExcelWorkbook><x:ExcelWorksheets><x:ExcelWorksheet><x:Name>Отчет</x:Name><x:WorksheetOptions><x:DisplayGridlines/></x:WorksheetOptions></x:ExcelWorksheet></x:ExcelWorksheets></x:ExcelWorkbook></xml><![endif]--></head>");
                        sw.WriteLine("<body><table border=\"1\">");

                        sw.WriteLine("<tr style=\"background-color:#6C5CE7;color:white;font-weight:bold;\">");
                        foreach (DataGridColumn col in dataGrid.Columns)
                            if (col.Header != null) sw.WriteLine($"<td>{col.Header}</td>");
                        sw.WriteLine("</tr>");

                        foreach (var item in dataGrid.Items)
                        {
                            if (item is DataRowView row)
                            {
                                sw.WriteLine("<tr>");
                                foreach (var val in row.Row.ItemArray)
                                    sw.WriteLine($"<td>{val}</td>");
                                sw.WriteLine("</tr>");
                            }
                        }
                        sw.WriteLine("</table></body></html>");
                    }
                    TxtExportStatus.Text = $"Excel: {DateTime.Now:HH:mm:ss}";
                    if (MessageBox.Show($"Файл сохранён:\n{saveDialog.FileName}\n\nОткрыть?", "Экспорт", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                        System.Diagnostics.Process.Start(saveDialog.FileName);
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка экспорта: " + ex.Message); }
        }

        // ========== ИНВЕНТАРИЗАЦИЯ ==========
        private void BtnProcessInventory_Click(object sender, RoutedEventArgs e)
        {
            if (CmbInventoryMaterial.SelectedValue == null || string.IsNullOrEmpty(TxtInventoryActual.Text))
            { MessageBox.Show("Выберите материал и укажите количество!"); return; }

            try
            {
                int matId = (int)CmbInventoryMaterial.SelectedValue;
                decimal actual = decimal.Parse(TxtInventoryActual.Text);

                using (SqlConnection conn = new SqlConnection(connStr))
                {
                    conn.Open();
                    var cmd = new SqlCommand("SELECT CurrentStock, Name FROM Materials WHERE MaterialID=@id", conn);
                    cmd.Parameters.AddWithValue("@id", matId);
                    var r = cmd.ExecuteReader();
                    if (r.Read())
                    {
                        decimal book = r.GetDecimal(0); string name = r.GetString(1); r.Close();
                        decimal diff = actual - book;

                        new SqlCommand("INSERT INTO InventoryLog (MaterialID,BookStock,ActualStock,Difference,UserName,Comment) VALUES (@id,@b,@a,@d,@u,@c)", conn)
                        {
                            Parameters = {
                                new SqlParameter("@id",matId), new SqlParameter("@b",book),
                                new SqlParameter("@a",actual), new SqlParameter("@d",diff),
                                new SqlParameter("@u",currentUser),
                                new SqlParameter("@c",diff==0?"Соответствует":(diff>0?"Излишек":"Недостача"))
                            }
                        }.ExecuteNonQuery();

                        new SqlCommand("UPDATE Materials SET CurrentStock=@a WHERE MaterialID=@id", conn)
                        { Parameters = { new SqlParameter("@a", actual), new SqlParameter("@id", matId) } }.ExecuteNonQuery();

                        MessageBox.Show($"«{name}»\nУчетный: {book}\nФактический: {actual}\nОтклонение: {diff}", "Инвентаризация");
                        TxtInventoryActual.Text = ""; LoadDashboard(); LoadInventoryLog();
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }

        private void LoadInventoryLog()
        {
            string query = @"SELECT il.LogID AS 'ID', m.Name AS 'Материал', il.BookStock AS 'Учетный', 
                            il.ActualStock AS 'Факт', il.Difference AS 'Отклонение', 
                            il.UserName AS 'Проверил', il.CheckDate AS 'Дата', il.Comment AS 'Результат'
                            FROM InventoryLog il JOIN Materials m ON il.MaterialID=m.MaterialID ORDER BY il.CheckDate DESC";
            DgInventoryLog.ItemsSource = ExecuteQuery(query).DefaultView;
        }

        // ========== ПОЛЬЗОВАТЕЛИ ==========
        private void LoadUsers()
        {
            DgUsers.ItemsSource = ExecuteQuery("SELECT UserID AS 'ID', FullName AS 'ФИО', Login AS 'Логин', Role AS 'Роль' FROM Users ORDER BY UserID").DefaultView;
        }

        private void BtnAddUser_Click(object sender, RoutedEventArgs e)
        {
            string name = TxtUserFullName.Text.Trim(), login = TxtUserLogin.Text.Trim(), pass = TxtUserPassword.Text.Trim();
            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(login) || string.IsNullOrEmpty(pass))
            { MessageBox.Show("Заполните все поля!"); return; }

            try
            {
                using (SqlConnection conn = new SqlConnection(connStr))
                {
                    conn.Open();
                    new SqlCommand("INSERT INTO Users (FullName,Login,PasswordHash,Role) VALUES (@n,@l,@p,N'Кладовщик')", conn)
                    { Parameters = { new SqlParameter("@n", name), new SqlParameter("@l", login), new SqlParameter("@p", pass) } }.ExecuteNonQuery();
                }
                MessageBox.Show("Пользователь добавлен!");
                TxtUserFullName.Text = ""; TxtUserLogin.Text = ""; TxtUserPassword.Text = ""; LoadUsers();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }

        private void DgUsers_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (DgUsers.SelectedItem is DataRowView row && MessageBox.Show($"Удалить «{row["ФИО"]}»?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                using (SqlConnection conn = new SqlConnection(connStr))
                {
                    conn.Open();
                    new SqlCommand("DELETE FROM Users WHERE UserID=@id", conn) { Parameters = { new SqlParameter("@id", row["ID"]) } }.ExecuteNonQuery();
                }
                LoadUsers();
            }
        }

        // ========== РЕДАКТИРОВАНИЕ МАТЕРИАЛОВ ==========
        private void LoadEditMaterials()
        {
            DgEditMaterials.ItemsSource = ExecuteQuery("SELECT MaterialID AS 'ID', Name AS 'Наименование', AlloyMark AS 'Марка', Unit AS 'Ед.', CurrentStock AS 'Остаток', MinStock AS 'Мин.запас', Price AS 'Цена', StorageLocation AS 'Расположение' FROM Materials ORDER BY Name").DefaultView;
        }

        private void DgEditMaterials_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Delete && DgEditMaterials.SelectedItem is DataRowView row && MessageBox.Show($"Удалить «{row["Наименование"]}»?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                using (SqlConnection conn = new SqlConnection(connStr))
                {
                    conn.Open();
                    new SqlCommand("DELETE FROM Materials WHERE MaterialID=@id", conn) { Parameters = { new SqlParameter("@id", row["ID"]) } }.ExecuteNonQuery();
                }
                LoadEditMaterials(); LoadDashboard(); LoadMaterialsCombo();
            }
        }

        private void BtnAddMaterial_Click(object sender, RoutedEventArgs e)
        {
            var win = new Window { Title = "Добавить материал", Width = 400, Height = 200, WindowStartupLocation = WindowStartupLocation.CenterScreen, ResizeMode = ResizeMode.NoResize, WindowStyle = WindowStyle.ToolWindow, Background = Brushes.White };
            var grid = new Grid { Margin = new Thickness(20) };
            grid.RowDefinitions.Add(new RowDefinition());
            grid.RowDefinitions.Add(new RowDefinition());
            grid.RowDefinitions.Add(new RowDefinition());

            var lbl = new TextBlock { Text = "Наименование:", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 10) }; Grid.SetRow(lbl, 0);
            var tb = new TextBox { Height = 35, Margin = new Thickness(0, 0, 0, 15) }; Grid.SetRow(tb, 1);
            var sp = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right }; Grid.SetRow(sp, 2);

            var btnOk = new Button { Content = "Добавить", Width = 100, Height = 35, Background = new SolidColorBrush(Color.FromRgb(108, 92, 231)), Foreground = Brushes.White, BorderThickness = new Thickness(0), FontWeight = FontWeights.SemiBold, Cursor = Cursors.Hand };
            var btnCancel = new Button { Content = "Отмена", Width = 80, Height = 35, Margin = new Thickness(10, 0, 0, 0), Background = Brushes.LightGray, BorderThickness = new Thickness(0), Cursor = Cursors.Hand };

            btnOk.Click += (s, ev) => {
                string n = tb.Text.Trim();
                if (!string.IsNullOrEmpty(n))
                {
                    using (SqlConnection conn = new SqlConnection(connStr))
                    { conn.Open(); new SqlCommand("INSERT INTO Materials (Name,Unit,CurrentStock,MinStock) VALUES (@n,N'кг',0,0)", conn) { Parameters = { new SqlParameter("@n", n) } }.ExecuteNonQuery(); }
                    LoadDashboard(); LoadMaterialsCombo(); MessageBox.Show($"«{n}» добавлен!");
                }
                win.Close();
            };
            btnCancel.Click += (s, ev) => win.Close();
            sp.Children.Add(btnOk); sp.Children.Add(btnCancel);
            grid.Children.Add(lbl); grid.Children.Add(tb); grid.Children.Add(sp);
            win.Content = grid;
            win.Loaded += (s, ev) => tb.Focus();
            win.ShowDialog();
        }

        // ========== ОБЩИЕ ==========
        private void BtnRefresh_Click(object sender, RoutedEventArgs e) { LoadDashboard(); TxtSearch.Text = ""; }

        private void BtnExit_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Выйти из системы?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                MainGrid.Visibility = Visibility.Collapsed;
                LoginGrid.Visibility = Visibility.Visible;
                TxtLogin.Text = ""; TxtPassword.Password = ""; TxtError.Text = ""; TxtLogin.Focus();
                HideAllPanels(); PanelDashboard.Visibility = Visibility.Visible;
            }
        }

        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (materialsData == null) return;
            string s = TxtSearch.Text.Trim().ToLower();
            materialsData.DefaultView.RowFilter = string.IsNullOrEmpty(s) ? "" : $"Наименование LIKE '%{s}%'";
        }
    }
}