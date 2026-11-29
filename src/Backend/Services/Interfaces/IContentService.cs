using Entities.DTOs;

namespace Services.Interfaces;

public interface IContentService
{
    /// <summary>List the available versions of the technique references.</summary>
    Task<List<TechniqueReferenceDto>> References();
    /// <summary>Add a new reference version for a technique.</summary>
    Task<TechniqueReferenceDto> CreateReference(int technique, CreateTechniqueReference request);
    /// <summary>List the training lessons and their drill links for administration.</summary>
    Task<List<AdminLessonContent>> Lessons();
    /// <summary>Find the editable training lesson by its identifier.</summary>
    Task<AdminLessonContent> Get(int lessonId);
    /// <summary>Create a training lesson draft and return its identifier.</summary>
    Task<int> CreateLesson(CreateLessonRequest request);
    /// <summary>Save lesson metadata using the supplied version to detect a concurrent edit.</summary>
    Task<AdminLessonContent> SaveLesson(int lessonId, SaveLessonRequest request);
    /// <summary>Add a drill to the training content and retain its position in the lesson.</summary>
    Task<AdminLessonContent> AddDrill(int lessonId, SaveDrillRequest request);
    /// <summary>Update the configuration and presentation of a training drill.</summary>
    Task<AdminLessonContent> SaveDrill(int lessonId, int drillId, SaveDrillRequest request);
    /// <summary>Remove a drill when its existing player data allows deletion.</summary>
    Task<AdminLessonContent> DeleteDrill(int lessonId, int drillId, long expectedVersion);
    /// <summary>Publish or withdraw a lesson and update its catalog version.</summary>
    Task<AdminLessonContent> Publish(int lessonId, ContentVersionRequest request, bool publish);
}
