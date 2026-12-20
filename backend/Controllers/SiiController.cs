using Microsoft.AspNetCore.Mvc;
[ApiController, Route("api/sii")]
public class SiiController(SiiCatalog catalog) : ControllerBase
{
    [HttpGet("errors")]
    public IEnumerable<CatalogItem> Search([FromQuery, System.ComponentModel.DataAnnotations.MaxLength(120)] string? q = null) => catalog.Search(q);
}
