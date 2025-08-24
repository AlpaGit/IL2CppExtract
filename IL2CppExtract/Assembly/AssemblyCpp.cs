using System.Text.RegularExpressions;
using IL2CppExtract.Assembly.IL2Cpp;
using IL2CppExtract.Metadata.IL2Cpp;

namespace IL2CppExtract.Assembly;

public partial class AssemblyCpp
{
    [GeneratedRegex(@"[^A-Za-z0-9_\-\.()]")]
    private static partial Regex AssemblyNameRegex();

    private static string GetStringSafe(IDictionary<int, string> dict, int index)
    {
        return (index >= 0 && index != 0xFFFF && dict.TryGetValue(index, out var s)) ? s : string.Empty;
    }

    public ImageDefinition Image { get; }
    public string ShortName { get; }
    public string Name { get; }
    public string Culture { get; }
    public string Version { get; }
    public string FullName { get; }
    public AssemblyDefinition Definition { get; }
    public CodeGenModule Module { get; private set; }
    public List<AssemblyCppType> Types { get; } = new();
    public AssemblyFile Package { get; }
    public AssemblyCpp(AssemblyFile file, int imageIndex)
    {
        if (file == null) throw new ArgumentNullException(nameof(file));

        Package = file;
        Image = file.Metadata.Images[imageIndex];

        ShortName = GetStringSafe(file.Metadata.Strings, Image.NameIndex);
        Definition = file.Metadata.Assemblies[Image.AssemblyIndex];
        var nameDef = Definition.Name;

        var rawName = GetStringSafe(file.Metadata.Strings, nameDef.NameIndex);
        Name = AssemblyNameRegex().Replace(rawName, "");

        Culture = GetStringSafe(file.Metadata.Strings, nameDef.CultureIndex);
        if (string.IsNullOrEmpty(Culture))
            Culture = "neutral";

        var pkt = Convert.ToHexString(nameDef.PublicKeyToken ?? Array.Empty<byte>());
        if (pkt == "0000000000000000")
            pkt = "null";

        Version = $"{nameDef.Major}.{nameDef.Minor}.{nameDef.Build}.{nameDef.Revision}";
        FullName = $"{Name}, Version={Version}, Culture={Culture}, PublicKeyToken={pkt.ToLower()}";

        if (!file.Modules.TryGetValue(ShortName, out var module))
            throw new Exception($"CodeGenModule introuvable pour l'image '{ShortName}' (index {Image.NameIndex}).");
        Module = module;

        for (var t = Image.TypeStart; t < Image.TypeStart + Image.TypeCount; t++)
        {
            try
            {
                var type = new AssemblyCppType(this, t);
                if (type.Name != "<Module>")
                    Types.Add(type);
            }
            catch (KeyNotFoundException)
            {
                continue;
            }
        }
    }
}