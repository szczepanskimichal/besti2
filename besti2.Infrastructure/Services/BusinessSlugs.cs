using besti2.Application.Businesses;
using besti2.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace besti2.Infrastructure.Services;

// The page address for a new business (sign-up and "Vi setter opp alt for deg")
public static class BusinessSlugs
{
    // "klipp-og-stil-frisor-gjovik", or "klipp-og-stil-frisor-gjovik-2" when that address is taken
    public static async Task<string> NewAsync(AppDbContext dbContext, string name, string city,
        CancellationToken cancellationToken)
    {
        var start = BusinessSlug.From(name, city);
        var slug = start;
        for (var number = 2; BusinessSlug.IsReserved(slug)
                             || await dbContext.Businesses.AnyAsync(b => b.Slug == slug, cancellationToken)
                             || await dbContext.BusinessSlugRedirects.AnyAsync(r => r.OldSlug == slug, cancellationToken); number++)
        {
            var suffix = $"-{number}";
            slug = start[..Math.Min(start.Length, BusinessSlug.MaxLength - suffix.Length)].TrimEnd('-') + suffix;
        }

        return slug;
    }
}
