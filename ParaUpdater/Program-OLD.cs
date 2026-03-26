using System;
using System.IO;
using System.Net;
using System.Text.Json;
using System.Diagnostics;

class Program
{
    // Cambia esta versión según la que tenga tu navegador actual
    static string currentVersion = "1.0.0";

    // Repo de GitHub
    static string repo = "acierto-incomodo/StormBrowserDesktop";

    // Carpeta donde guardar archivos temporales y json
    static string updateFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "StormBrowserDesktop"
    );

    static void Main(string[] args)
    {
        Console.WriteLine("Buscando actualizaciones...");

        // Asegurarse de que exista la carpeta
        Directory.CreateDirectory(updateFolder);

        try
        {
            string url = $"https://api.github.com/repos/{repo}/releases/latest";

            using (WebClient wc = new WebClient())
            {
                // GitHub pide User-Agent
                wc.Headers.Add("User-Agent", "StormBrowserUpdater");

                string json = wc.DownloadString(url);

                using (JsonDocument doc = JsonDocument.Parse(json))
                {
                    string latestVersion = doc.RootElement.GetProperty("tag_name").GetString();

                    if (latestVersion != currentVersion)
                    {
                        Console.WriteLine($"Nueva versión encontrada: {latestVersion}");

                        string downloadUrl = doc.RootElement
                            .GetProperty("assets")[0]
                            .GetProperty("browser_download_url")
                            .GetString();

                        DownloadUpdate(downloadUrl, latestVersion);
                    }
                    else
                    {
                        Console.WriteLine("Ya estás en la última versión.");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error al comprobar actualizaciones: " + ex.Message);
        }

        Console.WriteLine("Presiona cualquier tecla para salir...");
        Console.ReadKey();
    }

    static void DownloadUpdate(string url, string latestVersion)
    {
        string zipPath = Path.Combine(updateFolder, "update.zip");
        string jsonPath = Path.Combine(updateFolder, "update_available.json");

        Console.WriteLine("Descargando update...");

        using (WebClient wc = new WebClient())
        {
            wc.Headers.Add("User-Agent", "StormBrowserUpdater");
            wc.DownloadFile(url, zipPath);
        }

        Console.WriteLine("Descarga completada.");

        // Crear JSON que indica al navegador que hay update
        var updateInfo = new
        {
            version = latestVersion,
            zip_path = zipPath
        };

        string jsonString = JsonSerializer.Serialize(updateInfo, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(jsonPath, jsonString);

        Console.WriteLine($"Archivo {jsonPath} creado para notificación en el navegador.");
    }
}