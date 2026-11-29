using FoundIt.Data;
using FoundIt.Desktop.Forms;

namespace FoundIt.Desktop;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        var store = CreateStore();
        if (store is null)
        {
            return;
        }

        Application.Run(new LoginForm(store));
    }

    // Aplikasi wajib memakai database PostgreSQL di server (cloud).
    // Kalau connection string kosong atau database tidak bisa dihubungi, aplikasi berhenti
    // dengan pesan jelas dan tidak diam-diam memakai data sementara di memori.
    private static InMemoryAppStore? CreateStore()
    {
        var connectionString = DatabaseSettings.GetConnectionString();
        if (connectionString is null)
        {
            MessageBox.Show(
                "Connection string database belum diatur.\n\n" +
                "Isi ConnectionString di appsettings.json (satu folder dengan FoundIt.Desktop.exe), " +
                "atau set environment variable FOUNDIT_DB.",
                "FoundIt", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return null;
        }

        try
        {
            var database = new FoundItDatabase(connectionString);
            database.EnsureCreated();
            return new InMemoryAppStore(database);
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                "Tidak bisa terhubung ke database PostgreSQL.\n" +
                "Periksa koneksi internet dan ConnectionString di appsettings.json.\n\n" +
                exception.Message,
                "FoundIt", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return null;
        }
    }
}
