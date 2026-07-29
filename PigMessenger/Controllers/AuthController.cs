using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PigMessenger.Models;
//using PusherServer;
using System.Reflection;
using PigMessenger.Models;
using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Newtonsoft.Json.Linq;
using Microsoft.AspNetCore.Authorization;

namespace PigMessenger.Controllers
{
    public class AuthController : Controller
    {
        //private Pusher pusher;

        //class constructor
        public AuthController()
        {
            /*
                app_id = "2133312"
                key = "e5d4af88d6d087c8265d"
                secret = "79209eb52c336aa64226"
                cluster = "eu"
             */

            /*
            options.Cluster = "PUSHER_APP_CLUSTER";
            pusher = new Pusher(
               "PUSHER_APP_ID",
               "PUSHER_APP_KEY",
               "PUSHER_APP_SECRET",
               options
           );
            */


            /*
            var options = new PusherOptions();
            options.Cluster = "eu";
            pusher = new Pusher(
               "2133312",
               "e5d4af88d6d087c8265d",
               "79209eb52c336aa64226",
               options
           );
            */

        }
        /*
        [HttpPost]
        public IActionResult Index(string username)
        {
            return View("Index", username);
        }
        */

        private string GenerateJwtToken(string username)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, username)
                // Добавьте другие claims при необходимости
            };

            var jwt_token = new JwtSecurityToken(
            issuer: AuthOptions.ISSUER,
            audience: AuthOptions.AUDIENCE,
            claims: claims,
            expires: DateTime.UtcNow.Add(TimeSpan.FromMinutes(2)), // время действия 2 минуты
            signingCredentials: new SigningCredentials(AuthOptions.GetSymmetricSecurityKey(), SecurityAlgorithms.HmacSha256));

            return new JwtSecurityTokenHandler().WriteToken(jwt_token);
        }

        [HttpPost]
        public IActionResult Login(string user_name, string password)
        {
            //string user_name = Request.Form["username"];

            if (user_name.Trim() == "" || password.Trim() == "")
                return Redirect("/");
            
            using (var db = new Models.ChatContext())
            {

                User user = db.Users.FirstOrDefault(u => u.name == user_name);

                if (user == null)
                    return Redirect("/");
                

                if (!ValidatePassword(password, user.psw))
                    return Redirect("/");

                HttpContext.Session.SetJson("user", user);
                //Session["user"] = user;
            }

            var token = GenerateJwtToken(user_name);
            HttpContext.Session.SetString("JwtToken", token);
            return Ok(new { Token = token });
            //return Redirect("/chat");
            //return View();
        }


        public string PasswordEncryption(string password)
        {
            // 1.-Create the salt value with a cryptographic PRNG
            byte[] salt;
            new RNGCryptoServiceProvider().GetBytes(salt = new byte[20]);
            // 2.-Create the RFC2898DeriveBytes and get the hash value
            var pbkdf2 = new Rfc2898DeriveBytes(password, salt, 10000);
            byte[] hash = pbkdf2.GetBytes(20);
            // 3.-Combine the salt and password bytes for later use
            byte[] hashBytes = new byte[40];
            Array.Copy(salt, 0, hashBytes, 0, 20);
            Array.Copy(hash, 0, hashBytes, 20, 20);
            // 4.-Turn the combined salt+hash into a string for storage
            return Convert.ToBase64String(hashBytes);
        }

        public bool ValidatePassword(string password, string hashPass)
        {
            try
            {
                //Extract the bytes from stored hash
                byte[] hashBytes = Convert.FromBase64String(hashPass);
                // Get the salt
                byte[] salt = new byte[20];
                Array.Copy(hashBytes, 0, salt, 0, 20);
                // Compute the hash on the password the user entered
                var pbkdf2 = new Rfc2898DeriveBytes(password, salt, 10000);
                byte[] hash = pbkdf2.GetBytes(20);
                // compare the results
                for (int i = 0; i < 20; i++)
                {
                    if (hashBytes[i + 20] != hash[i])
                        return false;
                }
                return true;
            }
            catch {  return false; }
        }
        


        [HttpPost]
        public IActionResult Create(string user_name, string password)
        {
            var pwdHash = PasswordEncryption(password);
            if (user_name.Trim() == "" || password.Trim() =="")
            {
                return Redirect("/");
            }


            using (var db = new Models.ChatContext())
            {

                User user = db.Users.FirstOrDefault(u => u.name == user_name);

                if (user == null)
                {
                    user = new User { name = user_name, psw = pwdHash, created_at = DateTime.UtcNow };

                    db.Users.Add(user);
                    db.SaveChanges();
                }
                else //409
                    return Conflict(new
                    {
                        error = "UserAlreadyExists",
                        message = "Такой пользователь уже существует"
                    });

                //HttpContext.Session.SetJson("user", user);
            }

            //return Redirect("/chat");
            //return View("Chat/Index", user_name);

            //return Ok(new { message = "Пользователь создан", user_name });
            return CreatedAtAction(user_name, user_name); //201
        }

        [Authorize]
        [HttpGet]
        public IActionResult Logout()
        {
            HttpContext.Session.SetJson("user", null);
            return Redirect("/");
        }
        /*
        [HttpGet]
        [Route("logout")] // Этот метод будет вызван после успешного /api/account/logout-api
        public IActionResult Logout()
        {
            return Redirect("/");
        }
        */
        /*
        public JsonResult AuthForChannel(string channel_name, string socket_id)
        {
            var currentUser = HttpContext.Session.GetJson<User>("user");
            if (currentUser == null)
            {
                return Json(new { status = "error", message = "User is not logged in" });
            }

            //var currentUser = (Models.User)user;

            if (channel_name.IndexOf("presence") >= 0)
            {

                var channelData = new PresenceChannelData()
                {
                    user_id = currentUser.id.ToString(),
                    user_info = new
                    {
                        id = currentUser.id,
                        name = currentUser.name
                    },
                };

                var presenceAuth = pusher.Authenticate(channel_name, socket_id, channelData);

                return Json(presenceAuth);

            }

            if (channel_name.IndexOf(currentUser.id.ToString()) == -1)
            {
                return Json(new { status = "error", message = "User cannot join channel" });
            }

            var auth = pusher.Authenticate(channel_name, socket_id);

            return Json(auth);


        }
        */


    }
}
