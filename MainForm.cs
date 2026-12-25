using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace LocalAccountLab
{
    internal sealed class MainForm : Form
    {
        private static readonly Color Bg = Color.FromArgb(18, 20, 24);
        private static readonly Color Surface = Color.FromArgb(28, 31, 36);
        private static readonly Color SurfaceAlt = Color.FromArgb(36, 40, 46);
        private static readonly Color InputBg = Color.FromArgb(22, 24, 28);
        private static readonly Color Line = Color.FromArgb(58, 64, 74);
        private static readonly Color TextMain = Color.FromArgb(232, 234, 237);
        private static readonly Color TextMuted = Color.FromArgb(168, 176, 186);
        private static readonly Color HeaderBg = Color.FromArgb(48, 38, 24);
        private static readonly Color HeaderText = Color.FromArgb(255, 214, 153);
        private static readonly Color SelectBg = Color.FromArgb(46, 78, 110);
        private static readonly Color OkGreen = Color.FromArgb(110, 196, 146);
        private static readonly Color BadRed = Color.FromArgb(232, 128, 128);
        private static readonly Font UiFont = new Font("Microsoft YaHei UI", 9.5F);

        private readonly AccountService _service = new AccountService();
        private readonly NumericUpDown _countBox;
        private readonly NumericUpDown _startBox;
        private readonly NumericUpDown _widthBox;
        private readonly NumericUpDown _threadBox;
        private readonly TextBox _prefixBox;
        private readonly TextBox _passwordBox;
        private readonly TextBox _confirmBox;
        private readonly CheckBox _neverExpireBox;
        private readonly CheckBox _dryRunBox;
        private readonly CheckBox _showPasswordBox;
        private readonly Button _previewButton;
        private readonly Button _createButton;
        private readonly Button _stopButton;
        private readonly Button _refreshButton;
        private readonly Button _deleteButton;
        private readonly DarkProgressBar _progressBar;
        private readonly Label _statusLabel;
        private readonly Label _adminLabel;
        private readonly ListView _planList;
        private readonly ListView _accountList;
        private readonly TextBox _logBox;
        private readonly SplitContainer _split;
        private CancellationTokenSource _cts;
        private bool _busy;

        public MainForm()
        {
            Text = "LocalAccountLab - 本地账户实验室  By FuyuStudio";
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.Font;
            MinimumSize = new Size(1120, 780);
            Size = new Size(1200, 840);
            Font = UiFont;
            BackColor = Bg;
            ForeColor = TextMain;

            TableLayoutPanel root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                Padding = new Padding(12),
                BackColor = Bg
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 92));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 256));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 168));
            Controls.Add(root);

            Panel header = new Panel { Dock = DockStyle.Fill, BackColor = HeaderBg };
            Label title = new Label
            {
                AutoSize = false,
                Dock = DockStyle.Top,
                Height = 32,
                Padding = new Padding(12, 8, 12, 0),
                Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold),
                ForeColor = HeaderText,
                BackColor = HeaderBg,
                Text = "Windows 本地账户测试工具"
            };
            Label warning = new Label
            {
                AutoSize = false,
                Dock = DockStyle.Fill,
                Padding = new Padding(12, 0, 12, 8),
                ForeColor = TextMain,
                BackColor = HeaderBg,
                Text = "只在虚拟机里使用。本工具会创建或删除本机可见的本地标准用户，不会隐藏账户，也不会加入管理员组。实体机上请保持“仅预演”勾选。"
            };
            header.Controls.Add(warning);
            header.Controls.Add(title);
            root.Controls.Add(header, 0, 0);

            GroupBox settings = NewGroup("创建参数");
            TableLayoutPanel form = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 6,
                BackColor = Surface
            };
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));

            _countBox = NewNumber(1, 10000, 10);
            _startBox = NewNumber(0, 99999, 1);
            _widthBox = NewNumber(1, 6, 3);
            _threadBox = NewNumber(1, 16, 4);
            _prefixBox = NewTextBox("LabUser");
            _passwordBox = NewTextBox(string.Empty);
            _passwordBox.UseSystemPasswordChar = true;
            _confirmBox = NewTextBox(string.Empty);
            _confirmBox.UseSystemPasswordChar = true;
            _neverExpireBox = NewCheck("密码永不过期", true);
            _dryRunBox = NewCheck("仅预演，不创建", true);
            _showPasswordBox = NewCheck("显示密码", false);
            _showPasswordBox.CheckedChanged += (s, e) =>
            {
                _passwordBox.UseSystemPasswordChar = !_showPasswordBox.Checked;
                _confirmBox.UseSystemPasswordChar = !_showPasswordBox.Checked;
            };

            AddLabeled(form, 0, 0, "数量", _countBox);
            AddLabeled(form, 2, 0, "前缀", _prefixBox);
            AddLabeled(form, 0, 1, "起始编号", _startBox);
            AddLabeled(form, 2, 1, "编号位数", _widthBox);
            AddLabeled(form, 0, 2, "密码", _passwordBox);
            AddLabeled(form, 2, 2, "确认密码", _confirmBox);
            AddLabeled(form, 0, 3, "并发线程", _threadBox);
            form.Controls.Add(_showPasswordBox, 2, 3);
            form.SetColumnSpan(_showPasswordBox, 2);

            FlowLayoutPanel flags = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, BackColor = Surface };
            flags.Controls.Add(_neverExpireBox);
            flags.Controls.Add(_dryRunBox);
            form.Controls.Add(flags, 0, 4);
            form.SetColumnSpan(flags, 4);

            FlowLayoutPanel actions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, BackColor = Surface };
            _previewButton = NewButton("预演名单", Color.FromArgb(58, 68, 82));
            _createButton = NewButton("开始创建", Color.FromArgb(39, 114, 74));
            _stopButton = NewButton("停止", Color.FromArgb(153, 61, 61));
            _refreshButton = NewButton("刷新账户", Color.FromArgb(58, 68, 82));
            _deleteButton = NewButton("删除此前缀账户", Color.FromArgb(153, 61, 61));
            _stopButton.Enabled = false;
            _previewButton.Click += async (s, e) => await PreviewAsync();
            _createButton.Click += async (s, e) => await CreateAsync();
            _stopButton.Click += (s, e) => StopWork();
            _refreshButton.Click += (s, e) => RefreshAccounts();
            _deleteButton.Click += async (s, e) => await DeleteAsync();
            actions.Controls.Add(_previewButton);
            actions.Controls.Add(_createButton);
            actions.Controls.Add(_stopButton);
            actions.Controls.Add(_refreshButton);
            actions.Controls.Add(_deleteButton);
            form.Controls.Add(actions, 0, 5);
            form.SetColumnSpan(actions, 4);
            settings.Controls.Add(form);
            root.Controls.Add(settings, 0, 1);

            _split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                BackColor = Bg,
                Panel1 = { BackColor = Bg },
                Panel2 = { BackColor = Bg }
            };
            _planList = NewListView(new[] { "用户名", "状态", "说明" }, new[] { 140, 80, 280 });
            _accountList = NewListView(new[] { "本地账户", "启用", "备注" }, new[] { 160, 60, 220 });
            _split.Panel1.Controls.Add(WrapList("计划 / 结果", _planList));
            _split.Panel2.Controls.Add(WrapList("当前本地账户", _accountList));
            root.Controls.Add(_split, 0, 2);

            Panel footer = new Panel { Dock = DockStyle.Fill, BackColor = Bg };
            _progressBar = new DarkProgressBar { Dock = DockStyle.Top, Height = 18 };
            _statusLabel = new Label { Dock = DockStyle.Top, Height = 24, Text = "就绪。", ForeColor = TextMain, BackColor = Bg };
            _adminLabel = new Label { Dock = DockStyle.Top, Height = 22, BackColor = Bg };
            _logBox = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = InputBg,
                ForeColor = TextMain,
                BorderStyle = BorderStyle.FixedSingle
            };
            _logBox.HandleCreated += (s, e) =>
            {
                _logBox.BackColor = InputBg;
                _logBox.ForeColor = TextMain;
            };
            footer.Controls.Add(_logBox);
            footer.Controls.Add(_statusLabel);
            footer.Controls.Add(_adminLabel);
            footer.Controls.Add(_progressBar);
            root.Controls.Add(footer, 0, 3);

            Load += (s, e) =>
            {
                bool admin = AccountService.IsAdministrator();
                _adminLabel.Text = admin
                    ? "当前权限：管理员。机器名：" + Environment.MachineName
                    : "当前权限：不是管理员。创建和删除会失败。";
                _adminLabel.ForeColor = admin ? OkGreen : BadRed;
                RefreshAccounts();
                AppendLog("工具已启动。默认勾选“仅预演，不创建”，确认在虚拟机后再取消勾选。");
            };
            Shown += (s, e) =>
            {
                if (_split.Width > 560)
                {
                    _split.Panel1MinSize = 280;
                    _split.Panel2MinSize = 240;
                    int distance = Math.Max(_split.Panel1MinSize, _split.Width / 2);
                    int maxDistance = _split.Width - _split.Panel2MinSize - _split.SplitterWidth;
                    if (maxDistance > _split.Panel1MinSize)
                    {
                        _split.SplitterDistance = Math.Min(distance, maxDistance);
                    }
                }

                FillLastColumn(_planList);
                FillLastColumn(_accountList);
                _planList.Scrollable = false;
                _accountList.Scrollable = false;
                _planList.Scrollable = true;
                _accountList.Scrollable = true;
            };
        }

        private async Task PreviewAsync()
        {
            CreateRequest request;
            if (!TryReadRequest(true, out request))
            {
                return;
            }

            SetBusy(true, "正在预演...");
            try
            {
                List<AccountPlanItem> plan = await Task.Run(() => _service.Preview(request));
                ShowPlan(plan);
                AppendLog("预演完成，共 " + plan.Count + " 个用户名。未创建任何账户。");
                _statusLabel.Text = "预演完成。";
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
            finally
            {
                SetBusy(false, _statusLabel.Text);
            }
        }

        private async Task CreateAsync()
        {
            CreateRequest request;
            if (!TryReadRequest(_dryRunBox.Checked, out request))
            {
                return;
            }

            if (!request.DryRun)
            {
                DialogResult confirm = MessageBox.Show(
                    this,
                    "即将在当前系统创建 " + request.Count + " 个本地账户。\n请确认当前是虚拟机，而不是实体机。\n\n机器名：" + Environment.MachineName,
                    "确认创建",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);
                if (confirm != DialogResult.Yes)
                {
                    return;
                }
            }

            _cts = new CancellationTokenSource();
            SetBusy(true, request.DryRun ? "正在预演创建..." : "正在创建账户...");
            _progressBar.Value = 0;
            _progressBar.Maximum = request.Count;
            _planList.Items.Clear();

            try
            {
                List<OperationResult> results = await Task.Run(() =>
                    _service.CreateAccounts(request, _cts.Token, OnProgress));
                ShowResults(results);
                int ok = CountSuccess(results);
                string summary = (request.DryRun ? "预演结束：" : "创建结束：") + "成功 " + ok + "，失败 " + (results.Count - ok) + "。";
                AppendLog(summary);
                _statusLabel.Text = summary;
                RefreshAccounts();
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
            finally
            {
                if (_cts != null)
                {
                    _cts.Dispose();
                    _cts = null;
                }

                SetBusy(false, _statusLabel.Text);
            }
        }

        private async Task DeleteAsync()
        {
            string prefix = _prefixBox.Text.Trim();
            int matchCount;
            try
            {
                matchCount = _service.CountAccountsByPrefix(prefix);
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
                return;
            }

            if (matchCount == 0)
            {
                MessageBox.Show(this, "没有找到前缀为 " + prefix + " 的测试账户。", "删除", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            DialogResult confirm = MessageBox.Show(
                this,
                "将删除 " + matchCount + " 个名称匹配 " + prefix + "+数字 的本地账户。\n内置账户和当前登录账户不会被删除。\n\n机器名：" + Environment.MachineName,
                "确认删除",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);
            if (confirm != DialogResult.Yes)
            {
                return;
            }

            _cts = new CancellationTokenSource();
            SetBusy(true, "正在删除测试账户...");
            _progressBar.Value = 0;
            _progressBar.Maximum = matchCount;
            try
            {
                int threads = (int)_threadBox.Value;
                List<OperationResult> results = await Task.Run(() =>
                    _service.DeleteAccountsByPrefix(prefix, threads, _cts.Token, OnProgress));
                ShowResults(results);
                int ok = CountSuccess(results);
                string summary = "删除结束：成功 " + ok + "，失败 " + (results.Count - ok) + "。";
                AppendLog(summary);
                _statusLabel.Text = summary;
                RefreshAccounts();
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
            finally
            {
                if (_cts != null)
                {
                    _cts.Dispose();
                    _cts = null;
                }

                SetBusy(false, _statusLabel.Text);
            }
        }

        private void OnProgress(OperationResult result, int done, int total)
        {
            if (IsDisposed)
            {
                return;
            }

            BeginInvoke(new Action(() =>
            {
                _progressBar.Maximum = Math.Max(1, total);
                _progressBar.Value = Math.Min(done, _progressBar.Maximum);
                _statusLabel.Text = "进度 " + done + " / " + total + "  " + result.UserName + "  " + result.Message;
                AppendLog(result.UserName + "  " + result.Message);
            }));
        }

        private bool TryReadRequest(bool dryRun, out CreateRequest request)
        {
            request = new CreateRequest
            {
                Prefix = _prefixBox.Text,
                StartIndex = (int)_startBox.Value,
                Count = (int)_countBox.Value,
                IndexWidth = (int)_widthBox.Value,
                Password = _passwordBox.Text,
                ThreadCount = (int)_threadBox.Value,
                PasswordNeverExpires = _neverExpireBox.Checked,
                DryRun = dryRun
            };

            string error = _service.ValidateRequest(request);
            if (error != null)
            {
                ShowError(error);
                return false;
            }

            if (!dryRun && _passwordBox.Text != _confirmBox.Text)
            {
                ShowError("两次输入的密码不一致。");
                return false;
            }

            return true;
        }

        private void RefreshAccounts()
        {
            try
            {
                List<LocalAccountInfo> accounts = _service.ListLocalAccounts();
                _accountList.BeginUpdate();
                _accountList.Items.Clear();
                foreach (LocalAccountInfo account in accounts)
                {
                    ListViewItem item = new ListViewItem(account.UserName);
                    item.SubItems.Add(account.Enabled ? "是" : "否");
                    item.SubItems.Add(account.Comment);
                    _accountList.Items.Add(item);
                }

                _accountList.EndUpdate();
                FillLastColumn(_accountList);
                AppendLog("已刷新本地账户，共 " + accounts.Count + " 个。");
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void ShowPlan(List<AccountPlanItem> plan)
        {
            _planList.BeginUpdate();
            _planList.Items.Clear();
            foreach (AccountPlanItem item in plan)
            {
                ListViewItem row = new ListViewItem(item.UserName);
                row.SubItems.Add(item.Status);
                row.SubItems.Add(item.Detail);
                _planList.Items.Add(row);
            }

            _planList.EndUpdate();
            FillLastColumn(_planList);
        }

        private void ShowResults(List<OperationResult> results)
        {
            _planList.BeginUpdate();
            _planList.Items.Clear();
            foreach (OperationResult result in results)
            {
                ListViewItem row = new ListViewItem(result.UserName);
                row.SubItems.Add(result.Success ? "成功" : "失败");
                row.SubItems.Add(result.Message);
                _planList.Items.Add(row);
            }

            _planList.EndUpdate();
            FillLastColumn(_planList);
        }

        private void StopWork()
        {
            if (_cts != null)
            {
                _cts.Cancel();
                AppendLog("已请求停止，正在等待当前线程结束。");
            }
        }

        private void SetBusy(bool busy, string status)
        {
            _busy = busy;
            _previewButton.Enabled = !busy;
            _createButton.Enabled = !busy;
            _refreshButton.Enabled = !busy;
            _deleteButton.Enabled = !busy;
            _stopButton.Enabled = busy;
            _previewButton.Invalidate();
            _createButton.Invalidate();
            _refreshButton.Invalidate();
            _deleteButton.Invalidate();
            _stopButton.Invalidate();
            _statusLabel.Text = status;
            UseWaitCursor = busy;
        }

        private void AppendLog(string message)
        {
            _logBox.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + message + Environment.NewLine);
        }

        private void ShowError(string message)
        {
            AppendLog("错误：" + message);
            _statusLabel.Text = message;
            MessageBox.Show(this, message, "LocalAccountLab", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private static int CountSuccess(List<OperationResult> results)
        {
            int ok = 0;
            foreach (OperationResult result in results)
            {
                if (result.Success)
                {
                    ok++;
                }
            }

            return ok;
        }

        private static NumericUpDown NewNumber(int min, int max, int value)
        {
            return new NumericUpDown
            {
                Dock = DockStyle.Fill,
                Minimum = min,
                Maximum = max,
                Value = value,
                BackColor = InputBg,
                ForeColor = TextMain,
                BorderStyle = BorderStyle.FixedSingle
            };
        }

        private static TextBox NewTextBox(string text)
        {
            return new TextBox
            {
                Dock = DockStyle.Fill,
                Text = text,
                BackColor = InputBg,
                ForeColor = TextMain,
                BorderStyle = BorderStyle.FixedSingle
            };
        }

        private static CheckBox NewCheck(string text, bool isChecked)
        {
            return new CheckBox
            {
                Text = text,
                AutoSize = true,
                Checked = isChecked,
                Anchor = AnchorStyles.Left,
                ForeColor = TextMain,
                BackColor = Surface
            };
        }

        private static GroupBox NewGroup(string text)
        {
            return new GroupBox
            {
                Dock = DockStyle.Fill,
                Text = text,
                Padding = new Padding(10),
                ForeColor = TextMain,
                BackColor = Surface
            };
        }

        private Button NewButton(string text, Color back)
        {
            Size textSize = TextRenderer.MeasureText(text, UiFont);
            Button button = new Button
            {
                Text = text,
                Width = textSize.Width + 28,
                Height = 36,
                BackColor = back,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false,
                Margin = new Padding(0, 4, 8, 4),
                Cursor = Cursors.Hand,
                Font = UiFont
            };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = back;
            button.FlatAppearance.MouseDownBackColor = back;
            button.Paint += DrawButton;
            button.EnabledChanged += (s, e) => button.Invalidate();
            return button;
        }

        private static void DrawButton(object sender, PaintEventArgs e)
        {
            Button button = (Button)sender;
            Color back = button.Enabled ? button.BackColor : Color.FromArgb(58, 62, 70);
            Color fore = button.Enabled ? Color.White : Color.FromArgb(168, 176, 186);
            using (SolidBrush brush = new SolidBrush(back))
            {
                e.Graphics.FillRectangle(brush, button.ClientRectangle);
            }

            TextRenderer.DrawText(
                e.Graphics,
                button.Text,
                button.Font,
                button.ClientRectangle,
                fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private static void AddLabeled(TableLayoutPanel form, int column, int row, string text, Control control)
        {
            Label label = new Label
            {
                Text = text,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = TextMain,
                BackColor = Surface
            };
            form.Controls.Add(label, column, row);
            form.Controls.Add(control, column + 1, row);
        }

        private static ListView NewListView(string[] headers, int[] widths)
        {
            ListView list = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = false,
                HideSelection = false,
                OwnerDraw = true,
                BackColor = InputBg,
                ForeColor = TextMain,
                BorderStyle = BorderStyle.FixedSingle,
                HeaderStyle = ColumnHeaderStyle.Nonclickable
            };
            for (int i = 0; i < headers.Length; i++)
            {
                list.Columns.Add(headers[i], widths[i]);
            }

            list.DrawColumnHeader += DrawListHeader;
            list.DrawItem += (s, e) => { };
            list.DrawSubItem += DrawListSubItem;
            list.HandleCreated += (s, e) => FillLastColumn(list);
            list.Resize += (s, e) => FillLastColumn(list);
            return list;
        }

        private static void FillLastColumn(ListView list)
        {
            if (list.Columns.Count == 0 || list.ClientSize.Width <= 0)
            {
                return;
            }

            int used = 0;
            for (int i = 0; i < list.Columns.Count - 1; i++)
            {
                used += list.Columns[i].Width;
            }

            int remain = Math.Max(80, list.ClientSize.Width - used - 28);
            list.Columns[list.Columns.Count - 1].Width = remain;

            int total = used + list.Columns[list.Columns.Count - 1].Width;
            while (total > list.ClientSize.Width && list.Columns[list.Columns.Count - 1].Width > 80)
            {
                list.Columns[list.Columns.Count - 1].Width -= 8;
                total -= 8;
            }
        }

        private static void DrawListHeader(object sender, DrawListViewColumnHeaderEventArgs e)
        {
            using (SolidBrush brush = new SolidBrush(SurfaceAlt))
            {
                e.Graphics.FillRectangle(brush, e.Bounds);
            }

            using (Pen pen = new Pen(Line))
            {
                e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
            }

            Rectangle textBounds = new Rectangle(e.Bounds.X + 8, e.Bounds.Y, e.Bounds.Width - 10, e.Bounds.Height);
            TextRenderer.DrawText(
                e.Graphics,
                e.Header.Text,
                UiFont,
                textBounds,
                TextMain,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private static void DrawListSubItem(object sender, DrawListViewSubItemEventArgs e)
        {
            Color back = e.Item.Selected ? SelectBg : InputBg;
            using (SolidBrush brush = new SolidBrush(back))
            {
                e.Graphics.FillRectangle(brush, e.Bounds);
            }

            Rectangle textBounds = new Rectangle(e.Bounds.X + 8, e.Bounds.Y, e.Bounds.Width - 10, e.Bounds.Height);
            TextRenderer.DrawText(
                e.Graphics,
                e.SubItem.Text,
                UiFont,
                textBounds,
                TextMain,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private static Control WrapList(string title, ListView list)
        {
            GroupBox box = NewGroup(title);
            box.Padding = new Padding(8);
            box.Controls.Add(list);
            return box;
        }

        private sealed class DarkProgressBar : Control
        {
            private int _maximum = 100;
            private int _value;

            public DarkProgressBar()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
                BackColor = SurfaceAlt;
            }

            public int Maximum
            {
                get { return _maximum; }
                set
                {
                    _maximum = Math.Max(1, value);
                    if (_value > _maximum)
                    {
                        _value = _maximum;
                    }

                    Invalidate();
                }
            }

            public int Value
            {
                get { return _value; }
                set
                {
                    _value = Math.Max(0, Math.Min(_maximum, value));
                    Invalidate();
                }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                using (SolidBrush back = new SolidBrush(SurfaceAlt))
                {
                    e.Graphics.FillRectangle(back, ClientRectangle);
                }

                int width = (int)Math.Round((ClientSize.Width - 2) * (_value / (double)_maximum));
                if (width > 0)
                {
                    using (SolidBrush fill = new SolidBrush(Color.FromArgb(39, 114, 74)))
                    {
                        e.Graphics.FillRectangle(fill, 1, 1, width, ClientSize.Height - 2);
                    }
                }

                using (Pen pen = new Pen(Line))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
                }
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_busy)
            {
                DialogResult result = MessageBox.Show(this, "任务仍在进行，确定要退出吗？", "退出", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (result != DialogResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }

                StopWork();
            }

            base.OnFormClosing(e);
        }
    }
}
