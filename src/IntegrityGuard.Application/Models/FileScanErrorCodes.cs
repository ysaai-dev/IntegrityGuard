namespace IntegrityGuard.Application.Models;

public static class FileScanErrorCodes
{
    public const string AccessDenied = "ACCESS_DENIED";
    public const string FileLocked = "FILE_LOCKED";
    public const string FileNotFound = "FILE_NOT_FOUND";
    public const string DirectoryNotFound = "DIRECTORY_NOT_FOUND";
    public const string IoError = "IO_ERROR";
    public const string PathEscape = "PATH_ESCAPE";
    public const string UnsupportedPath = "UNSUPPORTED_PATH";
    public const string MetadataError = "METADATA_ERROR";
}
