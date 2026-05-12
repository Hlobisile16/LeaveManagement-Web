using Google.Cloud.Firestore;
using Google.Apis.Auth.OAuth2;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace LeaveManagementSystem.Services
{
    public class NotificationService
    {
        private readonly FirestoreDb _db;

        public NotificationService()
        {
            string path = Path.Combine(Directory.GetCurrentDirectory(), "Services", "firebase-service-key.json");
            var credential = GoogleCredential.FromFile(path);

            _db = new FirestoreDbBuilder
            {
                ProjectId = "leave-management-system-386a4",
                Credential = credential
            }.Build();
        }

        // ✅ Sends a notification to one user
        public async Task SendNotificationAsync(string userId, string title, string message)
        {
            if (string.IsNullOrEmpty(userId))
            {
                Console.WriteLine("⚠️ Skipped notification because userId is null.");
                return;
            }

            try
            {
                var notification = new Dictionary<string, object>
                {
                    { "NotificationId", Guid.NewGuid().ToString() },
                    { "UserId", userId.Trim() },
                    { "Title", title ?? "Notification" },
                    { "Message", message ?? "" },
                    { "IsRead", false },
                    { "Timestamp", Timestamp.FromDateTime(DateTime.UtcNow) }
                };

                await _db.Collection("notifications").AddAsync(notification);
                Console.WriteLine($"✅ Notification sent to {userId}: {title}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️ Error sending notification: {ex.Message}");
            }
        }

        // ✅ Bulk send for multiple users (HODs/Supervisors)
        public async Task SendBulkNotificationAsync(IEnumerable<string> userIds, string title, string message)
        {
            foreach (var userId in userIds)
            {
                await SendNotificationAsync(userId, title, message);
            }
        }
    }
}
