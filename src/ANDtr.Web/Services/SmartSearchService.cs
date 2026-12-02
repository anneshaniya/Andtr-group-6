using ANDtr.Web.Data;
using Microsoft.EntityFrameworkCore;
namespace ANDtr.Web.Services;
public class SmartSearchService(ApplicationDbContext db)
{
    public async Task<string[]> SuggestAsync(string term)
    {
        term = term.Trim().ToLower(); if (term.Length is < 2 or > 100) return [];
        var synonyms = await db.SearchSynonyms.Where(s => s.Term == term || s.Equivalent == term)
            .Select(s => s.Term == term ? s.Equivalent : s.Term).Take(5).ToListAsync();
        // A bounded lookup vocabulary supplies typo suggestions without scanning every notice.
        var vocabulary = await db.EquipmentTypes.Select(t => t.Name).Take(200).ToListAsync();
        return synonyms.Concat(vocabulary.Where(v => v.Contains(term, StringComparison.OrdinalIgnoreCase)
            || Distance(v.ToLower(), term) <= 2)).Distinct().Take(5).ToArray();
    }
    private static int Distance(string a, string b)
    {
        var row = Enumerable.Range(0, b.Length + 1).ToArray();
        for (var i = 1; i <= a.Length; i++) {
            var previous = row[0]; row[0] = i;
            for (var j = 1; j <= b.Length; j++) {
                var old = row[j]; row[j] = Math.Min(Math.Min(row[j] + 1, row[j - 1] + 1), previous + (a[i - 1] == b[j - 1] ? 0 : 1)); previous = old;
            }
        }
        return row[b.Length];
    }
}
