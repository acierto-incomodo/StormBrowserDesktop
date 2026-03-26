using System;
using System.IO;
using System.Net;
using System.Text.Json;
using System.IO.Compression;
using System.Diagnostics;

class Program
{
    // Cambia a la versión actual de tu navegador
    static string currentVersion = "1.0.0";

    // Repo de GitHub
    static string repo = "acierto-incomodo/StormBrowserDesktop";

    // Carpeta temporal y de actualización
    static string updateFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "StormBrowserDesktop"
    );

    // Carpeta donde está instalado el navegador
    static string browserFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
        "StormBrowserDesktop"
    );

    // Nombre del ejecutable del navegador
    static string browserExe = "StormBrowserDesktop.exe";

    static void Main(string[] args)
    {
        Console.WriteLine("Buscando actualizaciones...");

        Directory.CreateDirectory(updateFolder);

        try
        {
            string url = $"https://api.github.com/repos/{repo}/releases/latest";

            using (WebClient wc = new WebClient())
            {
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

                        DownloadAndInstall(downloadUrl, latestVersion);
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

    static void DownloadAndInstall(string url, string latestVersion)
    {
        string zipPath = Path.Combine(updateFolder, "update.zip");
        string jsonPath = Path.Combine(updateFolder, "update_available.json");

        // 1️⃣ Descargar zip
        Console.WriteLine("Descargando actualización...");
        using (WebClient wc = new WebClient())
        {
            wc.Headers.Add("User-Agent", "StormBrowserUpdater");
            wc.DownloadFile(url, zipPath);
        }
        Console.WriteLine("Descarga completada.");

        // 2️⃣ Crear JSON para el navegador
        var updateInfo = new
        {
            version = latestVersion,
            zip_path = zipPath
        };
        string jsonString = JsonSerializer.Serialize(updateInfo, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(jsonPath, jsonString);
        Console.WriteLine($"Archivo {jsonPath} creado para notificación en el navegador.");

        // 3️⃣ Cerrar navegador si está abierto
        foreach (var proc in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(browserExe)))
        {
            Console.WriteLine("Cerrando navegador...");
            proc.Kill();
            proc.WaitForExit();
        }

        // 4️⃣ Descomprimir zip
        string tempExtract = Path.Combine(updateFolder, "temp");
        if (Directory.Exists(tempExtract)) Directory.Delete(tempExtract, true);
        Directory.CreateDirectory(tempExtract);

        Console.WriteLine("Descomprimiendo actualización...");
        ZipFile.ExtractToDirectory(zipPath, tempExtract);
        Console.WriteLine("Descompresión completa.");

        // 5️⃣ Reemplazar archivos en la carpeta del navegador
        CopyAll(new DirectoryInfo(tempExtract), new DirectoryInfo(browserFolder));
        Console.WriteLine("Archivos reemplazados correctamente.");

        // 6️⃣ Limpiar temporal
        Directory.Delete(tempExtract, true);
        File.Delete(zipPath);

        // 7️⃣ Reiniciar navegador
        string browserExePath = Path.Combine(browserFolder, browserExe);
        if (File.Exists(browserExePath))
        {
            Console.WriteLine("Reiniciando navegador...");
            Process.Start(browserExePath);
        }

        Console.WriteLine("Actualización completada con éxito.");
    }

    // Función para copiar todo recursivamente y reemplazar
    static void CopyAll(DirectoryInfo source, DirectoryInfo target)
    {
        foreach (DirectoryInfo dir in source.GetDirectories())
        {
            DirectoryInfo targetSubDir = target.CreateSubdirectory(dir.Name);
            CopyAll(dir, targetSubDir);
        }

        foreach (FileInfo file in source.GetFiles())
        {
            string targetFilePath = Path.Combine(target.FullName, file.Name);
            file.CopyTo(targetFilePath, true); // true = sobrescribir
        }
    }
}