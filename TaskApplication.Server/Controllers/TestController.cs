using Microsoft.AspNetCore.Mvc;

namespace TaskApplication.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TestController : ControllerBase
{
    /// <summary>
    /// Simple test endpoint to verify API connectivity and CORS
    /// </summary>
    /// <returns>Test response</returns>
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new { 
            message = "API is working!", 
            timestamp = DateTime.UtcNow,
            server = "TaskApplication.Server",
            cors = "CORS is configured"
        });
    }

    /// <summary>
    /// Test POST endpoint for CORS verification
    /// </summary>
    /// <returns>Test response</returns>
    [HttpPost]
    public IActionResult Post([FromBody] object data)
    {
        return Ok(new { 
            message = "POST request successful!", 
            timestamp = DateTime.UtcNow,
            receivedData = data,
            cors = "CORS is working for POST requests"
        });
    }

    /// <summary>
    /// Test OPTIONS endpoint (CORS preflight)
    /// </summary>
    /// <returns>OK response</returns>
    [HttpOptions]
    public IActionResult Options()
    {
        return Ok();
    }
}
