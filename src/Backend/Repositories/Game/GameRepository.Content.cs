using Entities.Models;
using Microsoft.EntityFrameworkCore;

namespace Repositories.Game;

public sealed partial class GameRepository
{
    /// <summary>Read coded lessons without tracking and order both the lessons and their linked drills for the content editor.</summary>
    public async Task<List<Lesson>> ContentLessons()
    {
        var lessons = await db.Lessons.AsNoTracking().Where(l => l.Code != null)
            .Include(l => l.Lessondrills).ThenInclude(d => d.Drill)
            .OrderBy(l => l.SortOrder).ThenBy(l => l.Lessonid).ToListAsync();
        foreach (var lesson in lessons)
            lesson.Lessondrills = lesson.Lessondrills.OrderBy(d => d.SortOrder).ThenBy(d => d.Drillid).ToList();
        return lessons;
    }
    /// <summary>Lock the lesson row in the current transaction so concurrent edits are serialized.</summary>
    public Task<Lesson?> ContentLesson(int id) => db.Lessons.FromSqlInterpolated($"SELECT * FROM lessons WHERE lessonid={id} FOR UPDATE")
        .SingleOrDefaultAsync();
    /// <summary>Read the lesson's drill links and their drills in display order.</summary>
    public Task<List<Lessondrill>> ContentDrills(int lessonId) => db.Lessondrills.Include(l => l.Drill)
        .Where(l => l.Lessonid == lessonId).OrderBy(l => l.SortOrder).ThenBy(l => l.Drillid).ToListAsync();
    /// <summary>Check whether the lesson code is already in use.</summary>
    public Task<bool> LessonCodeExists(string code) => db.Lessons.AnyAsync(l => l.Code == code);
    /// <summary>Check whether the drill code is already in use.</summary>
    public Task<bool> DrillCodeExists(string code) => db.Drills.AnyAsync(d => d.Code == code);
    /// <summary>Resolve the database identifier of a technique.</summary>
    public Task<int?> TechniqueId(string code) => db.Techniques.Where(t => t.Techniquename == code).Select(t => (int?)t.Techniqueid).SingleOrDefaultAsync();
    /// <summary>Track a new lesson for the next database save.</summary>
    public void AddLesson(Lesson lesson) => db.Lessons.Add(lesson);
    /// <summary>Track a lesson-to-drill link with its target and display order.</summary>
    public void AddDrill(Lesson lesson, Drill drill, int target, int order) =>
        db.Lessondrills.Add(new Lessondrill { Lesson = lesson, Drill = drill, Target = target, SortOrder = order });
    /// <summary>Remove the drill and its lesson link after the caller checks for player progress and training sessions.</summary>
    public void RemoveDrill(Lessondrill link) { db.Lessondrills.Remove(link); db.Drills.Remove(link.Drill); }
    /// <summary>Check whether any player progress record or training session references the drill.</summary>
    public async Task<bool> DrillHasPlayerData(int drillId) =>
        await db.Playerlessondrills.AnyAsync(p => p.Drillid == drillId) || await db.TrainingSessionRecords.AnyAsync(s => s.DrillId == drillId);
    /// <summary>Read the published drill configurations for all published lessons except the optional excluded lesson.</summary>
    public async Task<List<string>> PublishedDrillConfigs(int? exceptLesson = null) => await db.Lessondrills.AsNoTracking()
        .Where(ld => ld.Lesson.PublishStatus == Entities.Enums.ContentPublishStatus.Published && ld.Drill.Config != null
            && (exceptLesson == null || ld.Lessonid != exceptLesson))
        .Select(ld => ld.Drill.Config!).ToListAsync();
    /// <summary>List the stored versions of a technique reference.</summary>
    public Task<List<Entities.DTOs.TechniqueReferenceDto>> ReferenceVersions() => (from r in db.TechniqueReferences.AsNoTracking()
        join t in db.Techniques on r.TechniqueId equals t.Techniqueid orderby t.Techniqueid,r.Version descending
        select new Entities.DTOs.TechniqueReferenceDto { ReferenceId=r.ReferenceId,TechniqueId=r.TechniqueId,Technique=t.Techniquename,
            Version=r.Version,CreatedAt=r.CreatedAt }).ToListAsync();
    /// <summary>Find the requested technique reference by its identity.</summary>
    public Task<TechniqueReferenceRecord?> Reference(Guid id) => db.TechniqueReferences.AsNoTracking().SingleOrDefaultAsync(x=>x.ReferenceId==id);
    /// <summary>Read the latest matching version of a technique reference.</summary>
    public Task<TechniqueReferenceRecord?> LatestReference(int technique) => db.TechniqueReferences.AsNoTracking()
        .Where(x=>x.TechniqueId==technique).OrderByDescending(x=>x.Version).FirstOrDefaultAsync();
    /// <summary>Track a new technique reference for persistence.</summary>
    public void AddReference(TechniqueReferenceRecord value) => db.TechniqueReferences.Add(value);
}
