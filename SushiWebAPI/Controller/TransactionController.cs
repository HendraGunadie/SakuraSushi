using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SushiWebAPI.Data;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace SushiWebAPI.Controller
{
    [Route("api/[controller]")]
    [ApiController]
    public class TransactionController : ControllerBase
    {

        private readonly SushiContext dbc;
        public TransactionController(SushiContext c)
        {
            dbc = c;
        }

        private string generateCode()
        {
            Random rand = new Random();
            var chars = "ABCDEFGHIJKLMNOPQRTSTU123456789";
            var code = "";

            for (int i = 0; i < 4; i++)
            {
                code += chars[rand.Next(chars.Length)];
            }

            return code;
        }

        [HttpPost]
        [Authorize]
        public IActionResult post(string tableNumber)
        {
            if (!User.IsInRole("Cashier") && !User.IsInRole("Waiter"))
            {
                return Helper.err("Only cashier and waiter can submit transaction", 403);
            }

            string code = generateCode();
            var table = dbc.Tables.FirstOrDefault(t => t.TableNumber == tableNumber);

            if(table == null)
            {
                return Helper.err("Table not found", 404);
            }

            bool isAlreadyOpen = dbc.Transactions.Any(t => t.TableId == table.Id && t.ClosedAt == null);

            var userId = Guid.Parse(User.FindFirstValue("userId"));

            if (isAlreadyOpen)
            {
                return Helper.err("Table already has an open transaction", 400);
            }

            dbc.Transactions.Add(new Models.Transaction
            {
                Id = Guid.NewGuid(),
                TableId = table.Id,
                CashierId = userId,
                UniqueCode = code,
                OpenedAt = DateTime.Now,
            });

            dbc.SaveChanges();

            return Ok(new
            {
                message = "Transaction Success",
                uniqueCode = code
            });
        }

        [HttpGet("{uniqueCode}/Orders")]
        public IActionResult getOrder(string uniqueCode)
        {
            var transaction = dbc.Transactions.FirstOrDefault(t => t.UniqueCode == uniqueCode);

            if (transaction == null)
            {
                return Helper.err("Transaction not found", 404);
            }

            var order = dbc.Orders.Where(o => o.TransactionId == transaction.Id).Select(o => new
            {
                OrderID = o.Id,
                Amount = o.Amount,
                OrderItem = dbc.OrderItems.Include(oi => oi.Item).Where(oi => oi.OrderId == o.Id).Select(oi => new
                {
                    Name = oi.Item.Name,
                    Quantity = oi.Quantity,
                    Price = oi.Price,
                    Status = oi.Status
                }).ToList()
            }).ToList();

            return Ok(new
            {
                uniqueCode = transaction.UniqueCode,
                data = order
            });
        }

        [HttpPost("{uniqueCode}/Pay")]
        [Authorize]
        public IActionResult pay(string uniqueCode)
        {
            if (!User.IsInRole("Cashier"))
            {
                return Helper.err("Only cashier can pay", 403);
            }

            var transaction = dbc.Transactions.FirstOrDefault(t => t.UniqueCode == uniqueCode);
            if (transaction == null)
            {
                return Helper.err("Transaction not found", 404);
            }

            if(transaction.ClosedAt != null)
            {
                return Helper.err("Transaction is already paid", 400);
            }

            decimal totalAmount = dbc.Orders.Where(o => o.TransactionId == transaction.Id).Sum(o => o.Amount);

            transaction.TotalAmount = totalAmount;
            transaction.ClosedAt = DateTime.Now;

            dbc.SaveChanges();

            return Helper.msg("Transaction payment success");

        }

        [HttpPut("{uniqueCode}/Orders/{orderId}/Items/{itemId}/Status")]
        [Authorize]
        public IActionResult update(string uniqueCode, string orderId, string itemId, string status)
        {
            if(!User.IsInRole("Chef") && !User.IsInRole("Waiter"))
            {
                return Helper.err("Only chef and waiter can update status", 403);
            }

            var transaction = dbc.Transactions.FirstOrDefault(t => t.UniqueCode == uniqueCode);
            if (transaction == null)
            {
                return Helper.err("Transaction not found", 404);
            }

            var order = dbc.Orders.FirstOrDefault(o => o.Id == Guid.Parse(orderId));
            if(order == null)
            {
                return Helper.err("Order not found", 404);
            }

            var item = dbc.Items.FirstOrDefault(o => o.Id == Guid.Parse(itemId));
            if (item == null)
            {
                return Helper.err("Order not found", 404);
            }

            if (string.IsNullOrEmpty(status))
            {
                return Helper.err("Status cannot empty");
            }

            var orderItem = dbc.OrderItems.Where(oi => oi.OrderId == order.Id && oi.ItemId == item.Id).FirstOrDefault();

            if(orderItem == null)
            {
                return Helper.err("Order Item not found", 404);
            }

            orderItem.Status = status;

            dbc.SaveChanges();

            return Helper.msg("Update status success");

        }


    }
}
