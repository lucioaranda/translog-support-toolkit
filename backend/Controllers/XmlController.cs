using Microsoft.AspNetCore.Mvc;
[ApiController, Route("api/xml"), RequestSizeLimit(4300000), ResponseCache(NoStore = true)]
public class XmlController(Analysis analysis) : ControllerBase
{
    [HttpPost("analyze")]
    public ActionResult<Report> Analyze([FromForm] Upload input)
    {
        try { return analysis.Read(input.Original).Report; }
        catch (InvalidDataException e) { return BadRequest(e.Message); }
    }
    [HttpPost("compare")]
    public ActionResult<Comparison> Compare([FromForm] Pair input)
    {
        try { return Comparator.Compare(analysis.Read(input.Original), analysis.Read(input.Compared)); }
        catch (InvalidDataException e) { return BadRequest(e.Message); }
    }
}
