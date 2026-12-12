namespace IntegrityGuard.Desktop.Services;

public interface IFolderExplorerService
{
    void OpenFolder(string folderPath);

    void RevealFile(string filePath);

    void OpenFile(string filePath);
}
