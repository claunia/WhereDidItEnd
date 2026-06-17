using System.Buffers.Binary;
using WhereDidItEnd.Plugins;

namespace WhereDidItEnd.Plugins.Executables.MachO;

public sealed class MachOPlugin : IPlugin
{
    public string Name => "Mach-O Plugin";

    public Guid UniqueId => new("550e8400-e29b-41d4-a716-446655440024");

    public async Task<PluginAnalysisResult?> AnalyzeAsync(string filePath, CancellationToken cancellationToken)
    {
        try
        {
            byte[] magic = new byte[4];

            await using(FileStream fs = File.OpenRead(filePath))
            {
                if(await fs.ReadAsync(magic, cancellationToken) != magic.Length) return null;
            }

            uint header = BinaryPrimitives.ReadUInt32LittleEndian(magic);
            if(header is not (0xFEEDFACE or 0xCEFAEDFE or 0xFEEDFACF or 0xCFFAEDFE or 0xCAFEBABE or 0xBEBAFECA))
                return null;

            MachO? macho = await Task.Run(() =>
                                          {
                                              try
                                              {
                                                  return new MachO(filePath);
                                              }
                                              catch
                                              {
                                                  return null;
                                              }
                                          },
                                          cancellationToken);

            if(macho is not { Recognized: true }) return null;

            return new PluginAnalysisResult(true,
                                            null,
                                            null,
                                            macho.Information,
                                            macho.Type,
                                            "application/x-mach-binary");
        }
        catch
        {
            return null;
        }
    }
}
