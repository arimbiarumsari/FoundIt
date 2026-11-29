using FoundIt.Api.Domain.Entities;
using FoundIt.Api.Domain.Enums;
using FoundIt.Api.DTOs.Reports;
using FoundIt.Data;

namespace FoundIt.Desktop.Forms;

public sealed class MainForm : Form
{
    private readonly PictureBox _preview = new() {
        Width = 240,
        Height = 160,
        SizeMode = PictureBoxSizeMode.Zoom,
        BorderStyle = BorderStyle.FixedSingle,
        BackColor = Color.White
    };
    private byte[]? _imageData;
    private readonly InMemoryAppStore _store;
    private readonly User _currentUser;
    private readonly DataGridView _listingGrid = UiTheme.Grid();
    private readonly DataGridView _myReportsGrid = UiTheme.Grid();
    private readonly DataGridView _pendingGrid = UiTheme.Grid();
    private readonly TextBox _search = new() { Width = 320, PlaceholderText = "Cari barang atau lokasi..." };
    private readonly TextBox _title = new() { Width = 360 };
    private readonly TextBox _description = new() { Width = 360, Multiline = true, Height = 75 };
    private readonly TextBox _location = new() { Width = 360 };
    private readonly ComboBox _category = new() { Width = 360, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _type = new() { Width = 360, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly DateTimePicker _incidentDate = new() { Width = 360, MaxDate = DateTime.Today.AddDays(1) };
    // Pembaruan otomatis dari database cloud. Hanya berjalan kalau pengguna sedang tidak
    // memilih baris, tidak sedang menulis alasan penolakan, dan tidak ada dialog yang terbuka.
    private readonly System.Windows.Forms.Timer _autoRefreshTimer = new() { Interval = 15000 };
    private bool _autoRefreshing;
    private bool _userPickedRow;   // true kalau pengguna sendiri yang mengklik/menavigasi baris tabel
    private readonly TextBox _rejectionReason = new() { Width = 300, PlaceholderText = "Alasan penolakan" };

    public MainForm(InMemoryAppStore store, User currentUser)
    {
        _store = store;
        _currentUser = currentUser;
        Text = "FoundIt - Aplikasi Lost & Found";
        Icon = UiTheme.AppIcon;
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1050, 680);
        BackColor = UiTheme.Background;

        var header = BuildHeader();
        var tabs = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 10),
            Padding = new Point(18, 8)
        };
        tabs.TabPages.Add(BuildListingsTab());
        tabs.TabPages.Add(BuildSubmitTab());
        tabs.TabPages.Add(BuildMyReportsTab());
        if (currentUser is Admin admin)
        {
            tabs.TabPages.Add(BuildAdminTab(admin));
        }

        WatchUserSelection(_listingGrid);
        WatchUserSelection(_myReportsGrid);
        WatchUserSelection(_pendingGrid);

        _listingGrid.CellDoubleClick += (_, e) => OpenListingDetail(e.RowIndex);
        _myReportsGrid.CellDoubleClick += (_, e) => OpenReportDetail(e.RowIndex);
        _pendingGrid.CellDoubleClick += (_, e) => OpenReview(e.RowIndex);

        Controls.Add(tabs);
        Controls.Add(header);
        RefreshAllData();

