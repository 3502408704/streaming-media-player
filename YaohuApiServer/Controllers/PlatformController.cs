namespace YaohuApiServer.Controllers;
using System.Web.Http;
using YaohuApiServer.Services;

public class PlatformController : ApiController
{
    [HttpGet]
    [Route("api/music/platforms")]
    public IHttpActionResult GetPlatforms()
    {
        var platforms = PlatformRegistry.GetAll();
        return Ok(new { success = true, data = platforms });
    }
}
