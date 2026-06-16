using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using SushiWebAPI.Data;
using SushiWebAPI.Models;
using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace SushiWebAPI.Controller
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {

        private readonly SushiContext dbc;
        public AuthController(SushiContext context)
        {
            dbc = context;
        }

        //eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJ1c2VySWQiOiJlMjkxZDk0Ny0wODk4LTQyNGEtODc2Mi1kZjk2YzJlNWE1ZDMiLCJ1c2VybmFtZSI6ImZjZXJpdGgwIiwicm9sZSI6IkNhc2hpZXIiLCJleHAiOjE3ODIxMTM0MDV9.Gw8poyVZKCZhKJun_twjfMR2l5v49wK03TJN-d17oeQ

        [HttpPost("SignIn")]
        public IActionResult login(LoginResult result)
        {
            var password = HashPassword(result.password);

            var user = dbc.Users.FirstOrDefault(u => u.Username == result.username && u.PasswordHash == password);

            if(user == null)
            {
                return Helper.err("Username or password is wrong");
            }

            var token = generateJwtToken(user);

            return Ok(new
            {
                message = "Login success",
                data = new
                {
                    userId = user.Id,
                    username = user.Username,
                    role = user.Role,
                    token
                }
            });

        }

        [HttpGet("Me")]
        [Authorize]
        public IActionResult get()
        {
            var userId = User.FindFirstValue("userId").ToString();

            var user = dbc.Users.Select(u => new
            {
                userId = u.Id,
                username = u.Username,
                fullName = u.FullName,
                email = u.Email,
                phone = u.PhoneNumber,
                role = u.Role
            }).Where(u => u.userId.ToString() == userId).FirstOrDefault();

            return Ok(new
            {
                data = user
            });
        }

        private string HashPassword(string password)
        {
            var hashedBytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
            return BitConverter.ToString(hashedBytes).Replace("-", "").ToLower();
        }

        private string generateJwtToken(User user)
        {
           var claims = new Claim[]
           {
               new Claim("userId", user.Id.ToString()),
               new Claim("username", user.Username),
               new Claim("role", user.Role)
           };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("iiiissssss_looo0000nggggg_coooo0de"));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var token = new JwtSecurityToken(claims: claims, expires: DateTime.Now.AddDays(7), signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public class LoginResult
        {
            [Required] public string username { get; set; }
            [Required] public string password { get; set; }
        }

    }
}
