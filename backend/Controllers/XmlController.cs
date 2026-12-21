using Microsoft.AspNetCore.Mvc;
[Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("xml")]
[ApiController, Route("api/xml"), RequestSizeLimit(4300000), ResponseCache(NoStore = true)]
public class XmlController(Analysis analysis) : ControllerBase
{
    [HttpPost("analyze")]
    public ActionResult<Report> Analyze([FromForm] Upload input)
    {
        try { return analysis.Read(input.Original, HttpContext.RequestAborted).Report; }
        catch (InvalidDataException e) { return BadRequest(e.Message); }
    }
    [HttpPost("compare")]
    public ActionResult<Comparison> Compare([FromForm] Pair input)
    {
        try { return Comparator.Compare(analysis.Read(input.Original, HttpContext.RequestAborted), analysis.Read(input.Compared, HttpContext.RequestAborted)); }
        catch (InvalidDataException e) { return BadRequest(e.Message); }
    }
}
