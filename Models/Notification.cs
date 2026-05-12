using Google.Cloud.Firestore;
using System;

namespace LeaveManagementSystem.Models
{
    [FirestoreData]
    public class Notification
    {
        [FirestoreProperty]
        public string NotificationId { get; set; }

        [FirestoreProperty]
        public string UserId { get; set; }

        [FirestoreProperty]
        public string Title { get; set; }

        [FirestoreProperty]
        public string Message { get; set; }

        [FirestoreProperty]
        public Timestamp Timestamp { get; set; } = Timestamp.FromDateTime(DateTime.UtcNow);

        [FirestoreProperty]
        public bool IsRead { get; set; }
    }
}
