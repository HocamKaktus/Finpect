using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Finpect.Core.Models;
using Finpect.Core.Reports;

namespace Finpect.Core.Data;

public static class CompanyDataSource
{
    // CSV'yi SQLite'a aktarır ve aktif veri setini veritabanından geri okur.
    public static List<Company> ImportFromCsv(string csvPath, SqliteStorage storage)
    {
        List<Company> imported = CsvCompanyLoader.Load(csvPath);
        if (imported.Count == 0)
            throw new InvalidDataException("CSV dosyasında geçerli şirket bulunamadı.");

        storage.SaveCompanies(imported);
        var codes = imported.Select(c => c.Code).ToHashSet(StringComparer.Ordinal);
        // Eski şirketleri veya geçmiş kayıtları silmeden yalnızca güncel CSV listesini kullanır.
        return storage.GetCompanies().Where(c => codes.Contains(c.Code)).ToList();
    }
}
