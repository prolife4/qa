using Microsoft.AspNetCore.Components.Forms;

public class UploadService
{
    private readonly IWebHostEnvironment _environment;

    public UploadService(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public async Task<string?> UploadFileAsync(IBrowserFile file, string targetDirectory)
    {
        try
        {
            var uploadsPath = Path.Combine(_environment.ContentRootPath, targetDirectory);
            Directory.CreateDirectory(uploadsPath);

            var fileName = SanitizeFileName(file.Name);
            var filePath = Path.Combine(uploadsPath, fileName);

            await using var fileStream = new FileStream(filePath, FileMode.Create);
            await file.OpenReadStream(maxAllowedSize: 100 * 1024 * 1024).CopyToAsync(fileStream);

            return fileName;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error uploading file: {ex.Message}");
            return null;
        }
    }

    public async Task<bool> DownloadAndSaveFileAsync(string url, string targetDirectory, string fileName)
    {
        try
        {
            var client = new HttpClient();
            var response = await client.GetAsync(url);
            
            if (!response.IsSuccessStatusCode)
                return false;

            var uploadsPath = Path.Combine(_environment.ContentRootPath, targetDirectory);
            Directory.CreateDirectory(uploadsPath);

            var filePath = Path.Combine(uploadsPath, fileName);
            
            await using var fileStream = new FileStream(filePath, FileMode.Create);
            await response.Content.CopyToAsync(fileStream);

            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error downloading file: {ex.Message}");
            return false;
        }
    }

    public async Task<bool> DownloadAndExtractZipAsync(string url, string targetDirectory)
    {
        try
        {
            var client = new HttpClient();
            var response = await client.GetAsync(url);
            
            if (!response.IsSuccessStatusCode)
                return false;

            var tempPath = Path.GetTempFileName();
            
            await using (var fileStream = new FileStream(tempPath, FileMode.Create))
            {
                await response.Content.CopyToAsync(fileStream);
            }

            var extractPath = Path.Combine(_environment.ContentRootPath, targetDirectory);
            Directory.CreateDirectory(extractPath);

            System.IO.Compression.ZipFile.ExtractToDirectory(tempPath, extractPath, overwriteFiles: true);
            
            File.Delete(tempPath);

            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error downloading and extracting zip: {ex.Message}");
            return false;
        }
    }

    public async Task<bool> UploadAndExtractZipAsync(IBrowserFile file, string targetDirectory)
    {
        try
        {
            var tempPath = Path.GetTempFileName();
            
            await using (var fileStream = new FileStream(tempPath, FileMode.Create))
            {
                await file.OpenReadStream(maxAllowedSize: 100 * 1024 * 1024).CopyToAsync(fileStream);
            }

            var extractPath = Path.Combine(_environment.ContentRootPath, targetDirectory);
            Directory.CreateDirectory(extractPath);

            System.IO.Compression.ZipFile.ExtractToDirectory(tempPath, extractPath, overwriteFiles: true);
            
            File.Delete(tempPath);

            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error uploading and extracting zip: {ex.Message}");
            return false;
        }
    }

    private static string SanitizeFileName(string fileName)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        return string.Join("_", fileName.Split(invalidChars, StringSplitOptions.RemoveEmptyEntries));
    }

    public bool FileExists(string fileName, string targetDirectory)
    {
        var filePath = Path.Combine(_environment.ContentRootPath, targetDirectory, fileName);
        return File.Exists(filePath);
    }

    public bool DirectoryExists(string targetDirectory)
    {
        var dirPath = Path.Combine(_environment.ContentRootPath, targetDirectory);
        return Directory.Exists(dirPath);
    }
}