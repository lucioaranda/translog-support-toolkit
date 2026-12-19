using Microsoft.AspNetCore.Mvc;
[ApiController, Route("api/arca")]
public class ArcaController(ArcaCatalog catalog) : ControllerBase
{
    [HttpGet("errors")]
    public IEnumerable<CatalogItem> Search([FromQuery, System.ComponentModel.DataAnnotations.MaxLength(120)] string? q = null) => catalog.Search(q);
}
