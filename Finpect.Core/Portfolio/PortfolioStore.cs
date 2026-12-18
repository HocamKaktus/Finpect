using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Finpect.Core.Portfolio;

// Raporlama modülünün veritabanına dokunmadan portföyü yerel olarak saklar.
public sealed class PortfolioStore
{
    private readonly string path;

    public PortfolioStore(string? filePath = null)
    {
        path = Path.GetFullPath(filePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Finpect", "portfolio.json"));
    }

    public List<PortfolioPosition>? Load()
    {
        if (!File.Exists(path)) return null;
        var positions = JsonSerializer.Deserialize<List<PortfolioPosition>>(File.ReadAllText(path));
        if (positions == null || positions.Any(p => p == null || !p.IsValid()))
            throw new JsonException("Geçersiz portföy dosyası.");
        return positions;
    }

    public void Save(List<PortfolioPosition> positions)
    {
        if (positions.Any(p => p == null || !p.IsValid()))
            throw new JsonException("Geçersiz portföy verisi.");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(positions));
            File.Move(temp, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }
}
