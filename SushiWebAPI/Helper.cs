using Microsoft.AspNetCore.Mvc;

namespace SushiWebAPI
{
    public class Helper
    {

        public static ObjectResult json(object? json, string msg= "", int code = 200)
        {
            return new ObjectResult(new { message = msg, json = json })
            {
                StatusCode = code
            };
        }

        public static ObjectResult err(string msg = "", int code = 422)
        {
            return json(null, msg, code);
        }

        public static ObjectResult msg(string msg = "", int code = 200)
        {
            return new ObjectResult(new { message = msg })
            {
                StatusCode = code
            };
        }

    }
}
