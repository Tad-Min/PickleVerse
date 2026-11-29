using Entities.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Interfaces;

namespace API.Controllers;

/// <summary>Exposes editing and publication operations for training lessons and drills.</summary>
[ApiController, Authorize(Roles = "Admin"), Route("api/Admin/cms/lessons")]
public sealed class ContentController(IContentService content) : ControllerBase
{
    /// <summary>List the lessons available to the administration CMS.</summary>
    [HttpGet] public Task<List<AdminLessonContent>> List() => content.Lessons();
    /// <summary>Return the lesson and its editable content by ID.</summary>
    [HttpGet("{id:int}")] public Task<AdminLessonContent> Get(int id) => content.Get(id);
    /// <summary>Create a lesson and return the newly stored content.</summary>
    [HttpPost] public async Task<AdminLessonContent> Create(CreateLessonRequest request) => await content.Get(await content.CreateLesson(request));
    /// <summary>Save the specified lesson's editable content.</summary>
    [HttpPut("{id:int}")] public Task<AdminLessonContent> Save(int id, SaveLessonRequest request) => content.SaveLesson(id, request);
    /// <summary>Add a drill to the lesson and return the updated lesson content.</summary>
    [HttpPost("{id:int}/drills")] public Task<AdminLessonContent> AddDrill(int id, SaveDrillRequest request) => content.AddDrill(id, request);
    /// <summary>Update the specified lesson drill and return the updated lesson content.</summary>
    [HttpPut("{id:int}/drills/{drillId:int}")] public Task<AdminLessonContent> SaveDrill(int id, int drillId, SaveDrillRequest request) => content.SaveDrill(id, drillId, request);
    /// <summary>Remove a drill if the lesson version matches and the drill can be deleted.</summary>
    [HttpDelete("{id:int}/drills/{drillId:int}")] public Task<AdminLessonContent> DeleteDrill(int id, int drillId, [FromQuery] long expectedVersion) => content.DeleteDrill(id, drillId, expectedVersion);
    /// <summary>Publish the selected lesson version and its draft drills together.</summary>
    [HttpPost("{id:int}/publish")] public Task<AdminLessonContent> Publish(int id, ContentVersionRequest request) => content.Publish(id, request, true);
    /// <summary>Remove the specified lesson from the published catalog.</summary>
    [HttpPost("{id:int}/unpublish")] public Task<AdminLessonContent> Unpublish(int id, ContentVersionRequest request) => content.Publish(id, request, false);
}

/// <summary>Exposes versioned technique references used by training content.</summary>
[ApiController, Authorize(Roles = "Admin"), Route("api/Admin/cms/techniques")]
public sealed class TechniqueReferencesController(IContentService content) : ControllerBase
{
    /// <summary>List the technique references available to the administration CMS.</summary>
    [HttpGet("references")] public Task<List<TechniqueReferenceDto>> References()=>content.References();
    /// <summary>Create a new reference version for the specified technique.</summary>
    [HttpPost("{id:int}/references")] public Task<TechniqueReferenceDto> Create(int id,CreateTechniqueReference request)=>content.CreateReference(id,request);
}
