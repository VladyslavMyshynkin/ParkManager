namespace ParkManager;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        try
        {
            var database = new Database();
            database.Initialize();
            Application.Run(new MainForm(database));
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Błąd uruchomienia", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
