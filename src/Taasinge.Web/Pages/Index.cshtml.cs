using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Taasinge.Data.Models;

namespace Taasinge.Web.Pages;

public class IndexModel(TaasingeContext db) : PageModel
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
            query = query.Where(i =>
                i.Title.Contains(word)
                || i.Description!.Contains(word)
                || i.Remarks!.Contains(word)
                || i.Notation!.Contains(word)
                || i.ItemType.Name.Contains(word)
                || i.Publisher!.Name.Contains(word)
                || i.Location!.Name.Contains(word)
                || i.Location!.ParentLocation!.Name.Contains(word)
                || i.ItemPeople.Any(p => p.Person.Name.Contains(word))
                || i.Instruments.Any(n => n.Name.Contains(word)));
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
                i.Location!.ParentLocation!.Name,
                i.Location!.Name,
                i.Description,
                i.ItemPeople.Select(p => p.Person.Name + " (" + p.Role.Name + ")").ToList(),
                i.Instruments.Select(n => n.Name).ToList()))
            .AsSplitQuery()
            .ToListAsync();
    }
}

/// <summary>Only the columns the result table shows, so the rest is not read from the database.</summary>
public record SearchResult(
    string Title,
    string Type,
    short? YearFrom,
    short? YearTo,
    string? Publisher,
    string? ParentLocation,
    string? LocationName,
    string? Description,
    List<string> People,
    List<string> Instruments)
{
    public string Years => YearFrom == YearTo ? $"{YearFrom}" : $"{YearFrom}-{YearTo}";

    public string? Location => ParentLocation is null ? LocationName : $"{ParentLocation}, {LocationName}";
}
