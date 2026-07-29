using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PigMessenger.Models;
using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Claims;
using System.Text;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace PigMessenger.Middleware
{
    public class ChatWebSocketMiddleware
    {
        private static ConcurrentDictionary<string, WebSocket> _sockets = new ConcurrentDictionary<string, WebSocket>();

        private readonly RequestDelegate _next;

        public ChatWebSocketMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public bool ValidateJwtToken(string token, out ClaimsPrincipal principal)
        {
            principal = null;

            var tokenHandler = new JwtSecurityTokenHandler();
            var key = AuthOptions.GetSymmetricSecurityKey(); //new SymmetricSecurityKey(Encoding.UTF8.GetBytes("your-secret-key"));

            try
            {
                principal = tokenHandler.ValidateToken(token, new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = key,
                    ValidateIssuer = true, // можно отключить, если не используете issuer
                    ValidateAudience = true, // аналогично
                    ValidateLifetime = true, // проверка срока действия
                    ClockSkew = TimeSpan.Zero // строгое время (без допусков)
                }, out _);

                return true;
            }
            catch (SecurityTokenExpiredException)
            {
                Console.WriteLine("Токен истёк");
                return false;
            }
            catch (SecurityTokenInvalidSignatureException)
            {
                Console.WriteLine("Неверная подпись токена");
                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка валидации: {ex.Message}");
                return false;
            }
        }


        public async Task Invoke(HttpContext context)
        {
            /*
            var token = context.Session.GetString("JwtToken");
            if (!string.IsNullOrEmpty(token))
            {
                //return Redirect("/login");
                context.Request.Headers.Add("Authorization", $"Bearer {token}");
            }*/

            if (context.Request.Path.StartsWithSegments("/logout"))
            {
                string str_user_id = context.Request.Path.Value.Replace("/logout/", "");
                if (str_user_id!="undefined")
                {
                    int user_id = Convert.ToInt32(str_user_id);
                    await ClearSocket(context, user_id);
                }
            }

            if (!context.WebSockets.IsWebSocketRequest)
            {
                await _next.Invoke(context);
                return;
            }



            // Валидируем токен
            //var isValid = ValidateJwtToken(token, out var principal);
            //var userId = principal.FindFirst(ClaimTypes.Name)?.Value;
            //if (!isValid) { return; }

            CancellationToken ct = context.RequestAborted;
            WebSocket currentSocket = await context.WebSockets.AcceptWebSocketAsync();
            var socketId = Guid.NewGuid().ToString();
            var userId = context.Request.Query["user_id"];

            _sockets.TryAdd(userId + " " + socketId, currentSocket);
            //рассылка статуса
            foreach (var socket in _sockets)
            {
                if (socket.Value.State != WebSocketState.Open)
                {
                    continue;
                }
                var parts=socket.Key.Split(' ');
                await SendStringAsync(socket.Value, "status:1:" + userId, ct);
                await SendStringAsync(currentSocket, "status:1:" + parts[0], ct);


            }



            while (true)
            {
                if (ct.IsCancellationRequested)
                {
                    break;
                }

                var response = await ReceiveStringAsync(currentSocket, ct);
                if (string.IsNullOrEmpty(response))
                {
                    if (currentSocket.State != WebSocketState.Open)
                    {
                        break;
                    }

                    continue;
                }

                var messageObject = JsonConvert.DeserializeObject<Conversation>(response);

                // write our msg to database 
                using (var db = new Models.ChatContext())
                {
                    db.Conversations.Add(messageObject);
                    db.SaveChanges();
                }

                // some kind of network delay
                //await Task.Delay(3000);

                //find sockets we wanna send to



                foreach (var socket in _sockets)
                {
                    if (socket.Value.State != WebSocketState.Open)
                    {
                        continue;
                    }

                    if (socket.Key.StartsWith(messageObject.sender_id.ToString() + " ") || socket.Key.StartsWith(messageObject.receiver_id.ToString() + " "))
                        await SendStringAsync(socket.Value, messageObject.sender_id + ":" + messageObject.receiver_id + ":" + messageObject.message + ":" + messageObject.id, ct);
                }
            }

            WebSocket dummy;
            _sockets.TryRemove(userId + " " + socketId, out dummy);
            //рассылка статуса
            foreach (var socket in _sockets)
            {
                if (socket.Value.State != WebSocketState.Open || !socket.Key.StartsWith(userId + " "))
                {
                    continue;
                }

                await SendStringAsync(socket.Value, "status:0:" + userId, ct);
            }

            await currentSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closing", ct);
            currentSocket.Dispose();
        }
        


        private static async Task ClearSocket(HttpContext context, int userId)
        {
            WebSocket dummy;
            CancellationToken ct = context.RequestAborted;
            bool isUserStillActive = false;
            
            //составим список закрытых сокетов
            List<string> closedSockets = new List<string>();
            foreach (var socket in _sockets)
            {
                var state = socket.Value.State;
                var openState = WebSocketState.Open;
                if (state != openState)
                    closedSockets.Add(socket.Key);
                else
                {//определим остались ли для этого нашего юзера активные сокеты
                    if (socket.Key.StartsWith(userId + " "))
                        isUserStillActive = true;
                }
            }
                



            //зачистка неактивных сокетов
            foreach (var socketkey in closedSockets)
            {
                WebSocket currentSocket = _sockets[socketkey];
                //await currentSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closing", ct);
                currentSocket.Dispose();
                _sockets.TryRemove(socketkey, out dummy);
            }    
            
            
            //рассылка статуса
            if(!isUserStillActive)
                foreach (var socket in _sockets)
                    await SendStringAsync(socket.Value, "status:0:" + userId, ct);
        }
        



        private static Task SendStringAsync(WebSocket socket, string data, CancellationToken ct = default(CancellationToken))
        {
            var buffer = Encoding.UTF8.GetBytes(data);
            var segment = new ArraySegment<byte>(buffer);
            return socket.SendAsync(segment, WebSocketMessageType.Text, true, ct);
        }

        private static async Task<string> ReceiveStringAsync(WebSocket socket, CancellationToken ct = default(CancellationToken))
        {
            var buffer = new ArraySegment<byte>(new byte[8192]);
            using (var ms = new MemoryStream())
            {
                WebSocketReceiveResult result;
                do
                {
                    ct.ThrowIfCancellationRequested();

                    result = await socket.ReceiveAsync(buffer, ct);
                    ms.Write(buffer.Array, buffer.Offset, result.Count);
                }
                while (!result.EndOfMessage);

                ms.Seek(0, SeekOrigin.Begin);
                if (result.MessageType != WebSocketMessageType.Text)
                {
                    return null;
                }

                // Encoding UTF8: https://tools.ietf.org/html/rfc6455#section-5.6
                using (var reader = new StreamReader(ms, Encoding.UTF8))
                {
                    return await reader.ReadToEndAsync();
                }
            }
        }
    }
}
