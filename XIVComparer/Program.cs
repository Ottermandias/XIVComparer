using System;
using System.CommandLine;
using System.IO;
using System.Reflection;
using System.Text.Json;

namespace XIVComparer;

internal class Program
{
    private static readonly string ConfigPath = Path.Combine(Path.GetDirectoryName(Assembly.GetEntryAssembly()!.Location)!, "xivcomparer.json");

    private static readonly JsonSerializerOptions Options = new()
    {
        AllowTrailingCommas  = true,
        IgnoreReadOnlyFields = false,
        IncludeFields        = true,
        WriteIndented        = true,
    };

    private static Configuration LoadConfig()
    {
        if (!File.Exists(ConfigPath))
            return new Configuration();

        using var file = File.OpenRead(ConfigPath);
        return JsonSerializer.Deserialize<Configuration>(file, Options) ?? new Configuration();
    }

    private static void SaveConfig(Configuration config)
    {
        try
        {
            using var file = File.Open(ConfigPath, FileMode.Create);
            JsonSerializer.Serialize(file, config, Options);
        }
        catch
        {
            Console.Error.WriteLine($"Could not save configuration to {ConfigPath}.");
        }
    }

    private static int Main(string[] args)
    {
        Console.SetError(Console.Out);
        var config = LoadConfig();
        Option<string> oldPathOption = new("--data", "-d")
        {
            Description =
                "The path to the old game data directory. This should point to a 'game/sqpack' folder. This can also be read from the config file. ",
            Required = true,
            DefaultValueFactory = r =>
            {
                if (config.DataPathOld.Length is 0)
                    r.AddError("The data path may not be empty.");

                return config.DataPathOld;
            },
        };
        Option<string> newPathOption = new("--new", "-n")
        {
            Description =
                "The path to the new game data directory. This should point to a 'game/sqpack' folder. If this is not set, the tool is run in dump mode.",
        };
        Option<string> outputOption = new("--output", "-o")
        {
            Description =
                "The path dumped or collected files are written to. If this is unset, they are put into '[executable location]/output'.",
        };
        Option<bool> flatMode = new("--flat", "-f")
        {
            Description =
                "If this is true [default], files are written in the output directory flat, transforming their directory structure to '_'.",
        };

        Option<string[]> files = new("--add", "-a")
        {
            AllowMultipleArgumentsPerToken = true,
            Description                    = "Add these files to the compared files currently stored.",
        };

        Option<string[]> generate = new("--generate", "-g")
        {
            AllowMultipleArgumentsPerToken = true,
            Description                    = "Generate these groups of filenames. Currently only supports 'face'.",
        };
        generate.AcceptOnlyFromAmong("face");

        var command = new RootCommand("Utility to compare changes in files across FFXIV versions.");
        command.Options.Add(oldPathOption);
        command.Options.Add(newPathOption);
        command.Options.Add(outputOption);
        command.Options.Add(flatMode);
        command.Options.Add(files);
        command.Options.Add(generate);

        if (args.Length is 0 && config.DataPathOld.Length is 0)
        {
            command.Parse(["--help"]).Invoke();
            Console.ReadKey(true);
            return 0;
        }

        var result = command.Parse(args);

        if (result.Errors.Count is not 0)
        {
            foreach (var error in result.Errors)
                Console.Error.WriteLine(error.Message);
            Console.ReadKey(true);
            return 1;
        }

        if (result.GetValue(oldPathOption) is { } oldPath)
            config.DataPathOld = oldPath;
        if (result.GetValue(newPathOption) is { } newPath)
            config.DataPathNew = newPath;
        if (result.GetValue(outputOption) is { } output)
            config.OutputPath = output;
        if (result.GetResult(flatMode) is { Implicit: false } o)
            config.FlatMode = o.GetValueOrDefault<bool>();
        if (result.GetValue(files) is { } addedFiles)
            config.Files.UnionWith(addedFiles);
        if (result.GetValue(generate) is { } generated)
            if (generated.Contains("face"))
                config.Files.UnionWith(PathGenerator.GenerateFaceFiles());
        SaveConfig(config);
        var comparer = new FileComparer(config);
        comparer.Extract();
        Console.ReadKey(true);
        return 0;
    }
}
