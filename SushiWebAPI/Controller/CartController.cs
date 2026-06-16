using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SushiWebAPI.Data;
using SushiWebAPI.Models;
using System.ComponentModel.DataAnnotations;

namespace SushiWebAPI.Controller
{
    [Route("api/Transaction")]
    [ApiController]
    public class CartController : ControllerBase
    {

        private readonly SushiContext dbc;

        public CartController(SushiContext c)
        {
            dbc = c;
        }

        [HttpGet("{uniqueCode}/Cart")]
        public IActionResult getCart(string uniqueCode)
        {
            bool transaction = dbc.Transactions.Any(t => t.UniqueCode == uniqueCode);
            if (!transaction)
            {
                return Helper.err("Transaction not found", 404);
            }

            var cart = dbc.Transactions.Include(t => t.CartItems).Where(t => t.UniqueCode == uniqueCode).Select(i => new
            {
                uniqueCode = i.UniqueCode,
                items = i.CartItems.Select(i => new
                {
                    name = i.Item.Name,
                    quantity = i.Quantity,
                    price = i.Price,
                    totalPrice = i.TotalPrice,
                })
            }).ToList();


            return Ok(new
            {
                data = cart
            });
        }

        [HttpPost("{uniqueCode}/Cart")]
        public IActionResult post(string uniqueCode, CartResult result)
        {
            var transaction = dbc.Transactions.FirstOrDefault(t => t.UniqueCode == uniqueCode);

            if(transaction == null)
            {
                return Helper.err("Transaction not found", 404);
            }

            var item = dbc.Items.FirstOrDefault(i => i.Name == result.nameItem);

            if(item == null)
            {
                return Helper.err("Item not found", 404);
            }

            decimal totalPrice = result.quantity * item.Price;

            dbc.CartItems.Add(new CartItem
            {
                Id = Guid.NewGuid(),
                TransactionId = transaction.Id,
                ItemId = item.Id,
                Quantity = result.quantity,
                Price = item.Price,
                TotalPrice = totalPrice,
                AddedAt = DateTime.Now
            });

            dbc.SaveChanges();
            return Helper.msg("Add new item success", 201);
        }

        [HttpDelete("{uniqueCode}/Cart/{itemId}")]
        public IActionResult delete(string uniqueCode, string itemId)
        {
            var transaction = dbc.Transactions.FirstOrDefault(t => t.UniqueCode == uniqueCode);

            if(transaction == null)
            {
                return Helper.err("Transaction not found", 404);
            }

            if(!Guid.TryParse(itemId, out Guid itemGuid))
            {
                return Helper.err("Id invalid", 400);
            }

            var cart = dbc.CartItems.FirstOrDefault(c => c.ItemId == itemGuid && c.TransactionId == transaction.Id );

            if(cart == null)
            {
                return Helper.err("Cart item not found", 404);
            }

            dbc.CartItems.Remove(cart);

            dbc.SaveChanges();

            return NoContent();
        }

        [HttpPost("{uniqueCode}/Cart/Order")]
        public IActionResult postOrder(string uniqueCode, string itemId, int quantity)
        {
            var transactions = dbc.Transactions.FirstOrDefault(t => t.UniqueCode == uniqueCode);

            if(transactions == null)
            {
                return Helper.err("Transaction not found", 404);
            }

            var items = dbc.Items.FirstOrDefault(i => i.Id == Guid.Parse(itemId));

            if (items == null)
            {
                return Helper.err("Item not found", 404);
            }

            if(quantity == null || quantity <= 0)
            {
                return Helper.err("Quantity invalid");
            }

            decimal amount = quantity * items.Price;

            var order = new Order
            {
                Id = Guid.NewGuid(),
                TransactionId = transactions.Id,
                OrderedAt = DateTime.Now,
                Amount = amount
            };

            dbc.Orders.Add(order);

            dbc.SaveChanges();

            Guid orderID = order.Id;

            var orderItems = new OrderItem
            {
                Id = Guid.NewGuid(),
                OrderId = orderID,
                ItemId = Guid.Parse(itemId),
                Quantity = quantity,
                Price = items.Price,
                Status = "Prepared"
            };

            dbc.OrderItems.Add(orderItems);

            dbc.SaveChanges();

            return Helper.msg("Item was successfully added to the cart", 201);

        }

        public class CartResult
        {
            [Required] public string nameItem { get; set; }
            [Required] public int quantity { get; set; }

        }

    }
}
