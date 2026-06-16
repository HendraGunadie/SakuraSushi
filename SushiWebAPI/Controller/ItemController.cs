using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SushiWebAPI.Data;

namespace SushiWebAPI.Controller
{
    [Route("api/Items")]
    [ApiController]
    public class ItemController : ControllerBase
    {

        private readonly SushiContext dbc;
        public ItemController(SushiContext c)
        {
            dbc = c;
        }

        [HttpGet]
        public IActionResult get(string search = "")
        {
            var category = dbc.Categories.OrderBy(c => c.Name).Select(c => new
            {
                c.Id,
                c.Name,
                c.Description,
                Items = c.Items.Where(i => search == "" || i.Name.Contains(search) || i.Description.Contains(search))
                .OrderBy(i => i.Name).Select(i => new
                {
                    i.Id,
                    i.Name,
                    i.Description,
                    i.Price,
                    i.ImageUrl,
                    i.Available
                }).ToList()
            }).ToList();

            return Ok(new
            {
                data = category
            });
        }

    }
}
