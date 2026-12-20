using Microsoft.Data.Sqlite;
using System.Data;

namespace ParkManager;

public sealed class MainForm : Form
{
    private readonly VehicleRepository vehicles;
    private readonly SpaceRepository spaces;
    private readonly SessionRepository sessions;
    private readonly ParkingService parking;
    private readonly DataGridView vehicleGrid = Grid();
    private readonly DataGridView spaceGrid = Grid();
    private readonly DataGridView activeGrid = Grid();
    private readonly DataGridView historyGrid = Grid();
    private readonly TextBox registration = new() { Width = 140, MaxLength = 20 };
    private readonly ComboBox type = new() { Width = 115, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox number = new() { Width = 90, MaxLength = 12 };
    private readonly ComboBox vehicleChoice = new() { Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox spaceChoice = new() { Width = 100, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly NumericUpDown rate = new() { DecimalPlaces = 2, Minimum = 0.01m, Maximum = 1000m, Width = 100 };
    private readonly Label status = new() { AutoSize = true, Padding = new Padding(12, 8, 0, 0) };
    private bool refreshing;

    public MainForm(Database db)
    {
        vehicles = new VehicleRepository(db);
        spaces = new SpaceRepository(db);
        sessions = new SessionRepository(db);
        parking = new ParkingService(sessions);
        Text = "ParkManager - obsługa parkingu";
        ClientSize = new Size(1080, 620);
        MinimumSize = new Size(970, 500);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10);
        type.Items.AddRange(new object[] { "Samochód", "Motocykl", "Bus" });
        type.SelectedIndex = 0;
        var tabs = new TabControl { Dock = DockStyle.Fill };
        Controls.Add(tabs);
        tabs.TabPages.Add(Page("Wjazd / wyjazd", activeGrid,
            Bar(LabelFor("Pojazd:"), vehicleChoice, LabelFor("Miejsce:"), spaceChoice,
                ButtonFor("Zarejestruj wjazd", () => parking.Enter(
                    vehicleChoice.SelectedItem as Vehicle ?? throw new InvalidOperationException("Wybierz pojazd."),
                    spaceChoice.SelectedItem as ParkingSpace ?? throw new InvalidOperationException("Wybierz wolne miejsce."))),
                ButtonFor("Zarejestruj wyjazd", () =>
                {
                    decimal fee = parking.Leave(SelectedId(activeGrid));
                    MessageBox.Show($"Opłata: {fee:F2} zł", "Wyjazd");
                }), status)));
        tabs.TabPages.Add(Page("Pojazdy", vehicleGrid,
            Bar(LabelFor("Numer:"), registration, LabelFor("Typ:"), type,
                ButtonFor("Dodaj", () => vehicles.Add(Vehicle.Create(0, registration.Text, type.Text))),
                ButtonFor("Zapisz zmiany", () => vehicles.Update(Vehicle.Create(SelectedId(vehicleGrid), registration.Text, type.Text))),
                ButtonFor("Usuń", () => { if (ConfirmDelete()) vehicles.Delete(SelectedId(vehicleGrid)); }))));
        tabs.TabPages.Add(Page("Miejsca", spaceGrid,
            Bar(LabelFor("Numer miejsca:"), number,
                ButtonFor("Dodaj", () => spaces.Add(new ParkingSpace(0, number.Text))),
                ButtonFor("Zapisz zmiany", () => spaces.Update(new ParkingSpace(SelectedId(spaceGrid), number.Text))),
                ButtonFor("Usuń", () => { if (ConfirmDelete()) spaces.Delete(SelectedId(spaceGrid)); }))));
        var tariffPage = new TabPage("Taryfa");
        var tariffPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(12), WrapContents = false };
        tariffPanel.Controls.Add(Bar(LabelFor("Stawka bazowa (zł/h):"), rate, ButtonFor("Zapisz", () => sessions.SaveTariff(new Tariff(rate.Value)))));
        tariffPanel.Controls.Add(new Label { AutoSize = true, Text = "Samochód: 100% stawki. Motocykl: 50%. Bus: 150%.\nOpłata za każdą rozpoczętą godzinę. Zmiana taryfy dotyczy nowych postojów.", Padding = new Padding(8) });
        tariffPage.Controls.Add(tariffPanel);
        tabs.TabPages.Add(tariffPage);
        tabs.TabPages.Add(Page("Historia", historyGrid));
        vehicleGrid.CurrentCellChanged += (_, _) =>
        {
            if (refreshing || vehicleGrid.CurrentRow == null) return;
            registration.Text = Convert.ToString(vehicleGrid.CurrentRow.Cells[1].Value) ?? "";
            type.SelectedItem = Convert.ToString(vehicleGrid.CurrentRow.Cells[2].Value);
        };
        spaceGrid.CurrentCellChanged += (_, _) =>
        {
            if (!refreshing && spaceGrid.CurrentRow != null)
                number.Text = Convert.ToString(spaceGrid.CurrentRow.Cells[1].Value) ?? "";
        };
        RefreshData();
    }

    private static DataGridView Grid() => new()
    {
        Dock = DockStyle.Fill, BindingContext = new BindingContext(), AutoGenerateColumns = false, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false,
        RowHeadersVisible = false, BackgroundColor = SystemColors.Window
    };
    private static Label LabelFor(string text) => new() { AutoSize = true, Text = text, Padding = new Padding(0, 7, 0, 0) };
    private static FlowLayoutPanel Bar(params Control[] controls)
    {
        var panel = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(8), WrapContents = true };
        panel.Controls.AddRange(controls);
        return panel;
    }
    private static TabPage Page(string title, DataGridView grid, Control? bar = null)
    {
        var page = new TabPage(title) { Padding = new Padding(6) };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        if (bar != null) layout.Controls.Add(bar, 0, 0);
        layout.Controls.Add(grid, 0, 1);
        page.Controls.Add(layout);
        return page;
    }
    private Button ButtonFor(string text, Action action)
    {
        var button = new Button { Text = text, AutoSize = true, Padding = new Padding(3), Height = 32 };
        button.Click += (_, _) => Run(action);
        return button;
    }
    private static bool ConfirmDelete() => MessageBox.Show("Usunąć wybrany rekord?", "Potwierdzenie", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
    private static int SelectedId(DataGridView grid) => grid.SelectedRows.Count == 1
        ? Convert.ToInt32(grid.SelectedRows[0].Cells[0].Value)
        : throw new InvalidOperationException("Zaznacz rekord w tabeli.");
    private void Run(Action action)
    {
        try { action(); RefreshData(); }
        catch (SqliteException ex)
        {
            string message = ex.SqliteExtendedErrorCode switch
            {
                2067 => "Taki numer już istnieje lub pojazd/miejsce jest zajęte.",
                787 or 1811 => "Nie można usunąć rekordu powiązanego z historią postojów.",
                _ => ex.Message
            };
            MessageBox.Show(message, "Błąd bazy danych", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }
    private static void Bind(DataGridView grid, DataTable data)
    {
        grid.DataSource = null;
        grid.Columns.Clear();
        foreach (DataColumn column in data.Columns)
        {
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = column.ColumnName,
                HeaderText = column.ColumnName,
                DataPropertyName = column.ColumnName,
                Visible = column.Ordinal != 0,
                DefaultCellStyle = new DataGridViewCellStyle { NullValue = "" }
            });
        }
        grid.DataSource = data;
        grid.ClearSelection();
        grid.CurrentCell = null;
    }
    private void RefreshData()
    {
        refreshing = true;
        try
        {
            Bind(vehicleGrid, vehicles.All());
            var allSpaces = spaces.All();
            Bind(spaceGrid, allSpaces);
            Bind(activeGrid, sessions.List(true));
            Bind(historyGrid, sessions.List(false));
            vehicleChoice.DataSource = vehicles.Available();
            spaceChoice.DataSource = spaces.Available();
            vehicleChoice.SelectedIndex = -1;
            spaceChoice.SelectedIndex = -1;
            rate.Value = sessions.GetTariff().HourlyRate;
            registration.Clear(); number.Clear(); type.SelectedIndex = 0;
            status.Text = $"Wolne: {spaceChoice.Items.Count}/{allSpaces.Rows.Count}";
        }
        finally { refreshing = false; }
    }
}
