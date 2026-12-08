// Run by AnyLazerVersion.targets after every compile: `dotnet run --file tools/ClearReferenceVersions.cs -- <dll>`.
// Sets the version of each non-.NET assembly the DLL references (osu.Game, osu.Framework, ...) to 0.0.0.0.
// See AnyLazerVersion.targets for why.
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

string path = args[0];
byte[] image = File.ReadAllBytes(path);
var cleared = new List<string>();

using (var pe = new PEReader(new MemoryStream(image)))
{
    var metadata = pe.GetMetadataReader();
    int table = pe.PEHeaders.MetadataStartOffset + metadata.GetTableMetadataOffset(TableIndex.AssemblyRef);
    int rowSize = metadata.GetTableRowSize(TableIndex.AssemblyRef);

    foreach (var handle in metadata.AssemblyReferences)
    {
        var reference = metadata.GetAssemblyReference(handle);
        string name = metadata.GetString(reference.Name);

        if (name is "netstandard" or "mscorlib" || name.StartsWith("System", StringComparison.Ordinal) || name.StartsWith("Microsoft", StringComparison.Ordinal))
            continue;

        // An AssemblyRef row starts with the version: major, minor, build, revision, 2 bytes each.
        Array.Clear(image, table + (MetadataTokens.GetRowNumber(handle) - 1) * rowSize, 8);
        cleared.Add($"{name} {reference.Version}");
    }
}

File.WriteAllBytes(path, image);
Console.WriteLine($"{Path.GetFileName(path)}: references to any version of {string.Join(", ", cleared)}");
