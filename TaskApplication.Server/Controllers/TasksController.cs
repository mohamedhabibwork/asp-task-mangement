using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TaskApplication.Server.DTOs.Common;
using TaskApplication.Server.DTOs.Tasks;
using TaskApplication.Core.Interfaces;
using TaskApplication.Core.Models;

namespace TaskApplication.Server.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
[Authorize]
public class TasksController : ControllerBase
{
    private readonly ITaskService _taskService;
    private readonly IMapper _mapper;
    private readonly IAuditService _auditService;

    public TasksController(ITaskService taskService, IMapper mapper, IAuditService auditService)
    {
        _taskService = taskService;
        _mapper = mapper;
        _auditService = auditService;
    }

    private string GetCurrentUserId()
    {
        return User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<TaskDto>>>> GetTasks([FromQuery] TaskQueryParams queryParams)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(ApiResponse<PagedResult<TaskDto>>.ErrorResponse("User not authenticated"));
            }

            var tasks = await _taskService.GetTasksByUserIdAsync(userId, queryParams);
            var totalCount = await _taskService.GetTasksCountAsync(userId, queryParams);
            
            var taskDtos = _mapper.Map<IEnumerable<TaskDto>>(tasks);
            var pagedResult = new PagedResult<TaskDto>(taskDtos, queryParams.PageNumber, queryParams.PageSize, totalCount);

            return Ok(ApiResponse<PagedResult<TaskDto>>.SuccessResponse(pagedResult));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse<PagedResult<TaskDto>>.ErrorResponse("An error occurred while retrieving tasks"));
        }
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<TaskDto>>> GetTask(string id)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(ApiResponse<TaskDto>.ErrorResponse("User not authenticated"));
            }

            var task = await _taskService.GetTaskByIdAsync(id, userId);
            if (task == null)
            {
                return NotFound(ApiResponse<TaskDto>.ErrorResponse("Task not found"));
            }

            var taskDto = _mapper.Map<TaskDto>(task);
            return Ok(ApiResponse<TaskDto>.SuccessResponse(taskDto));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse<TaskDto>.ErrorResponse("An error occurred while retrieving the task"));
        }
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<TaskDto>>> CreateTask([FromBody] CreateTaskRequest request)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(ApiResponse<TaskDto>.ErrorResponse("User not authenticated"));
            }

            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();
                return BadRequest(ApiResponse<TaskDto>.ErrorResponse("Validation failed", errors));
            }

            var task = await _taskService.CreateTaskAsync(
                userId,
                request.Title,
                request.Description,
                request.Priority,
                request.DueDate);

            var taskDto = _mapper.Map<TaskDto>(task);
            return CreatedAtAction(nameof(GetTask), new { id = task.Id }, 
                ApiResponse<TaskDto>.SuccessResponse(taskDto, "Task created successfully"));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse<TaskDto>.ErrorResponse("An error occurred while creating the task"));
        }
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<ApiResponse<TaskDto>>> UpdateTask(string id, [FromBody] UpdateTaskRequest request)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(ApiResponse<TaskDto>.ErrorResponse("User not authenticated"));
            }

            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();
                return BadRequest(ApiResponse<TaskDto>.ErrorResponse("Validation failed", errors));
            }

            var task = await _taskService.UpdateTaskAsync(
                id,
                userId,
                request.Title,
                request.Description,
                request.Priority,
                request.DueDate);

            var taskDto = _mapper.Map<TaskDto>(task);
            return Ok(ApiResponse<TaskDto>.SuccessResponse(taskDto, "Task updated successfully"));
        }
        catch (ArgumentException ex)
        {
            return NotFound(ApiResponse<TaskDto>.ErrorResponse(ex.Message));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid();
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse<TaskDto>.ErrorResponse("An error occurred while updating the task"));
        }
    }

    [HttpPatch("{id}/toggle-status")]
    public async Task<ActionResult<ApiResponse<TaskDto>>> ToggleTaskStatus(string id)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(ApiResponse<TaskDto>.ErrorResponse("User not authenticated"));
            }

            var task = await _taskService.ToggleTaskStatusAsync(id, userId);
            var taskDto = _mapper.Map<TaskDto>(task);
            
            var message = task.IsCompleted ? "Task marked as completed" : "Task marked as incomplete";
            return Ok(ApiResponse<TaskDto>.SuccessResponse(taskDto, message));
        }
        catch (ArgumentException ex)
        {
            return NotFound(ApiResponse<TaskDto>.ErrorResponse(ex.Message));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid();
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse<TaskDto>.ErrorResponse("An error occurred while updating the task status"));
        }
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult<ApiResponse>> DeleteTask(string id)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(ApiResponse.ErrorResponse("User not authenticated"));
            }

            await _taskService.DeleteTaskAsync(id, userId);
            return Ok(ApiResponse.SuccessResponse("Task deleted successfully"));
        }
        catch (ArgumentException ex)
        {
            return NotFound(ApiResponse.ErrorResponse(ex.Message));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid();
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse.ErrorResponse("An error occurred while deleting the task"));
        }
    }

    [HttpGet("search")]
    public async Task<ActionResult<ApiResponse<IEnumerable<TaskDto>>>> SearchTasks([FromQuery] string searchTerm)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(ApiResponse<IEnumerable<TaskDto>>.ErrorResponse("User not authenticated"));
            }

            var tasks = await _taskService.SearchTasksAsync(userId, searchTerm);
            var taskDtos = _mapper.Map<IEnumerable<TaskDto>>(tasks);

            return Ok(ApiResponse<IEnumerable<TaskDto>>.SuccessResponse(taskDtos));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse<IEnumerable<TaskDto>>.ErrorResponse("An error occurred while searching tasks"));
        }
    }

    [HttpGet("stats")]
    public async Task<ActionResult<ApiResponse<object>>> GetTaskStats()
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(ApiResponse<object>.ErrorResponse("User not authenticated"));
            }

            var stats = await _taskService.GetTaskStatisticsAsync(userId);

            return Ok(ApiResponse<object>.SuccessResponse(stats));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse<object>.ErrorResponse("An error occurred while retrieving task statistics"));
        }
    }
}
