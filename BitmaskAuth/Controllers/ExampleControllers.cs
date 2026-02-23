using Microsoft.AspNetCore.Mvc;
using BitmaskAuth.Authorization;

namespace BitmaskAuth.Controllers;



[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    [HttpGet]
    public IActionResult GetAll()
        => Ok(new[] { new { Id = 1, Name = "Laptop", Price = 999 } });

    [HttpGet("{id}")]
    public IActionResult GetById(int id)
        => Ok(new { Id = id, Name = "Laptop", Price = 999 });

    [HttpPost]
    public IActionResult Create([FromBody] object body)
        => Ok(new { message = "Product created" });

    [HttpPut("{id}")]
    public IActionResult Update(int id, [FromBody] object body)
        => Ok(new { message = $"Product {id} updated" });

    [HttpDelete("{id}")]
    public IActionResult Delete(int id)
        => Ok(new { message = $"Product {id} deleted" });
}

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    [HttpGet]
    public IActionResult GetAll()
        => Ok(new[] { new { Id = 1, Status = "Pending" } });

    [HttpGet("{id}")]
    public IActionResult GetById(int id)
        => Ok(new { Id = id, Status = "Pending" });

    [HttpPost]
    public IActionResult Create([FromBody] object body)
        => Ok(new { message = "Order created" });

    [HttpPost("{id}/ship")]
    [RequirePermission("Orders.Ship")]
    public IActionResult Ship(int id)
        => Ok(new { message = $"Order {id} shipped" });

   
    [HttpGet("health")]
    [RequirePermission(skip: true)]
    public IActionResult Health() => Ok("ok");
}
