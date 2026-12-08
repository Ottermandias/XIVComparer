using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace XIVComparer;

public sealed class Configuration
{
    public int    Version     = 1;
    public string DataPathOld = string.Empty;
    public string DataPathNew = string.Empty;
    public string OutputPath  = string.Empty;

    public bool FlatMode         = true;
    public bool LogMissingFiles  = false;
    public bool LogEqualFiles    = true;
    public bool LogExportedFiles = true;

    [JsonObjectCreationHandling(JsonObjectCreationHandling.Populate)]
    public readonly HashSet<string> Files = [];
}
