using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Taasinge.Data.Models;

namespace Taasinge.Web.Pages;

public partial class IndexModel(TaasingeContext db) : PageModel
{
    private const int MaxResults = 100;

    /// <summary>The search text, from the address: /?q=lakkendrup</summary>
    [BindProperty(SupportsGet = true)]
    public string? Q { get; set; }

    public bool HasSearched => !string.IsNullOrWhiteSpace(Q);
    public int Total { get; private set; }
    public List<SearchResult> Results { get; private set; } = [];

    public async Task OnGetAsync()
    {
        if (!HasSearched)
        {
            return;
        }

        IQueryable<Item> query = db.Items.AsNoTracking();

        // Every word must be found somewhere on the item, but not in the same field:
        // "carmen violin" finds the item "Violin 1" whose first piece is "Carmen".
        foreach (string word in Q!.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            // "1937" also finds items dated with a range around it, e.g. 1920-1940.
            // year is null for everything else, and comparing with null is never true in SQL.
            short? year = YearWord().IsMatch(word) ? short.Parse(word) : null;

            query = query.Where(i =>
                i.Title.Contains(word)
                || i.Description!.Contains(word)
                || i.Remarks!.Contains(word)
                || i.Notation!.Contains(word)
                || i.ItemType.Name.Contains(word)
                || i.Publisher!.Name.Contains(word)
                || i.PublicationPlace!.Name.Contains(word)
                || i.Location!.Name.Contains(word)
                || i.Location!.ParentLocation!.Name.Contains(word)
                || i.ItemPeople.Any(p => p.Person.Name.Contains(word))
                || i.Instruments.Any(n => n.Name.Contains(word))
                || (i.YearFrom <= year && i.YearTo >= year));
        }

        Total = await query.CountAsync();

        Results = await query
            .OrderBy(i => i.Title)
            .ThenBy(i => i.Id)
            .Take(MaxResults)
            .Select(i => new SearchResult(
                i.Title,
                i.ItemType.Name,
                i.YearFrom,
                i.YearTo,
                i.Publisher!.Name,
                i.PublicationPlace!.Name,
                i.Location!.ParentLocation!.Name,
                i.Location!.Name,
                i.Description,
                i.ItemPeople.Select(p => p.Person.Name + " (" + p.Role.Name + ")").ToList(),
                i.Instruments.Select(n => n.Name).ToList()))
            .AsSplitQuery()
            .ToListAsync();
    }

    // Exactly four digits, 1000-2999.
    [GeneratedRegex("^[12][0-9]{3}$")]
    private static partial Regex YearWord();
}

/// <summary>Only the columns the result table shows, so the rest is not read from the database.</summary>
public record SearchResult(
    string Title,
    string Type,
    short? YearFrom,
    short? YearTo,
    string? Publisher,
    string? PublicationPlace,
    string? ParentLocation,
    string? LocationName,
    string? Description,
    List<string> People,
    List<string> Instruments)
{
    public string Years => YearFrom == YearTo ? $"{YearFrom}" : $"{YearFrom}-{YearTo}";

    public string? Location => ParentLocation is null ? LocationName : $"{ParentLocation}, {LocationName}";
}
