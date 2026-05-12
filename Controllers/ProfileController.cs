using Microsoft.AspNetCore.Mvc;
using Google.Cloud.Firestore;
using Google.Apis.Auth.OAuth2;
using System.IO;
using LeaveManagementSystem.Models;

namespace LeaveManagementSystem.Controllers
{
    public class ProfileController : Controller
    {
        private readonly FirestoreDb db;

        public ProfileController()
        {
            string path = Path.Combine(Directory.GetCurrentDirectory(), "Services", "firebase-service-key.json");
            GoogleCredential credential = GoogleCredential.FromFile(path);

            db = new FirestoreDbBuilder
            {
                ProjectId = "leave-management-system-386a4",
                Credential = credential
            }.Build();
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            try
            {
                var userEmail = HttpContext.Session.GetString("UserEmail");

                if (string.IsNullOrEmpty(userEmail))
                {
                    return RedirectToAction("Login", "Auth");
                }

                
                Query query = db.Collection("employees").WhereEqualTo("email", userEmail);
                QuerySnapshot snapshot = await query.GetSnapshotAsync();

                if (snapshot.Documents.Count == 0)
                {
                    ViewBag.Error = "Profile not found in Firestore.";
                    return View(null);
                }

                var doc = snapshot.Documents.First();
                var emp = new Employee
                {
                    EmployeeID = doc.ContainsField("employeeID") ? doc.GetValue<string>("employeeID") : "",
                    FirstName = doc.ContainsField("firstName") ? doc.GetValue<string>("firstName") : "",
                    LastName = doc.ContainsField("lastName") ? doc.GetValue<string>("lastName") : "",
                    Department = doc.ContainsField("department") ? doc.GetValue<string>("department") : "",
                    Gender = doc.ContainsField("gender") ? doc.GetValue<string>("gender") : "",
                    CellNumbers = doc.ContainsField("cellNumbers") ? doc.GetValue<string>("cellNumbers") : "",
                    Email = doc.ContainsField("email") ? doc.GetValue<string>("email") : "",
                    Role = doc.ContainsField("role") ? doc.GetValue<string>("role") : ""
                };

                return View(emp);
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Error loading profile: " + ex.Message;
                return View(null);
            }
        }
    }
}
