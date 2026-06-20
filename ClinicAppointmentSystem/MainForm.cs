using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ClinicAppointmentSystem
{
    public sealed class MainForm : Form
    {
        private readonly ClinicRepository repository = new ClinicRepository();
        private readonly ComboBox doctorComboBox = new ComboBox();
        private readonly DateTimePicker datePicker = new DateTimePicker();
        private readonly DataGridView appointmentsGrid = new DataGridView();
        private readonly DataGridView doctorsGrid = new DataGridView();
        private readonly Panel sideMenuPanel = new Panel();
        private readonly FlowLayoutPanel clinicLightsPanel = new FlowLayoutPanel();
        private readonly Label progressLabel = new Label();
        private readonly Label lightSummaryLabel = new Label();
        private readonly Label nextNumberLabel = new Label();
        private readonly Label fileInfoLabel = new Label();
        private readonly TextBox patientNameTextBox = new TextBox();
        private readonly Button reserveButton = new Button();
        private readonly Button markSeenButton = new Button();
        private readonly Button markWaitingButton = new Button();
        private readonly Button cancelButton = new Button();
        private readonly Button refreshButton = new Button();
        private readonly ToolTip toolTip = new ToolTip();
        private readonly List<Doctor> doctors;
        private bool sideMenuExpanded = true;
        private bool isLoadingSelection;
        private DateTime loadedDate;
        private string loadedDoctorId;
        private Panel headerPanel;
        private Label titleLabel;
        private Label subtitleLabel;
        private Button adminModeBtn;
        private bool isAdminMode = false;
        private readonly Panel adminDoctorActionsPanel = new Panel();
        private readonly ComboBox deptFilterComboBox = new ComboBox();
        private readonly TableLayoutPanel calendarTable = new TableLayoutPanel();

        public MainForm()
        {
            doctors = repository.LoadDoctors();
            Text = "門診預約掛號系統 Clinic Appointment System";
            ClientSize = new Size(1280, 720);
            MinimumSize = new Size(1180, 680);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Microsoft JhengHei UI", 10F, FontStyle.Regular, GraphicsUnit.Point);

            BuildLayout();
            LoadDoctors();
            PopulateDeptFilter();
            RefreshAppointments();
            RefreshCalendar();
        }

        private void BuildLayout()
        {
            headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 92,
                BackColor = Color.FromArgb(35, 65, 88),
                Padding = new Padding(22, 14, 22, 10)
            };

            titleLabel = new Label
            {
                AutoSize = false,
                Dock = DockStyle.Top,
                Height = 34,
                ForeColor = Color.White,
                Font = new Font(Font.FontFamily, 17F, FontStyle.Bold),
                Text = "門診預約掛號系統"
            };
            titleLabel.DoubleClick += (s, e) => ToggleAdminModeWithPrompt();

            subtitleLabel = new Label
            {
                AutoSize = false,
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(219, 235, 244),
                Text = "讀取醫師班表與掛號紀錄，支援當日看診進度、接續號碼發放與狀態管理。"
            };

            adminModeBtn = new Button
            {
                Text = "🔑",
                Width = 40,
                Height = 40,
                Left = 910,
                Top = 26,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BackColor = Color.Transparent,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI Emoji", 12F, FontStyle.Regular)
            };
            adminModeBtn.FlatAppearance.BorderSize = 0;
            adminModeBtn.Click += (s, e) => ToggleAdminModeWithPrompt();
            toolTip.SetToolTip(adminModeBtn, "管理員登入");

            headerPanel.Controls.Add(adminModeBtn);
            headerPanel.Controls.Add(subtitleLabel);
            headerPanel.Controls.Add(titleLabel);

            TableLayoutPanel main = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                Padding = new Padding(16),
                BackColor = Color.FromArgb(243, 246, 248)
            };
            main.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 190));
            main.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 360));
            main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            Controls.Add(main);
            Controls.Add(headerPanel);

            BuildSideMenu();
            main.Controls.Add(sideMenuPanel, 0, 0);

            Panel left = CreatePanel();
            left.Dock = DockStyle.Fill;
            main.Controls.Add(left, 1, 0);

            Label filterTitle = CreateSectionTitle("查詢條件");
            left.Controls.Add(filterTitle);

            Label doctorLabel = CreateFieldLabel("醫生");
            doctorLabel.Top = 52;
            left.Controls.Add(doctorLabel);

            doctorComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
            doctorComboBox.Left = 18;
            doctorComboBox.Top = 82;
            doctorComboBox.Width = 290;
            doctorComboBox.SelectedIndexChanged += SelectionChanged_SaveThenRefresh;
            left.Controls.Add(doctorComboBox);
            toolTip.SetToolTip(doctorComboBox, "篩選指定醫生的看診紀錄與班表");

            Label dateLabel = CreateFieldLabel("日期");
            dateLabel.Top = 122;
            left.Controls.Add(dateLabel);

            datePicker.Left = 18;
            datePicker.Top = 152;
            datePicker.Width = 290;
            datePicker.Format = DateTimePickerFormat.Custom;
            datePicker.CustomFormat = "yyyy-MM-dd";
            datePicker.ValueChanged += SelectionChanged_SaveThenRefresh;
            left.Controls.Add(datePicker);
            toolTip.SetToolTip(datePicker, "篩選指定日期的看診紀錄");

            refreshButton.Text = "重新整理";
            refreshButton.Left = 18;
            refreshButton.Top = 197;
            refreshButton.Width = 290;
            refreshButton.Height = 36;
            refreshButton.BackColor = Color.FromArgb(65, 120, 158);
            refreshButton.ForeColor = Color.White;
            refreshButton.FlatStyle = FlatStyle.Flat;
            refreshButton.FlatAppearance.BorderSize = 0;
            refreshButton.Click += delegate { RefreshAppointments(); };
            left.Controls.Add(refreshButton);
            toolTip.SetToolTip(refreshButton, "重新整理看診進度與掛號紀錄");

            Label registerTitle = CreateSectionTitle("新增掛號");
            registerTitle.Top = 262;
            left.Controls.Add(registerTitle);

            Label patientLabel = CreateFieldLabel("病患姓名");
            patientLabel.Top = 305;
            left.Controls.Add(patientLabel);

            patientNameTextBox.Left = 18;
            patientNameTextBox.Top = 335;
            patientNameTextBox.Width = 290;
            patientNameTextBox.Height = 28;
            left.Controls.Add(patientNameTextBox);
            toolTip.SetToolTip(patientNameTextBox, "請在此輸入欲新增掛號的病患姓名");

            reserveButton.Text = "發放下一號並掛號";
            reserveButton.Left = 18;
            reserveButton.Top = 378;
            reserveButton.Width = 290;
            reserveButton.Height = 40;
            reserveButton.BackColor = Color.FromArgb(48, 138, 103);
            reserveButton.ForeColor = Color.White;
            reserveButton.FlatStyle = FlatStyle.Flat;
            reserveButton.FlatAppearance.BorderSize = 0;
            reserveButton.Click += ReserveButton_Click;
            left.Controls.Add(reserveButton);
            toolTip.SetToolTip(reserveButton, "依輸入的病患姓名發放下一號並新增掛號");

            nextNumberLabel.Left = 18;
            nextNumberLabel.Top = 435;
            nextNumberLabel.Width = 290;
            nextNumberLabel.Height = 56;
            nextNumberLabel.ForeColor = Color.FromArgb(36, 72, 96);
            nextNumberLabel.Font = new Font(Font.FontFamily, 13F, FontStyle.Bold);
            left.Controls.Add(nextNumberLabel);

            Button selectFolderBtn = new Button
            {
                Text = "📂 選擇資料庫資料夾...",
                Left = 18,
                Top = 505,
                Width = 290,
                Height = 36,
                BackColor = Color.FromArgb(240, 240, 240),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Microsoft JhengHei UI", 9.5F, FontStyle.Regular)
            };
            selectFolderBtn.FlatAppearance.BorderColor = Color.FromArgb(200, 200, 200);
            selectFolderBtn.Click += SelectFolderBtn_Click;
            left.Controls.Add(selectFolderBtn);
            toolTip.SetToolTip(selectFolderBtn, "選擇包含 doctors.csv 與 appointments.txt 的資料資料夾");

            fileInfoLabel.Left = 18;
            fileInfoLabel.Top = 550;
            fileInfoLabel.Width = 290;
            fileInfoLabel.MaximumSize = new Size(290, 0);
            fileInfoLabel.AutoSize = true;
            fileInfoLabel.ForeColor = Color.FromArgb(85, 92, 99);
            fileInfoLabel.Text = string.Format("資料夾：\r\n{0}\r\n\r\n檔案：\r\n- doctors.csv\r\n- appointments.txt", CompactPath(repository.DataDirectory, 30));
            toolTip.SetToolTip(fileInfoLabel, repository.DataDirectory);
            left.Controls.Add(fileInfoLabel);

            TabControl tabs = new TabControl
            {
                Dock = DockStyle.Fill
            };

            TabPage progressPage = new TabPage("當日看診進度");
            progressPage.BackColor = Color.White;
            progressPage.Padding = new Padding(14);
            tabs.TabPages.Add(progressPage);

            TableLayoutPanel progressLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(0),
                Margin = new Padding(0)
            };
            progressLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 104));
            progressLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            progressLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
            progressPage.Controls.Add(progressLayout);

            progressLabel.Dock = DockStyle.Fill;
            progressLabel.AutoEllipsis = false;
            progressLabel.Padding = new Padding(0, 6, 0, 10);
            progressLabel.Margin = new Padding(0);
            progressLabel.Font = new Font(Font.FontFamily, 14F, FontStyle.Bold);
            progressLabel.ForeColor = Color.FromArgb(35, 65, 88);
            progressLabel.TextAlign = ContentAlignment.MiddleLeft;
            progressLayout.Controls.Add(progressLabel, 0, 0);

            FlowLayoutPanel actionBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(0, 12, 0, 0),
                WrapContents = false
            };
            progressLayout.Controls.Add(actionBar, 0, 2);

            markSeenButton.Text = "選取改為已診";
            markSeenButton.Width = 125;
            markSeenButton.Height = 36;
            markSeenButton.Click += delegate { UpdateSelectedStatus("已診"); };
            actionBar.Controls.Add(markSeenButton);
            toolTip.SetToolTip(markSeenButton, "將選取的掛號紀錄狀態變更為「已診」");

            markWaitingButton.Text = "選取改為未診";
            markWaitingButton.Width = 125;
            markWaitingButton.Height = 36;
            markWaitingButton.Click += delegate { UpdateSelectedStatus("未診"); };
            actionBar.Controls.Add(markWaitingButton);
            toolTip.SetToolTip(markWaitingButton, "將選取的掛號紀錄狀態變更為「未診」");

            cancelButton.Text = "取消掛號";
            cancelButton.Width = 100;
            cancelButton.Height = 36;
            cancelButton.BackColor = Color.FromArgb(180, 74, 74);
            cancelButton.ForeColor = Color.White;
            cancelButton.FlatStyle = FlatStyle.Flat;
            cancelButton.FlatAppearance.BorderSize = 0;
            cancelButton.Click += CancelButton_Click;
            actionBar.Controls.Add(cancelButton);
            toolTip.SetToolTip(cancelButton, "取消所選取的掛號紀錄");

            ConfigureGrid(appointmentsGrid);
            appointmentsGrid.Dock = DockStyle.Fill;
            appointmentsGrid.Margin = new Padding(0);
            appointmentsGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            progressLayout.Controls.Add(appointmentsGrid, 0, 1);

            TabPage doctorsPage = new TabPage("醫師班表");
            doctorsPage.BackColor = Color.White;
            doctorsPage.Padding = new Padding(14);
            tabs.TabPages.Add(doctorsPage);

            ConfigureGrid(doctorsGrid);
            doctorsGrid.Dock = DockStyle.Fill;

            adminDoctorActionsPanel.Dock = DockStyle.Bottom;
            adminDoctorActionsPanel.Height = 50;
            adminDoctorActionsPanel.Visible = false;
            adminDoctorActionsPanel.Padding = new Padding(0, 10, 0, 0);
            adminDoctorActionsPanel.BackColor = Color.White;

            Button addDoctorBtn = new Button
            {
                Text = "新增醫師班表",
                Width = 130,
                Height = 36,
                BackColor = Color.FromArgb(48, 138, 103),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Margin = new Padding(0, 0, 10, 0)
            };
            addDoctorBtn.FlatAppearance.BorderSize = 0;
            addDoctorBtn.Click += AddDoctorBtn_Click;

            Button editDoctorBtn = new Button
            {
                Text = "修改選取醫師",
                Width = 130,
                Height = 36,
                BackColor = Color.FromArgb(65, 120, 158),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Margin = new Padding(0, 0, 10, 0)
            };
            editDoctorBtn.FlatAppearance.BorderSize = 0;
            editDoctorBtn.Click += EditDoctorBtn_Click;

            Button deleteDoctorBtn = new Button
            {
                Text = "刪除選取醫師",
                Width = 130,
                Height = 36,
                BackColor = Color.FromArgb(180, 74, 74),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Margin = new Padding(0, 0, 10, 0)
            };
            deleteDoctorBtn.FlatAppearance.BorderSize = 0;
            deleteDoctorBtn.Click += DeleteDoctorBtn_Click;

            FlowLayoutPanel doctorBtnFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            doctorBtnFlow.Controls.Add(addDoctorBtn);
            doctorBtnFlow.Controls.Add(editDoctorBtn);
            doctorBtnFlow.Controls.Add(deleteDoctorBtn);

            adminDoctorActionsPanel.Controls.Add(doctorBtnFlow);

            doctorsPage.Controls.Add(adminDoctorActionsPanel);
            doctorsPage.Controls.Add(doctorsGrid);

            TabPage calendarPage = new TabPage("看診行事曆");
            calendarPage.BackColor = Color.White;
            calendarPage.Padding = new Padding(14);
            calendarPage.AutoScroll = true;
            tabs.TabPages.Add(calendarPage);

            Panel calendarFilterPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 45
            };

            Label deptFilterLabel = new Label
            {
                Text = "科別篩選：",
                Left = 0,
                Top = 8,
                Width = 80,
                Height = 24,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Microsoft JhengHei UI", 10F, FontStyle.Bold)
            };

            deptFilterComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
            deptFilterComboBox.Left = 85;
            deptFilterComboBox.Top = 8;
            deptFilterComboBox.Width = 180;

            calendarFilterPanel.Controls.Add(deptFilterLabel);
            calendarFilterPanel.Controls.Add(deptFilterComboBox);
            calendarPage.Controls.Add(calendarFilterPanel);

            calendarTable.Dock = DockStyle.Top;
            calendarTable.CellBorderStyle = TableLayoutPanelCellBorderStyle.Single;
            calendarTable.AutoSize = true;
            calendarTable.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            calendarPage.Controls.Add(calendarTable);
            calendarTable.BringToFront();

            main.Controls.Add(tabs, 2, 0);
        }

        private void BuildSideMenu()
        {
            sideMenuPanel.Dock = DockStyle.Fill;
            sideMenuPanel.BackColor = Color.FromArgb(31, 48, 62);
            sideMenuPanel.Padding = new Padding(10);

            TableLayoutPanel sideLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = Color.FromArgb(31, 48, 62),
                Padding = new Padding(0),
                Margin = new Padding(0)
            };
            sideLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
            sideLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            sideMenuPanel.Controls.Add(sideLayout);

            lightSummaryLabel.Dock = DockStyle.Fill;
            lightSummaryLabel.Margin = new Padding(0);
            lightSummaryLabel.Padding = new Padding(0, 12, 0, 4);
            lightSummaryLabel.ForeColor = Color.White;
            lightSummaryLabel.Font = new Font(Font.FontFamily, 11F, FontStyle.Bold);
            lightSummaryLabel.Text = "診別燈號";
            sideLayout.Controls.Add(lightSummaryLabel, 0, 0);
            toolTip.SetToolTip(lightSummaryLabel, "今日所有科別的看診與候診人數總計");

            clinicLightsPanel.Dock = DockStyle.Fill;
            clinicLightsPanel.Margin = new Padding(0);
            clinicLightsPanel.FlowDirection = FlowDirection.TopDown;
            clinicLightsPanel.WrapContents = false;
            clinicLightsPanel.AutoScroll = true;
            sideLayout.Controls.Add(clinicLightsPanel, 0, 1);
        }

        private void LoadDoctors()
        {
            isLoadingSelection = true;
            doctorComboBox.DataSource = doctors;
            doctorComboBox.DisplayMember = "DisplayName";
            doctorComboBox.ValueMember = "Id";
            isLoadingSelection = false;

            doctorsGrid.AutoGenerateColumns = false;
            doctorsGrid.Columns.Clear();
            doctorsGrid.Columns.Add(CreateTextColumn("Id", "醫生編號", 95));
            doctorsGrid.Columns.Add(CreateTextColumn("Name", "醫生姓名", 120));
            doctorsGrid.Columns.Add(CreateTextColumn("Department", "科別", 110));
            doctorsGrid.Columns.Add(CreateTextColumn("ClinicTime", "看診星期與午別", 160));
            doctorsGrid.Columns.Add(CreateTextColumn("Location", "看診地點", 110));
            doctorsGrid.DataSource = doctors;
        }

        private void RefreshAppointments()
        {
            Doctor doctor = SelectedDoctor;
            if (doctor == null)
            {
                return;
            }

            List<Appointment> appointments = repository.GetDoctorAppointments(datePicker.Value.Date, doctor.Id);
            int completed = appointments.Count(item => item.Status == "已診");
            Appointment current = appointments.FirstOrDefault(item => item.Status != "已診");
            bool isFuture = datePicker.Value.Date > DateTime.Today;

            string currentText;
            if (isFuture)
            {
                currentText = appointments.Count == 0 ? "尚無預約" : "尚未開始看診";
            }
            else
            {
                currentText = current == null
                    ? (appointments.Count == 0 ? "尚無掛號" : "全部看診完成")
                    : string.Format("目前進行到 {0} 號", current.Number);
            }

            if (isFuture)
            {
                progressLabel.Text = string.Format("{0}  {1}\r\n{2}\r\n預約共 {3} 人",
                    datePicker.Value.ToString("yyyy-MM-dd"),
                    doctor.Name,
                    currentText,
                    appointments.Count);
            }
            else
            {
                progressLabel.Text = string.Format("{0}  {1}\r\n{2}\r\n已診 {3} / 共 {4} 人",
                    datePicker.Value.ToString("yyyy-MM-dd"),
                    doctor.Name,
                    currentText,
                    completed,
                    appointments.Count);
            }

            nextNumberLabel.Text = string.Format("下一個掛號號碼：{0} 號", appointments.Count == 0 ? 1 : appointments.Max(item => item.Number) + 1);
            fileInfoLabel.Text = string.Format("資料夾：\r\n{0}\r\n\r\n檔案：\r\n- doctors.csv\r\n- appointments.txt", CompactPath(repository.DataDirectory, 30));
            toolTip.SetToolTip(fileInfoLabel, repository.DataDirectory);

            appointmentsGrid.AutoGenerateColumns = false;
            appointmentsGrid.Columns.Clear();
            appointmentsGrid.Columns.Add(CreateTextColumn("DateText", "日期", 110));
            appointmentsGrid.Columns.Add(CreateTextColumn("DoctorId", "醫生編號", 95));
            appointmentsGrid.Columns.Add(CreateTextColumn("Number", "掛號號碼", 95));
            appointmentsGrid.Columns.Add(CreateTextColumn("MaskedPatientName", "病患姓名", 120));
            appointmentsGrid.Columns.Add(CreateTextColumn("Status", "看診狀態", 110));
            appointmentsGrid.DataSource = appointments;
            loadedDate = datePicker.Value.Date;
            loadedDoctorId = doctor.Id;
            RefreshClinicLights();
        }

        private void ReserveButton_Click(object sender, EventArgs e)
        {
            Doctor doctor = SelectedDoctor;
            string patientName = patientNameTextBox.Text.Trim();

            if (doctor == null)
            {
                MessageBox.Show("請先選擇醫生。", "提醒", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (string.IsNullOrWhiteSpace(patientName))
            {
                MessageBox.Show("請輸入病患姓名。", "提醒", MessageBoxButtons.OK, MessageBoxIcon.Information);
                patientNameTextBox.Focus();
                return;
            }

            Appointment appointment;
            try
            {
                appointment = repository.AddAppointment(datePicker.Value.Date, doctor.Id, patientName);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(ex.Message, "無法掛號", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            patientNameTextBox.Clear();
            RefreshAppointments();
            MessageBox.Show(string.Format("{0} 掛號成功，號碼為 {1} 號。", appointment.PatientName, appointment.Number),
                "掛號完成",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void UpdateSelectedStatus(string status)
        {
            if (appointmentsGrid.CurrentRow == null || appointmentsGrid.CurrentRow.DataBoundItem == null)
            {
                MessageBox.Show("請先選取一筆掛號紀錄。", "提醒", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Appointment appointment = (Appointment)appointmentsGrid.CurrentRow.DataBoundItem;
            repository.UpdateStatus(appointment.Date, appointment.DoctorId, appointment.Number, status);
            RefreshAppointments();
        }

        private void CancelButton_Click(object sender, EventArgs e)
        {
            if (appointmentsGrid.CurrentRow == null || appointmentsGrid.CurrentRow.DataBoundItem == null)
            {
                MessageBox.Show("請先選取一筆掛號紀錄。", "提醒", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Appointment appointment = (Appointment)appointmentsGrid.CurrentRow.DataBoundItem;
            DialogResult result = MessageBox.Show(
                string.Format("確定要取消 {0} 號 {1} 的掛號嗎？", appointment.Number, appointment.MaskedPatientName),
                "取消掛號",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result != DialogResult.Yes)
            {
                return;
            }

            repository.CancelAppointment(appointment.Date, appointment.DoctorId, appointment.Number);
            RefreshAppointments();
        }

        private void SelectionChanged_SaveThenRefresh(object sender, EventArgs e)
        {
            if (isLoadingSelection)
            {
                return;
            }

            SaveCurrentGrid();
            RefreshAppointments();
        }

        private void SaveCurrentGrid()
        {
            if (string.IsNullOrEmpty(loadedDoctorId) || appointmentsGrid.DataSource == null)
            {
                return;
            }

            List<Appointment> current = appointmentsGrid.DataSource as List<Appointment>;
            if (current == null)
            {
                return;
            }

            repository.SaveDoctorAppointments(loadedDate, loadedDoctorId, current);
        }

        private void RefreshClinicLights()
        {
            foreach (Control ctrl in clinicLightsPanel.Controls)
            {
                toolTip.SetToolTip(ctrl, null);
                foreach (Control child in ctrl.Controls)
                {
                    toolTip.SetToolTip(child, null);
                }
            }
            clinicLightsPanel.Controls.Clear();
            DateTime selectedDate = datePicker.Value.Date;
            bool isFuture = selectedDate > DateTime.Today;
            List<Appointment> all = repository.LoadAppointments();
            int totalWaiting = 0;
            int totalReservations = 0;

            foreach (Doctor doctor in doctors)
            {
                List<Appointment> items = all
                    .Where(item => item.Date.Date == selectedDate && item.DoctorId == doctor.Id)
                    .OrderBy(item => item.Number)
                    .ToList();

                int waiting = items.Count(item => item.Status != "已診");
                totalWaiting += waiting;
                totalReservations += items.Count;

                string statusText;
                if (isFuture)
                {
                    statusText = items.Count == 0 ? "無預約" : string.Format("預約 {0} 人", items.Count);
                }
                else
                {
                    statusText = waiting == 0
                        ? (items.Count == 0 ? "無掛號" : "完成")
                        : string.Format("候診 {0} 人", waiting);
                }

                Color lightColor;
                if (isFuture)
                {
                    lightColor = Color.FromArgb(70, 170, 95);
                }
                else
                {
                    lightColor = waiting == 0
                        ? Color.FromArgb(70, 170, 95)
                        : (waiting <= 3 ? Color.FromArgb(238, 176, 59) : Color.FromArgb(202, 80, 80));
                }

                clinicLightsPanel.Controls.Add(CreateLightItem(doctor, statusText, lightColor, items));
            }

            if (isFuture)
            {
                lightSummaryLabel.Text = string.Format("診別燈號\r\n{0:yyyy-MM-dd} 預約 {1} 人", selectedDate, totalReservations);
            }
            else
            {
                lightSummaryLabel.Text = string.Format("診別燈號\r\n{0:yyyy-MM-dd} 候診 {1} 人", selectedDate, totalWaiting);
            }
        }

        private Control CreateLightItem(Doctor doctor, string statusText, Color lightColor, List<Appointment> items)
        {
            Panel item = new Panel
            {
                Width = sideMenuExpanded ? 156 : 32,
                Height = sideMenuExpanded ? 78 : 32,
                Margin = sideMenuExpanded ? new Padding(7, 0, 7, 8) : new Padding(10, 0, 10, 10),
                BackColor = Color.Transparent
            };

            item.Paint += (s, pe) =>
            {
                pe.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (var brush = new SolidBrush(Color.FromArgb(42, 63, 78)))
                {
                    int radius = sideMenuExpanded ? 8 : 16;
                    float width = item.Width;
                    float height = item.Height;
                    using (var path = new System.Drawing.Drawing2D.GraphicsPath())
                    {
                        float r = radius * 2;
                        if (sideMenuExpanded)
                        {
                            path.AddArc(0, 0, r, r, 180, 90);
                            path.AddArc(width - r, 0, r, r, 270, 90);
                            path.AddArc(width - r, height - r, r, r, 0, 90);
                            path.AddArc(0, height - r, r, r, 90, 90);
                            path.CloseAllFigures();
                        }
                        else
                        {
                            path.AddEllipse(0, 0, width, height);
                        }
                        pe.Graphics.FillPath(brush, path);
                    }
                }
            };

            Label light = new Label
            {
                Left = sideMenuExpanded ? 10 : 6,
                Top = sideMenuExpanded ? 12 : 6,
                Width = 20,
                Height = 20,
                BackColor = Color.Transparent
            };

            light.Paint += (s, pe) =>
            {
                pe.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (var brush = new SolidBrush(lightColor))
                {
                    pe.Graphics.FillEllipse(brush, 0, 0, light.Width, light.Height);
                }
            };

            item.Controls.Add(light);

            string tipText = string.Format("切換至 {0} - {1} 的看診進度 ({2})", doctor.Department, doctor.Name, statusText);
            toolTip.SetToolTip(item, tipText);
            toolTip.SetToolTip(light, tipText);

            if (sideMenuExpanded)
            {
                Label name = new Label
                {
                    Left = 40,
                    Top = 8,
                    Width = 110,
                    Height = 24,
                    ForeColor = Color.White,
                    Font = new Font(Font.FontFamily, 9F, FontStyle.Bold),
                    Text = doctor.Department,
                    BackColor = Color.Transparent
                };
                item.Controls.Add(name);
                toolTip.SetToolTip(name, tipText);

                Label detail = new Label
                {
                    Left = 10,
                    Top = 38,
                    Width = 140,
                    Height = 36,
                    ForeColor = Color.FromArgb(219, 235, 244),
                    Text = string.Format("{0}\r\n{1}", doctor.Name, statusText),
                    BackColor = Color.Transparent
                };
                item.Controls.Add(detail);
                toolTip.SetToolTip(detail, tipText);
            }

            item.Tag = doctor;
            item.Click += LightItem_Click;
            foreach (Control child in item.Controls)
            {
                child.Tag = doctor;
                child.Click += LightItem_Click;
            }

            return item;
        }

        private void LightItem_Click(object sender, EventArgs e)
        {
            Control control = (Control)sender;
            Doctor doctor = control.Tag as Doctor;
            if (doctor == null)
            {
                return;
            }

            SaveCurrentGrid();
            doctorComboBox.SelectedValue = doctor.Id;
            RefreshAppointments();
        }



        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.Shift | Keys.A))
            {
                ToggleAdminModeWithPrompt();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void ToggleAdminModeWithPrompt()
        {
            if (isAdminMode)
            {
                isAdminMode = false;
                UpdateAdminUI();
                MessageBox.Show("已登出管理員模式。", "管理員狀態", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                using (var pwdDlg = new PasswordPromptForm())
                {
                    if (pwdDlg.ShowDialog(this) == DialogResult.OK)
                    {
                        if (pwdDlg.Password == "admin")
                        {
                            isAdminMode = true;
                            UpdateAdminUI();
                            MessageBox.Show("成功登入管理員模式！", "管理員狀態", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                        else
                        {
                            MessageBox.Show("密碼錯誤！", "驗證失敗", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
            }
        }

        private void UpdateAdminUI()
        {
            if (isAdminMode)
            {
                headerPanel.BackColor = Color.FromArgb(88, 35, 35);
                titleLabel.Text = "門診預約掛號系統 [管理員模式]";
                subtitleLabel.Text = "您已進入管理員模式，可進行新增、修改及刪除醫師班表/門診資訊。";
                adminModeBtn.Text = "🔓";
                toolTip.SetToolTip(adminModeBtn, "登出管理員模式");
                adminDoctorActionsPanel.Visible = true;
            }
            else
            {
                headerPanel.BackColor = Color.FromArgb(35, 65, 88);
                titleLabel.Text = "門診預約掛號系統";
                subtitleLabel.Text = "讀取醫師班表與掛號紀錄，支援當日看診進度、接續號碼發放與狀態管理。";
                adminModeBtn.Text = "🔑";
                toolTip.SetToolTip(adminModeBtn, "管理員登入");
                adminDoctorActionsPanel.Visible = false;
            }
        }

        private Doctor SelectedDoctor
        {
            get { return doctorComboBox.SelectedItem as Doctor; }
        }

        private static Panel CreatePanel()
        {
            return new Panel
            {
                BackColor = Color.White,
                Padding = new Padding(16),
                AutoScroll = true
            };
        }

        private Label CreateSectionTitle(string text)
        {
            return new Label
            {
                Left = 18,
                Top = 18,
                Width = 290,
                Height = 28,
                Text = text,
                ForeColor = Color.FromArgb(35, 65, 88),
                Font = new Font(Font.FontFamily, 12F, FontStyle.Bold)
            };
        }

        private Label CreateFieldLabel(string text)
        {
            return new Label
            {
                Left = 18,
                Width = 290,
                Height = 24,
                Text = text,
                ForeColor = Color.FromArgb(64, 72, 80)
            };
        }

        private static void ConfigureGrid(DataGridView grid)
        {
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.BackgroundColor = Color.White;
            grid.BorderStyle = BorderStyle.None;
            grid.ColumnHeadersHeight = 36;
            grid.EnableHeadersVisualStyles = false;
            grid.GridColor = Color.FromArgb(226, 231, 235);
            grid.MultiSelect = false;
            grid.ReadOnly = true;
            grid.RowHeadersVisible = false;
            grid.RowTemplate.Height = 32;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(230, 238, 243);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(35, 65, 88);
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(197, 223, 239);
            grid.DefaultCellStyle.SelectionForeColor = Color.Black;
        }

        private static DataGridViewTextBoxColumn CreateTextColumn(string property, string header, int width)
        {
            return new DataGridViewTextBoxColumn
            {
                DataPropertyName = property,
                HeaderText = header,
                MinimumWidth = width,
                Width = width
            };
        }

        private void AddDoctorBtn_Click(object sender, EventArgs e)
        {
            using (var editForm = new DoctorEditForm())
            {
                if (editForm.ShowDialog(this) == DialogResult.OK)
                {
                    Doctor newDoc = editForm.ResultDoctor;
                    if (doctors.Any(d => string.Equals(d.Id.Trim(), newDoc.Id.Trim(), StringComparison.OrdinalIgnoreCase)))
                    {
                        MessageBox.Show("醫師編號已存在！請使用其他編號。", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    var updatedDoctors = doctors.ToList();
                    updatedDoctors.Add(newDoc);
                    try
                    {
                        repository.SaveDoctors(updatedDoctors);
                        RefreshDoctorsList();
                        MessageBox.Show(string.Format("成功新增醫師 {0} 的班表！", newDoc.Name), "新增成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("儲存失敗：" + ex.Message, "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void EditDoctorBtn_Click(object sender, EventArgs e)
        {
            if (doctorsGrid.CurrentRow == null || doctorsGrid.CurrentRow.DataBoundItem == null)
            {
                MessageBox.Show("請先選擇要修改的醫師。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Doctor selectedDoc = (Doctor)doctorsGrid.CurrentRow.DataBoundItem;
            using (var editForm = new DoctorEditForm(selectedDoc))
            {
                if (editForm.ShowDialog(this) == DialogResult.OK)
                {
                    Doctor resultDoc = editForm.ResultDoctor;
                    var updatedDoctors = doctors.ToList();
                    int idx = updatedDoctors.FindIndex(d => d.Id == selectedDoc.Id);
                    if (idx >= 0)
                    {
                        updatedDoctors[idx] = resultDoc;
                        try
                        {
                            repository.SaveDoctors(updatedDoctors);
                            RefreshDoctorsList();
                            MessageBox.Show("醫師班表修改成功！", "修改成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show("儲存失敗：" + ex.Message, "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
            }
        }

        private void DeleteDoctorBtn_Click(object sender, EventArgs e)
        {
            if (doctorsGrid.CurrentRow == null || doctorsGrid.CurrentRow.DataBoundItem == null)
            {
                MessageBox.Show("請先選擇要刪除的醫師。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Doctor selectedDoc = (Doctor)doctorsGrid.CurrentRow.DataBoundItem;
            var appointments = repository.LoadAppointments();
            bool hasAppointments = appointments.Any(a => a.DoctorId == selectedDoc.Id);

            string confirmMsg = string.Format("您確定要刪除 {0} 醫師的門診班表嗎？", selectedDoc.Name);
            if (hasAppointments)
            {
                confirmMsg += "\n\n⚠️ 注意：此醫師目前有掛號預約紀錄！刪除此醫師將會「一併刪除其所有預約掛號紀錄」！此動作無法復原。";
            }

            DialogResult confirm = MessageBox.Show(confirmMsg, "確認刪除", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (confirm != DialogResult.Yes)
            {
                return;
            }

            try
            {
                repository.DeleteDoctorAndAppointments(selectedDoc.Id);
                RefreshDoctorsList();
                MessageBox.Show(string.Format("已刪除醫師 {0} 及其相關掛號資料。", selectedDoc.Name), "刪除成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("刪除失敗：" + ex.Message, "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RefreshDoctorsList()
        {
            isLoadingSelection = true;

            doctors.Clear();
            doctors.AddRange(repository.LoadDoctors());

            doctorComboBox.DataSource = null;
            doctorComboBox.DataSource = doctors;
            doctorComboBox.DisplayMember = "DisplayName";
            doctorComboBox.ValueMember = "Id";

            doctorsGrid.DataSource = null;
            doctorsGrid.DataSource = doctors;

            isLoadingSelection = false;

            PopulateDeptFilter();
            RefreshAppointments();
            RefreshCalendar();
        }

        private void PopulateDeptFilter()
        {
            var depts = doctors.Select(d => d.Department).Distinct().OrderBy(d => d).ToList();
            depts.Insert(0, "全部");

            deptFilterComboBox.SelectedIndexChanged -= DeptFilterComboBox_Changed;
            deptFilterComboBox.DataSource = depts;
            deptFilterComboBox.SelectedIndex = 0;
            deptFilterComboBox.SelectedIndexChanged += DeptFilterComboBox_Changed;
        }

        private void DeptFilterComboBox_Changed(object sender, EventArgs e)
        {
            RefreshCalendar();
        }

        private void RefreshCalendar()
        {
            calendarTable.SuspendLayout();
            calendarTable.Controls.Clear();
            calendarTable.ColumnStyles.Clear();
            calendarTable.RowStyles.Clear();

            calendarTable.ColumnCount = 8;
            calendarTable.RowCount = 4;

            calendarTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80F));
            for (int i = 0; i < 7; i++)
            {
                calendarTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.28F));
            }

            calendarTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 35F));
            for (int i = 0; i < 3; i++)
            {
                calendarTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            }

            string[] days = { "週一", "週二", "週三", "週四", "週五", "週六", "週日" };
            
            Label cornerLabel = new Label
            {
                Text = "時段 / 星期",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Microsoft JhengHei UI", 9F, FontStyle.Bold),
                BackColor = Color.FromArgb(230, 238, 243),
                Margin = new Padding(0)
            };
            calendarTable.Controls.Add(cornerLabel, 0, 0);

            for (int col = 0; col < 7; col++)
            {
                Label dayHeader = new Label
                {
                    Text = days[col],
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = new Font("Microsoft JhengHei UI", 10F, FontStyle.Bold),
                    BackColor = Color.FromArgb(230, 238, 243),
                    ForeColor = Color.FromArgb(35, 65, 88),
                    Margin = new Padding(0)
                };
                calendarTable.Controls.Add(dayHeader, col + 1, 0);
            }

            string[] periods = { "上午", "下午", "晚上" };
            for (int row = 0; row < 3; row++)
            {
                Label periodHeader = new Label
                {
                    Text = periods[row],
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = new Font("Microsoft JhengHei UI", 10F, FontStyle.Bold),
                    BackColor = Color.FromArgb(240, 244, 247),
                    ForeColor = Color.FromArgb(64, 72, 80),
                    Margin = new Padding(0)
                };
                calendarTable.Controls.Add(periodHeader, 0, row + 1);
            }

            string selectedDept = deptFilterComboBox.SelectedItem as string ?? "全部";

            for (int col = 0; col < 7; col++)
            {
                string day = days[col];
                for (int row = 0; row < 3; row++)
                {
                    string period = periods[row];

                    var matchingDoctors = doctors.Where(d => 
                        (selectedDept == "全部" || d.Department == selectedDept) &&
                        MatchClinicTime(d.ClinicTime, day, period)
                    ).ToList();

                    FlowLayoutPanel cellPanel = new FlowLayoutPanel
                    {
                        Dock = DockStyle.Fill,
                        FlowDirection = FlowDirection.TopDown,
                        WrapContents = false,
                        AutoScroll = false,
                        AutoSize = true,
                        AutoSizeMode = AutoSizeMode.GrowAndShrink,
                        Padding = new Padding(2),
                        Margin = new Padding(0),
                        BackColor = Color.FromArgb(250, 252, 253)
                    };

                    // Bind SizeChanged to update card widths dynamically
                    cellPanel.SizeChanged += (s, e) =>
                    {
                        int paddingAndMargin = cellPanel.Padding.Horizontal + 6;
                        int targetWidth = cellPanel.Width - paddingAndMargin;
                        if (targetWidth > 10)
                        {
                            foreach (Control ctrl in cellPanel.Controls)
                            {
                                if (ctrl.Width != targetWidth)
                                {
                                    ctrl.Width = targetWidth;
                                    if (ctrl.Controls.Count > 0)
                                    {
                                        ctrl.Controls[0].MaximumSize = new Size(targetWidth - 8, 0);
                                    }
                                }
                            }
                        }
                    };

                    foreach (var doc in matchingDoctors)
                    {
                        Panel card = new Panel
                        {
                            Width = cellPanel.ClientSize.Width > 20 ? cellPanel.ClientSize.Width - 10 : 80,
                            AutoSize = true,
                            AutoSizeMode = AutoSizeMode.GrowAndShrink,
                            Margin = new Padding(2, 2, 2, 4),
                            BackColor = GetDeptColor(doc.Department),
                            Padding = new Padding(4, 4, 4, 4)
                        };

                        Label docLabel = new Label
                        {
                            Text = string.Format("{0} ({1})\r\n📍 {2}", doc.Name, doc.Department, doc.Location),
                            AutoSize = true,
                            MaximumSize = new Size(card.Width - 8, 0),
                            Font = new Font("Microsoft JhengHei UI", 9F, FontStyle.Regular),
                            ForeColor = Color.FromArgb(33, 33, 33),
                            BackColor = Color.Transparent,
                            TextAlign = ContentAlignment.MiddleLeft,
                            Margin = new Padding(0)
                        };
                        card.Controls.Add(docLabel);

                        string tooltipMsg = string.Format("醫師：{0}\r\n科別：{1}\r\n時間：{2}\r\n地點：{3}", 
                            doc.Name, doc.Department, doc.ClinicTime, doc.Location);
                        toolTip.SetToolTip(card, tooltipMsg);
                        toolTip.SetToolTip(docLabel, tooltipMsg);

                        cellPanel.Controls.Add(card);
                    }

                    calendarTable.Controls.Add(cellPanel, col + 1, row + 1);
                }
            }

            calendarTable.ResumeLayout(true);
        }

        private static bool MatchClinicTime(string clinicTime, string day, string period)
        {
            if (string.IsNullOrEmpty(clinicTime)) return false;
            return clinicTime.Contains(day) && clinicTime.Contains(period);
        }

        private static Color GetDeptColor(string department)
        {
            switch (department)
            {
                case "家醫科": return Color.FromArgb(222, 243, 222);
                case "小兒科": return Color.FromArgb(255, 239, 219);
                case "骨科": return Color.FromArgb(238, 227, 253);
                case "皮膚科": return Color.FromArgb(255, 226, 226);
                case "耳鼻喉科": return Color.FromArgb(224, 245, 250);
                default: return Color.FromArgb(242, 242, 242);
            }
        }

        private void SelectFolderBtn_Click(object sender, EventArgs e)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "請選擇包含看診系統資料檔 (doctors.csv & appointments.txt) 的資料夾";
                dialog.SelectedPath = repository.DataDirectory;

                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        repository.ChangeDataDirectory(dialog.SelectedPath);

                        // Reload data
                        RefreshDoctorsList();

                        MessageBox.Show("已成功切換資料庫資料夾！", "切換成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("切換失敗：" + ex.Message, "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private static string CompactPath(string path, int maxLength)
        {
            if (string.IsNullOrEmpty(path) || path.Length <= maxLength)
            {
                return path;
            }

            try
            {
                string sep = System.IO.Path.DirectorySeparatorChar.ToString();
                string[] parts = path.Split(new[] { System.IO.Path.DirectorySeparatorChar, System.IO.Path.AltDirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries);

                if (parts.Length <= 2)
                {
                    return path;
                }

                string drive = parts[0];
                if (path.StartsWith("\\\\"))
                {
                    drive = "\\\\" + parts[0];
                }
                else if (path.Contains(":"))
                {
                    drive = parts[0] + ":";
                }

                string result = drive + sep + "..." + sep + parts[parts.Length - 2] + sep + parts[parts.Length - 1];
                if (result.Length <= maxLength)
                {
                    return result;
                }

                return drive + sep + "..." + sep + parts[parts.Length - 1];
            }
            catch
            {
                return path;
            }
        }
    }

    public sealed class PasswordPromptForm : Form
    {
        private readonly TextBox passwordTextBox;

        public string Password
        {
            get { return passwordTextBox.Text; }
        }

        public PasswordPromptForm()
        {
            Text = "管理員登入";
            Width = 320;
            Height = 160;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Microsoft JhengHei UI", 10F, FontStyle.Regular, GraphicsUnit.Point);
            BackColor = Color.FromArgb(243, 246, 248);

            Label label = new Label
            {
                Text = "請輸入管理員密碼：",
                Left = 20,
                Top = 15,
                Width = 260,
                Height = 24
            };

            passwordTextBox = new TextBox
            {
                Left = 20,
                Top = 42,
                Width = 260,
                UseSystemPasswordChar = true
            };

            Button okButton = new Button
            {
                Text = "登入",
                Left = 110,
                Top = 80,
                Width = 80,
                Height = 32,
                BackColor = Color.FromArgb(35, 65, 88),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                DialogResult = DialogResult.OK
            };
            okButton.FlatAppearance.BorderSize = 0;

            Button cancelButton = new Button
            {
                Text = "取消",
                Left = 200,
                Top = 80,
                Width = 80,
                Height = 32,
                BackColor = Color.FromArgb(220, 220, 220),
                FlatStyle = FlatStyle.Flat,
                DialogResult = DialogResult.Cancel
            };
            cancelButton.FlatAppearance.BorderSize = 0;

            Controls.Add(label);
            Controls.Add(passwordTextBox);
            Controls.Add(okButton);
            Controls.Add(cancelButton);

            AcceptButton = okButton;
            CancelButton = cancelButton;
        }
    }

    public sealed class DoctorEditForm : Form
    {
        private readonly TextBox idTextBox;
        private readonly TextBox nameTextBox;
        private readonly TextBox deptTextBox;
        private readonly TextBox timeTextBox;
        private readonly TextBox locTextBox;

        public Doctor ResultDoctor { get; private set; }

        public DoctorEditForm(Doctor doctor = null)
        {
            bool isEdit = (doctor != null);
            Text = isEdit ? "修改醫師班表資訊" : "新增醫師班表";
            Width = 360;
            Height = 400;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Microsoft JhengHei UI", 10F, FontStyle.Regular, GraphicsUnit.Point);
            BackColor = Color.FromArgb(243, 246, 248);

            int currentTop = 15;

            // ID
            Label idLabel = new Label { Text = "醫師編號 (e.g. D006):", Left = 20, Top = currentTop, Width = 300, Height = 20 };
            currentTop += 22;
            idTextBox = new TextBox
            {
                Text = isEdit ? doctor.Id : "",
                Left = 20,
                Top = currentTop,
                Width = 300,
                ReadOnly = isEdit,
                BackColor = isEdit ? Color.FromArgb(225, 230, 235) : Color.White
            };
            currentTop += 35;

            // Name
            Label nameLabel = new Label { Text = "醫師姓名:", Left = 20, Top = currentTop, Width = 300, Height = 20 };
            currentTop += 22;
            nameTextBox = new TextBox { Text = isEdit ? doctor.Name : "", Left = 20, Top = currentTop, Width = 300 };
            currentTop += 35;

            // Department
            Label deptLabel = new Label { Text = "科別 (e.g. 家醫科):", Left = 20, Top = currentTop, Width = 300, Height = 20 };
            currentTop += 22;
            deptTextBox = new TextBox { Text = isEdit ? doctor.Department : "", Left = 20, Top = currentTop, Width = 300 };
            currentTop += 35;

            // Time
            Label timeLabel = new Label { Text = "看診星期與午別 (e.g. 週三下午):", Left = 20, Top = currentTop, Width = 300, Height = 20 };
            currentTop += 22;
            timeTextBox = new TextBox { Text = isEdit ? doctor.ClinicTime : "", Left = 20, Top = currentTop, Width = 300 };
            currentTop += 35;

            // Location
            Label locLabel = new Label { Text = "看診地點 (e.g. 第一診間):", Left = 20, Top = currentTop, Width = 300, Height = 20 };
            currentTop += 22;
            locTextBox = new TextBox { Text = isEdit ? doctor.Location : "", Left = 20, Top = currentTop, Width = 300 };
            currentTop += 45;

            Button okButton = new Button
            {
                Text = isEdit ? "儲存" : "新增",
                Left = 150,
                Top = currentTop,
                Width = 80,
                Height = 32,
                BackColor = Color.FromArgb(48, 138, 103),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            okButton.FlatAppearance.BorderSize = 0;
            okButton.Click += (s, e) =>
            {
                string id = idTextBox.Text.Trim();
                string name = nameTextBox.Text.Trim();
                string dept = deptTextBox.Text.Trim();
                string time = timeTextBox.Text.Trim();
                string loc = locTextBox.Text.Trim();

                if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name) ||
                    string.IsNullOrWhiteSpace(dept) || string.IsNullOrWhiteSpace(time) ||
                    string.IsNullOrWhiteSpace(loc))
                {
                    MessageBox.Show("所有欄位均為必填！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                ResultDoctor = new Doctor
                {
                    Id = id,
                    Name = name,
                    Department = dept,
                    ClinicTime = time,
                    Location = loc
                };
                DialogResult = DialogResult.OK;
                Close();
            };

            Button cancelButton = new Button
            {
                Text = "取消",
                Left = 240,
                Top = currentTop,
                Width = 80,
                Height = 32,
                BackColor = Color.FromArgb(220, 220, 220),
                FlatStyle = FlatStyle.Flat,
                DialogResult = DialogResult.Cancel
            };
            cancelButton.FlatAppearance.BorderSize = 0;

            Controls.Add(idLabel);
            Controls.Add(idTextBox);
            Controls.Add(nameLabel);
            Controls.Add(nameTextBox);
            Controls.Add(deptLabel);
            Controls.Add(deptTextBox);
            Controls.Add(timeLabel);
            Controls.Add(timeTextBox);
            Controls.Add(locLabel);
            Controls.Add(locTextBox);
            Controls.Add(okButton);
            Controls.Add(cancelButton);

            AcceptButton = okButton;
            CancelButton = cancelButton;
        }
    }
}
