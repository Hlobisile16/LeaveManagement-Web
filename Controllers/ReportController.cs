using Google.Apis.Auth.OAuth2;
using Google.Cloud.Firestore;
using LeaveManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text;

namespace LeaveManagementSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ReportController : Controller
    {
        private readonly FirestoreDb db;

        public ReportController()
        {
            string path = Path.Combine(Directory.GetCurrentDirectory(), "Services", "firebase-service-key.json");

            var credential = GoogleCredential.FromFile(path);
            db = new FirestoreDbBuilder
            {
                ProjectId = "leave-management-system-386a4",
                Credential = credential
            }.Build();
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var applications = new List<Application>();

            try
            {
                CollectionReference collRef = db.Collection("leaveApplications");
                var snapshot = await collRef.GetSnapshotAsync();

                foreach (var doc in snapshot.Documents)
                {
                    applications.Add(doc.ConvertTo<Application>());
                }

                ViewBag.Total = applications.Count;
                ViewBag.Approved = applications.Count(a => a.Status == "Approved");
                ViewBag.Rejected = applications.Count(a => a.Status == "Rejected");
                ViewBag.Pending = applications.Count(a => a.Status == "Pending");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error loading report data: " + ex.Message;
            }

            return View(applications);
        }

        [HttpGet]
        public async Task<FileResult> DownloadCsv()
        {
            var applications = new List<Application>();

            try
            {
                CollectionReference collRef = db.Collection("leaveApplications");
                var snapshot = await collRef.GetSnapshotAsync();

                foreach (var doc in snapshot.Documents)
                {
                    applications.Add(doc.ConvertTo<Application>());
                }

                var csv = "ApplicationID,EmployeeName,Department,LeaveType,StartDate,EndDate,Status\n";

                foreach (var app in applications)
                {
                    csv += $"{app.ApplicationID},{app.EmployeeName},{app.Department},{app.LeaveType}," +
                           $"{app.StartDate:yyyy-MM-dd},{app.EndDate:yyyy-MM-dd},{app.Status}\n";
                }

                var bytes = Encoding.UTF8.GetBytes(csv);
                return File(bytes, "text/csv", $"LeaveReport_{DateTime.Now:yyyyMMdd}.csv");
            }
            catch (Exception ex)
            {
                var bytes = Encoding.UTF8.GetBytes("Error generating report: " + ex.Message);
                return File(bytes, "text/plain", "ErrorReport.txt");
            }
        }
    }
}
