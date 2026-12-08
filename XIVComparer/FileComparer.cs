using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using Lumina;
using Lumina.Data;
using Luna;

namespace XIVComparer;

public sealed class FileComparer(Configuration config)
{
    private static readonly LuminaOptions Options = new()
    {
        CacheFileResources           = true,
        PanicOnSheetChecksumMismatch = false,
        DefaultExcelLanguage         = Language.English,
    };

    private GameData? _oldData;
    private GameData? _newData;
    private string    _output = string.Empty;

    private void SetupGameData()
    {
        if (config.DataPathOld.Length is 0)
        {
            if (config.DataPathNew.Length is 0)
                throw new Exception("Both data paths are empty.");

            var stopwatch = Stopwatch.StartNew();
            _oldData = new GameData(config.DataPathNew, Options);
            Console.WriteLine($"Only new data directory set to {config.DataPathNew}, running in dump mode ({stopwatch.Human()}).");
            _newData = null;
        }
        else
        {
            var stopwatch = Stopwatch.StartNew();
            _oldData = new GameData(config.DataPathOld, Options);
            if (config.DataPathNew.Length > 0)
            {
                Console.WriteLine($"Set old data directory to {config.DataPathOld} ({stopwatch.Human()}).");
                try
                {
                    stopwatch.Restart();
                    _newData = new GameData(config.DataPathNew, Options);
                    Console.WriteLine($"Set new data directory to {config.DataPathNew} ({stopwatch.Human()}).");
                }
                catch
                {
                    Console.Error.WriteLine($"Failed to read game data at new data directory {_newData}, running in dump mode.");
                    _newData = null;
                }
            }
            else
            {
                Console.WriteLine($"Only old data directory set to {config.DataPathOld}, running in dump mode ({stopwatch.Human()}).");
            }
        }
    }

    private void SetupOutputDirectory()
    {
        var stopwatch = Stopwatch.StartNew();
        _output = config.OutputPath.Length > 0 ? config.OutputPath : Path.Combine(Assembly.GetEntryAssembly()!.Location, "output");
        try
        {
            Directory.CreateDirectory(_output);
            Console.WriteLine($"Set output directory to {_output} ({stopwatch.Human()}).");
        }
        catch
        {
            Console.Error.WriteLine($"Could not create output directory at {_output}.");
            throw;
        }
    }

    public void Extract()
    {
        if (config.Files.Count is 0)
        {
            Console.WriteLine("No files to compare or dump.");
            return;
        }

        SetupGameData();
        SetupOutputDirectory();
        if (_newData is null)
            Parallel.ForEach(config.Files, DumpFiles);
        else
            Parallel.ForEach(config.Files, CompareFiles);
    }

    private void DumpFiles(string filePath)
    {
        var stopwatch = Stopwatch.StartNew();
        var file      = _oldData!.GetFile(filePath);
        if (file is null)
        {
            if (config.LogMissingFiles)
                Console.WriteLine($"Failed to export {filePath}: Does not exist.");
        }
        else
        {
            if (GetFileName(filePath) is not { } fullPath)
                return;

            try
            {
                File.WriteAllBytes(fullPath, file.DataSpan);
                if (config.LogExportedFiles)
                    Console.WriteLine(
                        $"Exported {filePath} ({FormattingFunctions.HumanReadableSize(file.DataSpan.Length)}, {stopwatch.Human()}).");
            }
            catch
            {
                Console.Error.WriteLine($"Failed to write file to {fullPath}.");
            }
        }
    }

    private void CompareFiles(string filePath)
    {
        var stopwatch = Stopwatch.StartNew();
        var oldFile   = _oldData!.GetFile(filePath);
        var newFile   = _newData!.GetFile(filePath);

        if (oldFile is null && newFile is null)
        {
            if (config.LogMissingFiles)
                Console.WriteLine($"{filePath} does not exist in either game version.");
            return;
        }

        var oldSpan = oldFile is null ? [] : oldFile.DataSpan;
        var newSpan = newFile is null ? [] : newFile.DataSpan;

        if (oldSpan.SequenceEqual(newSpan))
        {
            if (config.LogEqualFiles)
                Console.WriteLine(
                    $"{filePath} is the same in both versions ({FormattingFunctions.HumanReadableSize(oldSpan.Length)}, {stopwatch.Human()}).");
            return;
        }

        if (GetFileName(filePath) is not { } fullPath)
            return;

        var oldFileName = fullPath.AppendBeforeExtension(oldFile is null ? "_old_missing" : "_old");
        var newFileName = fullPath.AppendBeforeExtension(newFile is null ? "_new_missing" : "_new");
        try
        {
            File.WriteAllBytes(oldFileName, oldFile is null ? [] : oldFile.DataSpan);
            File.WriteAllBytes(newFileName, newFile is null ? [] : newFile.DataSpan);
            if (config.LogExportedFiles)
                Console.WriteLine(
                    $"Exported two different versions of {filePath} ({FormattingFunctions.HumanReadableSize(oldSpan.Length)}, {FormattingFunctions.HumanReadableSize(newSpan.Length)}, {stopwatch.Human()}).");
        }
        catch
        {
            Console.Error.WriteLine("Failed to write files.");
        }
    }

    private string? GetFileName(string filePath)
    {
        if (config.FlatMode)
        {
            var path = filePath.Replace(Path.DirectorySeparatorChar, '_').Replace(Path.AltDirectorySeparatorChar, '_');
            path = Path.Combine(_output, path);
            return path;
        }
        else
        {
            var path = Path.Combine(_output, filePath);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            }
            catch
            {
                Console.Error.WriteLine($"Unable to write {filePath}, could not create intermediate directories.");
                return null;
            }

            return path;
        }
    }
}
