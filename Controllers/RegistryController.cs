using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using LeaveManagementSystem.Models;
using System.Text.Json;
using Firebase.Auth;
using Google.Cloud.Firestore;
using Google.Apis.Auth.OAuth2;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System;

namespace LeaveManagementSystem.Controllers
{
    [Authorize(Roles = "Admin")] 
    public class RegistryController : Controller
    {
        private const string firebaseApiKey = "AIzaSyD3Wnt4csed5VtTSuydurBniJZokwG8oTs";
        private const string firestoreProjectId = "leave-management-system-386a4";

        private readonly FirestoreDb db;
        private readonly FirebaseAuthProvider authProvider;

        public RegistryController()
        {
            string path = Path.Combine(Directory.GetCurrentDirectory(), "Services", "firebase-service-key.json");
            GoogleCredential credential = GoogleCredential.FromFile(path);

            db = new FirestoreDbBuilder
            {
                ProjectId = firestoreProjectId,
                Credential = credential
            }.Build();

            authProvider = new FirebaseAuthProvider(new FirebaseConfig(firebaseApiKey));
        }

        public IActionResult Index()
        {
            return View();
        }

        
        [HttpGet]
        public async Task<IActionResult> RegisteredEmployees()
        {
            List<Employee> employees = new();

            try
            {
                var snapshot = await db.Collection("employees").GetSnapshotAsync();

                foreach (var doc in snapshot.Documents)
                {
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
                    employees.Add(emp);
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Unable to load employees: " + ex.Message;
            }

            return View(employees);
        }

       
        [HttpPost]
        public async Task<IActionResult> UploadCsv(IFormFile csvFile)
        {
            if (csvFile == null || csvFile.Length == 0)
            {
                TempData["Error"] = "Please select a CSV file!";
                return RedirectToAction("Index");
            }

            var employees = new List<Employee>();
            try
            {
                using var reader = new StreamReader(csvFile.OpenReadStream());
                bool firstLine = true;

                while (!reader.EndOfStream)
                {
                    var line = reader.ReadLine();
                    if (firstLine) { firstLine = false; continue; }

                    var values = line.Split(',');

                    // Skip invalid rows
                    if (values.Length < 9)
                        continue;

                    for (int i = 0; i < values.Length; i++)
                        values[i] = values[i].Trim().Trim('"');

                    employees.Add(new Employee
                    {
                        EmployeeID = values[0],
                        FirstName = values[1],
                        LastName = values[2],
                        Department = values[3],
                        Gender = values[4],
                        CellNumbers = values[5],
                        Email = values[6],
                        Password = values[7],
                        Role = values[8]
                    });
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error reading CSV: " + ex.Message;
                return RedirectToAction("Index");
            }

            ViewBag.EmployeeList = employees;
            ViewBag.EmployeeJson = JsonSerializer.Serialize(employees);
            return View("Index", employees);
        }

        [HttpPost]
        public async Task<IActionResult> RegisterEmployees(string employeesJson)
        {
            if (string.IsNullOrEmpty(employeesJson))
            {
                TempData["Error"] = "No employees selected for registration.";
                return RedirectToAction("Index");
            }

            var employees = JsonSerializer.Deserialize<List<Employee>>(employeesJson);
            if (employees == null || !employees.Any())
            {
                TempData["Error"] = "Failed to parse employees JSON.";
                return RedirectToAction("Index");
            }

            var errors = new List<string>();
            int successCount = 0;

            foreach (var emp in employees)
            {
                try
                {
              
                    var auth = await authProvider.CreateUserWithEmailAndPasswordAsync(
                        emp.Email,
                        emp.Password,
                        $"{emp.FirstName} {emp.LastName}",
                        true
                    );

                   
                    var docRef = db.Collection("employees").Document(auth.User.LocalId);
                    await docRef.SetAsync(new Dictionary<string, object>
                    {
                        { "employeeID", emp.EmployeeID },
                        { "firstName", emp.FirstName },
                        { "lastName", emp.LastName },
                        { "department", emp.Department },
                        { "gender", emp.Gender },
                        { "cellNumbers", emp.CellNumbers },
                        { "email", emp.Email },
                        { "role", emp.Role },
                        { "isregistered", true },
                        { "createdAt", DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss") }
                    });

                    successCount++;
                }
                catch (FirebaseAuthException ex) when (ex.Reason == AuthErrorReason.EmailExists)
                {
                    errors.Add($"{emp.Email} already exists in Firebase.");
                }
                catch (Exception ex)
                {
                    errors.Add($"Error registering {emp.Email}: {ex.Message}");
                }
            }

            if (errors.Any())
                TempData["Error"] = string.Join("<br/>", errors);
            if (successCount > 0)
                TempData["Success"] = $"{successCount} employee(s) registered successfully!";

            return RedirectToAction("Index");
        }
    }
}
