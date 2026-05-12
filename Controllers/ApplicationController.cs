using Google.Cloud.Firestore;
using Google.Apis.Auth.OAuth2;
using LeaveManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using LeaveManagementSystem.Services;


namespace LeaveManagementSystem.Controllers
{
    [Authorize]
    public class ApplicationController : Controller
    {
        private const string firestoreProjectId = "leave-management-system-386a4";
        private readonly FirestoreDb db;

        public ApplicationController()
        {
            string path = Path.Combine(Directory.GetCurrentDirectory(), "Services", "firebase-service-key.json");
            var credential = GoogleCredential.FromFile(path);
            db = new FirestoreDbBuilder
            {
                ProjectId = firestoreProjectId,
                Credential = credential
            }.Build();
        }
        [Authorize(Roles = "Admin,Supervisor,HOD")]
        public async Task<IActionResult> Index()
        {
            var apps = new List<Application>();

            try
            {
                var snapshot = await db.Collection("leaveApplications").GetSnapshotAsync();
                foreach (var doc in snapshot.Documents)
                {
                    var app = doc.ConvertTo<Application>();
                    app.ApplicationID = doc.Id;
                    apps.Add(app);
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error loading applications: " + ex.Message;
            }

            // Return the Index view (the one you showed)
            return View("Index", apps);
        }
        // ==============================
        // ✅ SUPERVISOR PANEL
        // ==============================
        [Authorize(Roles = "Supervisor,Admin")]
        public async Task<IActionResult> SupervisorPanel()
        {
            var apps = new List<Application>();
            try
            {
                var snapshot = await db.Collection("leaveApplications").GetSnapshotAsync();
                foreach (var doc in snapshot.Documents)
                {
                    var app = doc.ConvertTo<Application>();
                    app.ApplicationID = doc.Id;

                    // Supervisor only sees applications at supervisor level
                    if (app.CurrentLevel == "Supervisor")
                        apps.Add(app);
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error loading Supervisor Panel: " + ex.Message;
            }

            return View("SupervisorPanel", apps);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "HOD,Admin")]
        public async Task<IActionResult> ReviewDecision(string id, string feedback, string status)
        {
            if (string.IsNullOrEmpty(id))
            {
                TempData["Error"] = "Invalid Application ID.";
                return RedirectToAction("HODPanel");
            }

            try
            {
                var docRef = db.Collection("leaveApplications").Document(id);
                var snapshot = await docRef.GetSnapshotAsync();

                if (!snapshot.Exists)
                {
                    TempData["Error"] = "Application not found.";
                    return RedirectToAction("HODPanel");
                }

                var updates = new Dictionary<string, object>
                {
                    { "hodStatus", status },
                    { "feedbackByHOD", feedback },
                    { "updatedOn", Timestamp.FromDateTime(DateTime.UtcNow) },
                    { "currentLevel", null },
                    { "status", status == "Accepted" ? "Approved" : "Rejected" }
                };

                await docRef.UpdateAsync(updates);

                TempData["Success"] = $"Application {status} by HOD.";
                return RedirectToAction("HODPanel");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error updating application: " + ex.Message;
                return RedirectToAction("HODPanel");
            }
        }


        // ==============================
        // ✅ HOD PANEL
        // ==============================
        [Authorize(Roles = "HOD,Admin")]
        public async Task<IActionResult> HODPanel()
        {
            var apps = new List<Application>();
            try
            {
                var snapshot = await db.Collection("leaveApplications").GetSnapshotAsync();
                foreach (var doc in snapshot.Documents)
                {
                    var app = doc.ConvertTo<Application>();
                    app.ApplicationID = doc.Id;

                    // HOD only sees applications that are at HOD level and not yet reviewed
                    if (app.CurrentLevel == "HOD" && app.HODStatus == "Pending")
                        apps.Add(app);
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error loading HOD Panel: " + ex.Message;
            }

            return View("HODPanel", apps);
        }

        // ==============================
        // ✅ UPDATE STATUS (Supervisor + HOD)
        // ==============================
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Supervisor,HOD")]
        public async Task<IActionResult> UpdateStatus(string id, string status)
        {
            if (string.IsNullOrEmpty(id))
            {
                TempData["Error"] = "Invalid Application ID.";
                return RedirectToAction("SupervisorPanel");
            }

            try
            {
                var docRef = db.Collection("leaveApplications").Document(id);
                var snapshot = await docRef.GetSnapshotAsync();
                if (!snapshot.Exists)
                {
                    TempData["Error"] = "Application not found.";
                    return RedirectToAction("SupervisorPanel");
                }

                var app = snapshot.ConvertTo<Application>();
                var updates = new Dictionary<string, object>();
                var notifier = new NotificationService();

                // ===============================
                // ✅ SUPERVISOR FLOW
                // ===============================
                if (User.IsInRole("Supervisor"))
                {
                    updates["supervisorStatus"] = status;
                    updates["feedbackBySupervisor"] = $"Supervisor {status} the application.";
                    updates["updatedOn"] = Timestamp.FromDateTime(DateTime.UtcNow);
                    updates["currentLevel"] = "HOD";
                    updates["status"] = "Pending HOD Review";
                    await docRef.UpdateAsync(updates);

                    // ✅ Send notification to all HODs in the same department
                    var hodSnapshot = await db.Collection("employees")
                        .WhereEqualTo("role", "HOD")
                        .WhereEqualTo("department", app.Department)
                        .GetSnapshotAsync();

                    foreach (var hodDoc in hodSnapshot.Documents)
                    {
                        var hodId = hodDoc.ContainsField("employeeID")
                            ? hodDoc.GetValue<string>("employeeID")
                            : null;

                        if (!string.IsNullOrEmpty(hodId))
                        {
                            await notifier.SendNotificationAsync(
                                userId: hodId,
                                title: "New Application for Review",
                                message: $"A leave application ({app.LeaveType}) from {app.EmployeeID ?? "an employee"} needs your review."
                            );
                        }
                    }

                    TempData["Success"] = $"Application {status} by Supervisor. Sent for HOD review.";
                    return RedirectToAction("SupervisorPanel");
                }

                // ===============================
                // ✅ HOD FLOW
                // ===============================
                if (User.IsInRole("HOD"))
                {
                    updates["hodStatus"] = status;
                    updates["feedbackByHOD"] = $"HOD {status} the application.";
                    updates["updatedOn"] = Timestamp.FromDateTime(DateTime.UtcNow);
                    updates["currentLevel"] = null;
                    updates["status"] = status == "Accepted" ? "Approved by HOD" : "Rejected by HOD";
                    await docRef.UpdateAsync(updates);

                    // ✅ Send notification to Employee (Final decision)
                    var employeeId = app.EmployeeID ?? app.EmployeeId ?? "";
                    if (!string.IsNullOrEmpty(employeeId))
                    {
                        await notifier.SendNotificationAsync(
                            userId: employeeId,
                            title: "Leave Application Update",
                            message: $"Your leave application ({app.LeaveType}) from {app.StartDate.ToDateTime():d} to {app.EndDate.ToDateTime():d} has been {status.ToLower()} by the HOD."
                        );
                    }

                    TempData["Success"] = $"Application {status} by HOD.";
                    return RedirectToAction("HODPanel");
                }

                TempData["Error"] = "You are not authorized for this action.";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error updating status: " + ex.Message;
                return RedirectToAction("Index");
            }
        }



        // ==============================
        // ✅ REVIEW DETAILS PAGE
        // ==============================
        [Authorize(Roles = "Supervisor,HOD")]
        public async Task<IActionResult> Review(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                TempData["Error"] = "Missing Application ID.";
                return RedirectToAction("SupervisorPanel");
            }

            try
            {
                var docRef = db.Collection("leaveApplications").Document(id);
                var snapshot = await docRef.GetSnapshotAsync();

                if (!snapshot.Exists)
                {
                    TempData["Error"] = "Application not found.";
                    return RedirectToAction("SupervisorPanel");
                }

                var app = snapshot.ConvertTo<Application>();
                app.ApplicationID = id;
                return View("Review", app);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error loading review: " + ex.Message;
                return RedirectToAction("SupervisorPanel");
            }
        }
    }
}
