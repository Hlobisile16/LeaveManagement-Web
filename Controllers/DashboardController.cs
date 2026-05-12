using Microsoft.AspNetCore.Mvc;
using Google.Cloud.Firestore;
using Google.Apis.Auth.OAuth2;
using LeaveManagementSystem.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace LeaveManagementSystem.Controllers
{
    public class DashboardController : Controller
    {
        private const string firestoreProjectId = "leave-management-system-386a4";
        private readonly FirestoreDb db;

        public DashboardController()
        {
            string path = Path.Combine(Directory.GetCurrentDirectory(), "Services", "firebase-service-key.json");
            var credential = GoogleCredential.FromFile(path);

            db = new FirestoreDbBuilder
            {
                ProjectId = firestoreProjectId,
                Credential = credential
            }.Build();
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                // ======== Fetch leave applications ========
                var leaveSnapshot = await db.Collection("leaveApplications").GetSnapshotAsync();
                var allLeaves = leaveSnapshot.Documents.Select(d => d.ConvertTo<Application>()).ToList();

                // ======== Fetch employees ========
                var employeeSnapshot = await db.Collection("employees").GetSnapshotAsync();
                int totalEmployees = employeeSnapshot.Count;

                // ======== Compute stats ========
                int pendingLeaves = allLeaves.Count(x => x.Status == "Pending");
                int approvedLeaves = allLeaves.Count(x => x.Status == "Approved");
                int rejectedLeaves = allLeaves.Count(x => x.Status == "Rejected");

                // ======== Count departments ========
                var departmentList = employeeSnapshot.Documents
                    .Select(d => d.ContainsField("department") ? d.GetValue<string>("department") : "Unknown")
                    .Distinct()
                    .ToList();
                int totalDepartments = departmentList.Count;

                // ======== Monthly summary (use startdate instead of CreatedAt) ========
                var monthlySummary = allLeaves
      .Where(x => x.StartDate != null)
      .GroupBy(x => x.StartDate.ToDateTime().Month)
      .Select(g => new { Month = g.Key, Count = g.Count() })
      .OrderBy(g => g.Month)
      .ToDictionary(x => x.Month, x => x.Count);

                // ======== Department distribution ========
                var departmentDistribution = allLeaves
                    .Where(x => !string.IsNullOrEmpty(x.Department))
                    .GroupBy(x => x.Department)
                    .Select(g => new { Department = g.Key, Count = g.Count() })
                    .ToDictionary(x => x.Department, x => x.Count);

                // ======== Pass to View ========
                ViewBag.TotalEmployees = totalEmployees;
                ViewBag.PendingLeaves = pendingLeaves;
                ViewBag.ApprovedLeaves = approvedLeaves;
                ViewBag.Departments = totalDepartments;
                ViewBag.MonthlySummary = monthlySummary;
                ViewBag.DepartmentDistribution = departmentDistribution;
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Failed to load dashboard data: " + ex.Message;
            }

            return View();
        }
    }
}
