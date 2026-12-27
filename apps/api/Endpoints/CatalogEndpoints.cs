using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LearnForge.Api.Endpoints;

public static class CatalogEndpoints
{
    extension(IEndpointRouteBuilder app)
    {
        public void MapCatalog()
        {
            app.MapGet("/api/catalog", async (AppDb db, ReleaseCache releases, DesignStore designs) =>
            {
                var looks = await designs.Summaries();
                var courses = new List<CatalogSummaryDto>();
                foreach (var releaseId in await releases.LatestIds(db))
                {
                    var p = (await releases.Get(releaseId)).Pack;
                    courses.Add(new(p.Id, p.Title, p.Description, p.Version, p.Lessons.Length, p.Questions.Length, p.AvailableObjectives().Length, p.Profile, p.Features, looks.GetValueOrDefault(p.Id)));
                }
                return courses.ToArray();
            });
            app.MapGet("/api/catalog/{id}", async Task<Results<Ok<CourseCatalogDto>, NotFound>> (string id, AppDb db, ReleaseCache releases, DesignStore designs) =>
            {
                var release = await releases.Latest(db, id);
                if (release is null) return TypedResults.NotFound();
                var p = release.Pack;
                return TypedResults.Ok(CourseCatalogDto.From(p, release.LessonHashes, await designs.Live(p)));
            });
            // Signed-out visitors plan from the start of every line.
            app.MapGet("/api/catalog/{id}/route", async (string id, [FromQuery] string to, LearningRecordService learning) => await learning.Route(null, id, to));
        }
    }
}