        _autoRefreshTimer.Tick += AutoRefresh_Tick;
        _autoRefreshTimer.Start();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _autoRefreshTimer.Stop();
        _autoRefreshTimer.Dispose();
        base.OnFormClosed(e);
    }

    // DataGridView otomatis memilih baris pertama saat pertama kali tampil atau saat tab dibuka,
    // jadi SelectedRows tidak bisa dipakai untuk mendeteksi pengguna. Yang dilacak di sini
    // adalah klik atau tombol navigasi dari pengguna sendiri.
    private void WatchUserSelection(DataGridView grid)
    {
        grid.CellMouseDown += (_, e) =>
        {
            if (e.RowIndex >= 0) _userPickedRow = true;
        };
        grid.KeyDown += (_, e) =>
        {
            if (e.KeyCode is Keys.Up or Keys.Down or Keys.PageUp or Keys.PageDown or Keys.Home or Keys.End)
            {
                _userPickedRow = true;
            }
        };
    }

    private bool IsUserBusy() =>
        OwnedForms.Length > 0 ||
        _userPickedRow ||
        _rejectionReason.Text.Length > 0;

    private async void AutoRefresh_Tick(object? sender, EventArgs e)
    {
        if (_autoRefreshing || !_store.UsesDatabase || IsUserBusy()) return;

        _autoRefreshing = true;
        try
        {
            await _store.ReloadAsync();

            // Pengguna bisa saja mulai memilih baris selama data diunduh. Kalau begitu,
            // tabel tidak disentuh dan baru diperbarui pada putaran berikutnya.
            if (IsDisposed || IsUserBusy()) return;
            RefreshAllData();
        }
        catch (InvalidOperationException)
        {
            // Koneksi sedang bermasalah: diam saja dan coba lagi pada putaran berikutnya.
        }
        finally
        {
            _autoRefreshing = false;
        }
    }

    private Control BuildHeader()
    {
        var header = new Panel { Dock = DockStyle.Top, Height = 82, BackColor = UiTheme.PrimaryDark };
        header.Controls.Add(new Label
        {
            Text = "FoundIt",
            AutoSize = true,
            Location = new Point(28, 19),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 25, FontStyle.Bold)
        });

        var right = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 20, 20, 0),
            BackColor = Color.Transparent
        };
        right.Controls.Add(new Label
        {
            Text = $"Halo, {_currentUser.Name}  \u2022  {_currentUser.Role}  \u2022  {(_store.UsesDatabase ? "PostgreSQL" : "Data sementara")}",
            AutoSize = true,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 11),
            Margin = new Padding(0, 10, 16, 0)
        });

        if (_currentUser is Admin admin)
        {
            var manage = UiTheme.Button("Kelola Listing", false);
            manage.Click += (_, _) =>
            {
                using var form = new ManageListingForm(_store, admin);
                form.ShowDialog(this);
                RefreshAllData();
            };
            right.Controls.Add(manage);
        }

        var logout = UiTheme.Button("Keluar", false);
        logout.Margin = new Padding(8, 3, 0, 3);
        logout.Click += (_, _) => Close();
        right.Controls.Add(logout);

        header.Controls.Add(right);
        return header;
    }

    private TabPage BuildListingsTab()
    {
        var page = NewPage("Cari Listing");
        var top = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 64,
            Padding = new Padding(20, 13, 20, 8)
        };
        var searchButton = UiTheme.Button("Cari");
        searchButton.Click += (_, _) => RefreshListings();
        _search.KeyDown += (_, eventArgs) =>
        {
            if (eventArgs.KeyCode == Keys.Enter) RefreshListings();
        };
        var reloadListings = UiTheme.Button("Muat ulang", false);
        reloadListings.Click += (_, _) => ReloadFromServer();
        top.Controls.Add(_search);
        top.Controls.Add(searchButton);
        top.Controls.Add(reloadListings);
        page.Controls.Add(_listingGrid);
        page.Controls.Add(top);
        return page;
    }

    private TabPage BuildSubmitTab()
    {
        var page = NewPage("Buat Laporan");
        var form = new TableLayoutPanel
        {
            Dock = DockStyle.Left,
            Width = 500,
            AutoScroll = true,
            Padding = new Padding(32),
            ColumnCount = 1
        };
        form.Controls.Add(UiTheme.Heading("Laporkan barang"));

        _type.FormattingEnabled = true;
        _type.Format += (_, e) =>
        {
            if (e.ListItem is ReportType type) e.Value = FormKit.TypeText(type);
        };
        _type.DataSource = Enum.GetValues<ReportType>();
        _category.DataSource = _store.Categories.ToList();
        _category.DisplayMember = nameof(Category.Name);
        _category.ValueMember = nameof(Category.Id);

        AddField(form, "Jenis laporan", _type);
        AddField(form, "Kategori", _category);
        AddField(form, "Judul", _title);
        AddField(form, "Deskripsi", _description);
        AddField(form, "Lokasi kejadian", _location);
        AddField(form, "Tanggal kejadian", _incidentDate);

        var choose = UiTheme.Button("Pilih foto...", false);
        choose.Click += (_, _) => ChooseImage();
        var remove = UiTheme.Button("Hapus foto", false);
        remove.Click += (_, _) => ClearImage();
        var imageButtons = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight };
        imageButtons.Controls.Add(choose);
        imageButtons.Controls.Add(remove);
        var photoPanel = new FlowLayoutPanel {
            Dock = DockStyle.Left,
            Width = 320,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(0, 90, 0, 0)     // atur angka ini agar sejajar dengan form di kiri
        };
        photoPanel.Controls.Add(new Label {
            Text = "Foto barang (opsional)",
            AutoSize = true,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            Margin = new Padding(0, 8, 0, 5)
        });
        photoPanel.Controls.Add(imageButtons);
        photoPanel.Controls.Add(_preview);

        var submit = UiTheme.Button("Kirim laporan");
        submit.Margin = new Padding(0, 22, 0, 0);
        submit.Click += SubmitReport_Click;
        form.Controls.Add(submit);
        page.Controls.Add(photoPanel);
        page.Controls.Add(form);
        return page;
    }

    private TabPage BuildMyReportsTab()
    {
        var page = NewPage("Laporan Saya");
        var refresh = UiTheme.Button("Muat ulang", false);
        refresh.Dock = DockStyle.Top;
        refresh.Click += (_, _) => ReloadFromServer();
        page.Controls.Add(_myReportsGrid);
        page.Controls.Add(refresh);
        return page;
    }

    private TabPage BuildAdminTab(Admin admin)
    {
        var page = NewPage("Review Admin");
        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 66,
            Padding = new Padding(16, 12, 16, 8)
        };
        var approve = UiTheme.Button("Setujui");
        var reject = UiTheme.Button("Tolak", false);
        approve.Click += (_, _) => ReviewSelected(admin, approve: true);
        reject.Click += (_, _) => ReviewSelected(admin, approve: false);
        actions.Controls.Add(approve);
        actions.Controls.Add(_rejectionReason);
        actions.Controls.Add(reject);
        var reloadPending = UiTheme.Button("Muat ulang", false);
        reloadPending.Dock = DockStyle.Top;
        reloadPending.Click += (_, _) => ReloadFromServer();
        page.Controls.Add(_pendingGrid);
        page.Controls.Add(actions);
        page.Controls.Add(reloadPending);
        return page;
    }

    private async void SubmitReport_Click(object? sender, EventArgs e)
    {
        try
        {
            var request = new CreateReportRequest(
                (Guid)_category.SelectedValue,
                (ReportType)_type.SelectedItem!,
                _title.Text,
                _description.Text,
                _location.Text,
                DateOnly.FromDateTime(_incidentDate.Value),
                null,
                _imageData);

            await _store.SubmitReportAsync(_currentUser, request);
            MessageBox.Show("Laporan berhasil dikirim dan menunggu review admin.",
                "Berhasil", MessageBoxButtons.OK, MessageBoxIcon.Information);
            _title.Clear();
            _description.Clear();
            _location.Clear();
            ClearImage();
            RefreshAllData();
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            MessageBox.Show(exception.Message, "Laporan tidak valid",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ReviewSelected(Admin admin, bool approve)
    {
        if (_pendingGrid.CurrentRow?.Cells["Id"].Value is not Guid reportId)
        {
            MessageBox.Show("Pilih laporan terlebih dahulu.");
            return;
        }

        var report = _store.GetPendingReports().SingleOrDefault(item => item.Id == reportId);
        if (report is null) return;

        try
        {
            if (approve)
            {
                _store.Approve(admin, report);
            }
            else
            {
                _store.Reject(admin, report, _rejectionReason.Text);
                _rejectionReason.Clear();
            }

            RefreshAllData();
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            MessageBox.Show(exception.Message, "Review gagal",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OpenListingDetail(int rowIndex)
    {
        if (rowIndex < 0 || _listingGrid.Rows[rowIndex].Cells["Id"].Value is not Guid id) return;
        var listing = _store.GetListing(id);
        if (listing is null) return;

        using var form = new ListingDetailForm(_store, listing);
        form.ShowDialog(this);
    }

    private void OpenReportDetail(int rowIndex)
    {
        if (rowIndex < 0 || _myReportsGrid.Rows[rowIndex].Cells["Id"].Value is not Guid id) return;
        var report = _store.GetReport(id);
        if (report is null) return;

        using var form = new ReportDetailForm(_store, report);
        form.ShowDialog(this);
        RefreshAllData();
    }

    private void OpenReview(int rowIndex)
    {
        if (_currentUser is not Admin admin) return;
        if (rowIndex < 0 || _pendingGrid.Rows[rowIndex].Cells["Id"].Value is not Guid id) return;
        var report = _store.GetReport(id);
        if (report is null) return;

        using var form = new ReviewReportForm(_store, admin, report);
        form.ShowDialog(this);
        RefreshAllData();
    }

    // Ambil data terbaru dari database cloud, lalu tampilkan ulang semua tabel.
    private void ReloadFromServer()
    {
        var previousCursor = Cursor.Current;
        Cursor.Current = Cursors.WaitCursor;
        try
        {
            _store.Reload();
        }
        catch (InvalidOperationException exception)
        {
            MessageBox.Show(exception.Message, "Gagal memuat ulang",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        finally
        {
            Cursor.Current = previousCursor;
        }

        RefreshAllData();
    }

    private void RefreshAllData()
    {
        _userPickedRow = false;
        RefreshListings();
        RefreshMyReports();
        RefreshPendingReports();
    }

    private void RefreshListings()
    {
        _listingGrid.DataSource = _store.SearchListings(_search.Text).Select(listing => new
        {
            listing.Id,
            Jenis = FormKit.TypeText(listing.Report.Type),
            Pelapor = _store.GetUserName(listing.Report.UserId),
            Judul = listing.Title,
            Kategori = listing.Category.Name,
            Lokasi = listing.Location,
            Tanggal = listing.IncidentDate,
            Status = FormKit.ListingStatusText(listing.Status)
        }).ToList();
        HideIdColumn(_listingGrid);
        ClearGridSelection(_listingGrid);
    }

    private void RefreshMyReports()
    {
        _myReportsGrid.DataSource = _store.GetReportsFor(_currentUser).Select(report => new
        {
            report.Id,
            Jenis = FormKit.TypeText(report.Type),
            Judul = report.Title,
            Lokasi = report.Location,
            Tanggal = report.IncidentDate,
            Status = FormKit.ReportStatusText(report.Status),
            Alasan = report.RejectionReason
        }).ToList();
        HideIdColumn(_myReportsGrid);
        ClearGridSelection(_myReportsGrid);
    }

    private void RefreshPendingReports()
    {
        if (_currentUser is not Admin) return;
        _pendingGrid.DataSource = _store.GetPendingReports().Select(report => new
        {
            report.Id,
            Jenis = FormKit.TypeText(report.Type),
            Pelapor = _store.GetUserName(report.UserId),
            Judul = report.Title,
            Deskripsi = report.Description,
            Lokasi = report.Location,
            Tanggal = report.IncidentDate
        }).ToList();
        HideIdColumn(_pendingGrid);
        ClearGridSelection(_pendingGrid);
    }

    private static TabPage NewPage(string title) => new(title)
    {
        BackColor = UiTheme.Background,
        Padding = new Padding(10)
    };

    private static void AddField(TableLayoutPanel form, string label, Control input)
    {
        form.Controls.Add(new Label
        {
            Text = label,
            AutoSize = true,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            Margin = new Padding(0, 8, 0, 5)
        });
        form.Controls.Add(input);
    }

    // DataGridView otomatis memilih baris pertama setelah diisi. Dikosongkan agar baris hanya
    // terpilih kalau pengguna memang mengkliknya.
    private static void ClearGridSelection(DataGridView grid)
    {
        grid.CurrentCell = null;
        grid.ClearSelection();
    }

    private static void HideIdColumn(DataGridView grid)
    {
        if (grid.Columns.Contains("Id")) grid.Columns["Id"].Visible = false;
    }

    private void ChooseImage() {
        using var dialog = new OpenFileDialog {
            Title = "Pilih foto barang",
            Filter = "Gambar (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try {
            _imageData = ImageHelper.PrepareForUpload(dialog.FileName);
            _preview.Image = ImageHelper.FromBytes(_imageData);
        }
        catch (Exception exception) when (exception is IOException or OutOfMemoryException or ArgumentException) {
            // OutOfMemoryException = file bukan gambar yang valid (perilaku bawaan System.Drawing)
            MessageBox.Show("File tidak dapat dibuka sebagai gambar.\n\n" + exception.Message,
                "Gambar tidak valid", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ClearImage() {
        _imageData = null;
        _preview.Image = null;
    }
}
