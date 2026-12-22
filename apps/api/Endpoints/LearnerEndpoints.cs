using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static LearnForge.Api.Services.Identity.AccountIdentity;

namespace LearnForge.Api.Endpoints;

public static class LearnerEndpoints
{
    extension(IEndpointRouteBuilder app)
    {
        public void MapLearner()
        {
            var me = app.MapGroup("/api/me").RequireAuthorization();
            me.MapPut("/courses/{id}/lessons/{lessonId}", async (string id, string lessonId, LessonCompletionRequest request,
                ClaimsPrincipal user, LearningRecordService learning) =>
            {
                await learning.CompleteLesson(UserId(user), id, lessonId, request.ContentHash);
                return Results.NoContent();
            });
            me.MapGet("/courses/{id}/lessons/{lessonId}/activities", (string id, string lessonId, ClaimsPrincipal user, InlineAnswerService inline) =>
                inline.Activities(UserId(user), id, lessonId));
            me.MapPost("/courses/{id}/lessons/{lessonId}/answers", (string id, string lessonId, InlineAnswerRequest request, ClaimsPrincipal user, InlineAnswerService inline) =>
                inline.Answer(UserId(user), id, lessonId, request));
            me.MapGet("/courses/{id}", (string id, ClaimsPrincipal user, LearningRecordService learning) => learning.CourseProgress(UserId(user), id));
            me.MapGet("/courses/{id}/route", async (string id, [FromQuery] string to, ClaimsPrincipal user, LearningRecordService learning) =>
                await learning.Route(UserId(user), id, to));
            me.MapPut("/enrollments/{id}", async (string id, EnrollmentRequest request, ClaimsPrincipal user, LearningRecordService learning) =>
            {
                await learning.SetEnrollment(UserId(user), id, request.Status);
                return Results.NoContent();
            });
            me.MapGet("/dashboard", async (ClaimsPrincipal user, AppDb db, AttemptService service, LearningRecordService learning) =>
            {
                foreach (var a in await db.Attempts.Where(a => a.UserId == UserId(user) && a.Status == AttemptStatus.InProgress).ToListAsync()) await service.Expire(a);
                return await learning.Dashboard(UserId(user));
            });
            me.MapGet("/export", async (ClaimsPrincipal user, AppDb db, AttemptService service, LearningRecordService learning) =>
            {
                var id = UserId(user);
                var attempts = await db.Attempts.Where(a => a.UserId == id).ToListAsync();
                var enrollments = await db.Enrollments.Where(e => e.UserId == id)
                    .Select(e => new EnrollmentExportDto(e.PackId, e.Status, e.EnrolledAt, e.LastActivityAt)).ToArrayAsync();
                var lessons = await db.LessonProgress.Where(p => p.UserId == id)
                    .Select(p => new LessonProgressExportDto(p.PackId, p.LessonId, p.CompletedAt, p.ContentHash)).ToArrayAsync();
                var evidence = await db.Evidence.Where(e => e.UserId == id).OrderBy(e => e.Id)
                    .Select(e => new EvidenceExportDto(e.PackId, e.ReleaseId, e.AttemptId, e.QuestionId, e.FamilyId, e.ObjectiveIds,
                        e.Source, e.Answered, e.FullyCorrect, e.Earned, e.Possible, e.At, e.PartId, e.Runs, e.Confidence)).ToArrayAsync();
                var drafts = (await db.Drafts.AsNoTracking().Where(d => d.OwnerId == id).ToArrayAsync())
                    .Select(DraftDto.From).ToArray();
                var schedules = await db.FlashcardStates.AsNoTracking().Where(s => s.UserId == id)
                    .Select(s => new FlashcardScheduleExportDto(s.PackId, s.UnitId, s.ContentHash, s.Stage, s.DueAt, s.Introduced, s.Suspended, s.SchedulerVersion)).ToArrayAsync();
                var sessions = (await db.FlashcardSessions.AsNoTracking().Where(s => s.UserId == id).OrderBy(s => s.StartedAt).ToArrayAsync())
                    .Select(s => new FlashcardSessionExportDto(s.Id, s.PackId, s.ReleaseId, Json.Read<FlashcardUnit[]>(s.UnitsJson).Select(u => u.Id).ToArray(),
                        s.Position, s.StartedAt, s.CompletedAt)).ToArray();
                var cardEvents = await db.FlashcardEvents.AsNoTracking().Where(e => e.UserId == id).OrderBy(e => e.Id)
                    .Select(e => new FlashcardEventExportDto(e.SessionId, e.Operation, e.UnitId, e.Rating, e.At)).ToArrayAsync();
                var cardHistory = new FlashcardHistoryDto(schedules, sessions, cardEvents);
                var ratings = await db.Ratings.AsNoTracking().Where(r => r.UserId == id).OrderBy(r => r.PackId)
                    .Select(r => new RatingExportDto(r.PackId, r.Stars, r.UpdatedAt)).ToArrayAsync();
                var export = new LearnerExportDto(service.Now, await learning.Dashboard(id), attempts.Select(service.View).ToArray(), enrollments, lessons, evidence, drafts, cardHistory, ratings);
                return Results.File(System.Text.Encoding.UTF8.GetBytes(Json.Write(export)), "application/json", "learnforge-history.json");
            });
            me.MapDelete("/account", async ([FromBody] DeleteAccountRequest request, ClaimsPrincipal principal, UserManager<User> users, SignInManager<User> signIn, AppDb db) =>
            {
                var user = (await users.GetUserAsync(principal))!;
                if (!await users.CheckPasswordAsync(user, request.Password)) return Results.Unauthorized();
                var audit = await db.Audit.Where(a => a.ActorId == user.Id).ToListAsync(); db.Audit.RemoveRange(audit);
                await db.SaveChangesAsync();
                var deleted = await users.DeleteAsync(user);
                if (!deleted.Succeeded) return Results.Problem("Account deletion failed.");
                await signIn.SignOutAsync(); return Results.NoContent();
            });
        }
    }
}
