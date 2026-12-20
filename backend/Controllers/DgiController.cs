using Microsoft.AspNetCore.Mvc;
[ApiController, Route("api/dgi")]
public class DgiController(DgiCatalog catalog) : ControllerBase
{
    [HttpGet("errors")]
    public IEnumerable<CatalogItem> Search([FromQuery, System.ComponentModel.DataAnnotations.MaxLength(120)] string? q = null) => catalog.Search(q);
}
