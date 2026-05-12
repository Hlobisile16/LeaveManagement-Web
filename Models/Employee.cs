using Google.Cloud.Firestore;

namespace LeaveManagementSystem.Models
{
    [FirestoreData]
    public class Employee
    {
        [FirestoreProperty("employeeID")]
        public string EmployeeID { get; set; }

        [FirestoreProperty("firstname")]
        public string FirstName { get; set; }

        [FirestoreProperty("lastname")]
        public string LastName { get; set; }

        [FirestoreProperty("department")]
        public string Department { get; set; }

        [FirestoreProperty("gender")]
        public string Gender { get; set; }

        [FirestoreProperty("cellNumbers")]
        public string CellNumbers { get; set; }

        [FirestoreProperty("email")]
        public string Email { get; set; }

        [FirestoreProperty("password")]
        public string Password { get; set; }  // Optional: remove if you don’t store passwords in Firestore

        [FirestoreProperty("role")]
        public string Role { get; set; }

        [FirestoreProperty("isregistered")]
        public bool IsRegistered { get; set; } = false;
    }
}
