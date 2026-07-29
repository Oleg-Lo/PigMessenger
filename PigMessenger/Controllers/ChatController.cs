using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
//using PusherServer;
using PigMessenger.Models;
using System.Net.Sockets;

namespace PigMessenger.Controllers
{
    public class ChatController : Controller
    {
        //private Pusher pusher;
        public ChatController()
        {

            /*
            options.Cluster = "PUSHER_APP_CLUSTER";
            pusher = new Pusher(
              "PUSHER_APP_ID",
              "PUSHER_APP_KEY",
              "PUSHER_APP_SECRET", options);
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


        [Authorize]
        public IActionResult Index()
        {
            var currentUser = HttpContext.Session.GetJson<User>("user");
            if (currentUser == null)
            {
                return Redirect("/");
            }
            //var currentUser = (Models.User)Session["user"];
            using (var db = new Models.ChatContext())
            {
                ViewBag.allUsers = db.Users.Where(u => u.name != currentUser.name)
                                 .ToList();
            }
            ViewBag.currentUser = currentUser;
            
            return View("newIndex", currentUser.name);
        }

        [Authorize]
        public JsonResult ConversationWithContact(int contact)
        {
            var currentUser = HttpContext.Session.GetJson<User>("user");
            if (currentUser == null)
            {
                return Json(new { status = "error", message = "User is not logged in" });
            }
            //var currentUser = (Models.User)Session["user"];
            var conversations = new List<Models.Conversation>();
            using (var db = new Models.ChatContext())
            {
                conversations = db.Conversations.
                                  Where(c => (c.receiver_id == currentUser.id && c.sender_id == contact) || (c.receiver_id == contact && c.sender_id == currentUser.id))
                                  .OrderBy(c => c.created_at)
                                  .ToList();
            }
            return Json(new { status = "success", data = conversations });
        }


        [HttpPost]
        public JsonResult SendMessage()
        {
            var currentUser = HttpContext.Session.GetJson<User>("user");
            if (currentUser == null)
            {
                return Json(new { status = "error", message = "User is not logged in" });
            }
            //var currentUser = (User)Session["user"];

            string messageContent = Request.Form["message"];
            if (string.IsNullOrWhiteSpace(messageContent))
            {
                return Json(new { status = "error", message = "Message cannot be empty" });
            }

            var contact = Convert.ToInt32(Request.Form["contact"]);
            string socket_id = Request.Form["socket_id"];
            Conversation convo = new Conversation
            {
                sender_id = currentUser.id,
                message = messageContent,
                receiver_id = contact,
                created_at = DateTime.UtcNow
            };

            using (var db = new Models.ChatContext())
            {
                db.Conversations.Add(convo);
                db.SaveChanges();
            }
            var conversationChannel = getConvoChannel(currentUser.id, contact);
            /*
            pusher.TriggerAsync(
                  conversationChannel,
                  "new_message",
                  convo,
                  new TriggerOptions() { SocketId = socket_id });
            */
            return Json(convo);

        }

        [HttpPost]
        public JsonResult MessageDelivered(int message_id)
        {
            Conversation convo = null;
            using (var db = new Models.ChatContext())
            {
                convo = db.Conversations.FirstOrDefault(c => c.id == message_id);
                if (convo != null)
                {
                    convo.status = Conversation.messageStatus.Delivered;
                    //db.Entry(convo).State = System.Data.Entity.EntityState.Modified;
                    db.SaveChanges();
                }

            }
            string socket_id = Request.Form["socket_id"];
            var conversationChannel = getConvoChannel(convo.sender_id, convo.receiver_id);
            /*
            pusher.TriggerAsync(
              conversationChannel,
              "message_delivered",
              convo,
              new TriggerOptions() { SocketId = socket_id });
            */
            return Json(convo);
        }


        private String getConvoChannel(int user_id, int contact_id)
        {
            if (user_id > contact_id)
            {
                return "private-chat-" + contact_id + "-" + user_id;
            }
            return "private-chat-" + user_id + "-" + contact_id;
        }

        
    }
}
