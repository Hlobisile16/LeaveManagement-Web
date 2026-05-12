using Microsoft.AspNetCore.Mvc;
using Firebase.Auth;
using Google.Cloud.Firestore;
using Google.Apis.Auth.OAuth2;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;
using System.IO;
using System.Threading.Tasks;
using System.Collections.Generic;
using System;
using LeaveManagementSystem.Models;

namespace LeaveManagementSystem.Controllers
{
    public class AuthController : Controller
    {
        private const string firebaseApiKey = "AIzaSyD3Wnt4csed5VtTSuydurBniJZokwG8oTs";
        private const string firestoreProjectId = "leave-management-system-386a4";
        private readonly FirestoreDb db;

        public AuthController()
        {
            string path = Path.Combine(Directory.GetCurrentDirectory(), "Services", "firebase-service-key.json");
            GoogleCredential credential = GoogleCredential.FromFile(path);

            db = new FirestoreDbBuilder
            {
                ProjectId = firestoreProjectId,
                Credential = credential
            }.Build();
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        public IActionResult AccessDenied()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(string email, string password)
        {
            var authProvider = new FirebaseAuthProvider(new FirebaseConfig(firebaseApiKey));
            try
            {
                
                var auth = await authProvider.SignInWithEmailAndPasswordAsync(email, password);
                var user = await authProvider.GetUserAsync(auth.FirebaseToken);

                
                Query query = db.Collection("employees").WhereEqualTo("email", email);
                QuerySnapshot snapshot = await query.GetSnapshotAsync();

                if (snapshot.Count == 0)
                {
                    ViewBag.Error = "User not registered in the system!";
                    return View();
                }

                var employeeDoc = snapshot.Documents[0];
                var employee = employeeDoc.ConvertTo<Employee>();

                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, employee.EmployeeID ?? user.LocalId),
                    new Claim(ClaimTypes.Name, $"{employee.FirstName} {employee.LastName}"),
                    new Claim(ClaimTypes.Email, email),
                    new Claim(ClaimTypes.Role, employee.Role ?? "Employee")
                };

                var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                var principal = new ClaimsPrincipal(identity);

                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

                
                HttpContext.Session.SetString("UserId", employee.EmployeeID);
                HttpContext.Session.SetString("UserEmail", email);
                HttpContext.Session.SetString("UserRole", employee.Role);
                HttpContext.Session.SetString("UserName", $"{employee.FirstName} {employee.LastName}");

                TempData["UserId"] = employee.EmployeeID;//added

                return employee.Role switch
                {
                    "Admin" => RedirectToAction("Index", "Dashboard"),
                    "Supervisor" => RedirectToAction("SupervisorPanel", "Application"),
                    "HOD" => RedirectToAction("HODPanel", "Application"),
                    _ => RedirectToAction("Index", "Dashboard")
                };
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Login failed: " + ex.Message;
                return View();
            }
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }
}
