namespace PIEP.DAL.Storage;

public class JsonStorageOptions
{
    public string AppDataPath { get; set; } = string.Empty;

    public string GetFilePath(string fileName) => Path.Combine(AppDataPath, fileName);
}
