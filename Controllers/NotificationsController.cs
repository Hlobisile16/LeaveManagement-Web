using Google.Cloud.Firestore;
using Google.Apis.Auth.OAuth2;
using LeaveManagementSystem.Models;
using Microsoft.AspNetCore.Mvc;

namespace LeaveManagementSystem.Controllers
{
    public class NotificationsController : Controller
    {
        private readonly FirestoreDb db;

        public NotificationsController()
        {
            string path = Path.Combine(Directory.GetCurrentDirectory(), "Services", "firebase-service-key.json");
            var credential = GoogleCredential.FromFile(path);
            db = new FirestoreDbBuilder
            {
                ProjectId = "leave-management-system-386a4",
                Credential = credential
            }.Build();
        }

        public async Task<IActionResult> Index(string UserId)
        {
            if (string.IsNullOrEmpty(UserId))
            {
                TempData["Error"] = "User not identified.";
                return View(new List<Notification>());
            }

            var notifications = new List<Notification>();

            try
            {
                var snapshot = await db.Collection("notifications")
                    .WhereEqualTo("UserId", UserId)
                    .OrderByDescending("Timestamp")
                    .GetSnapshotAsync();

                foreach (var doc in snapshot.Documents)
                {
                    notifications.Add(doc.ConvertTo<Notification>());
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Failed to load notifications: " + ex.Message;
            }

            return View(notifications);
        }

        [HttpPost]
        public async Task<IActionResult> MarkAsRead(string id)
        {
            if (string.IsNullOrEmpty(id))
                return RedirectToAction("Index");

            try
            {
                var docRef = db.Collection("notifications").Document(id);
                await docRef.UpdateAsync("IsRead", true);
            }
            catch { }

            return RedirectToAction("Index");
        }
        [HttpGet]
        public async Task<int> GetUnreadCount(string userId)
        {
            if (string.IsNullOrEmpty(userId))
                return 0;

            try
            {
                var snapshot = await db.Collection("notifications")
                    .WhereEqualTo("UserId", userId)
                    .WhereEqualTo("IsRead", false)
                    .GetSnapshotAsync();

                return snapshot.Count;
            }
            catch
            {
                return 0;
            }
        }

    }
}
