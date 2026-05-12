using Google.Cloud.Firestore;

namespace LeaveManagementSystem.Models;

[FirestoreData]
public class Application
{
    [FirestoreProperty("applicationid")]
    public string ApplicationID { get; set; }

    [FirestoreProperty("employeeId")]
    public string EmployeeID { get; set; }

    [FirestoreProperty("employeeName")]
    public string EmployeeName { get; set; }

    [FirestoreProperty("department")]
    public string Department { get; set; }

    [FirestoreProperty("leaveType")]
    public string LeaveType { get; set; }

    [FirestoreProperty("startDate")]
    public Timestamp StartDate { get; set; }

    [FirestoreProperty("endDate")]
    public Timestamp EndDate { get; set; }

    [FirestoreProperty("reason")]
    public string Reason { get; set; }

    [FirestoreProperty("status")] // Overall status
    public string Status { get; set; } // Pending / Approved / Rejected

    [FirestoreProperty("currentLevel")]
    public string CurrentLevel { get; set; } // Supervisor or HOD

    [FirestoreProperty("supervisorStatus")]
    public string SupervisorStatus { get; set; } // Pending / Approved / Rejected

    [FirestoreProperty("hodStatus")]
    public string HODStatus { get; set; } // Pending / Approved / Rejected

    [FirestoreProperty("feedbackBySupervisor")]
    public string FeedbackBySupervisor { get; set; }

    [FirestoreProperty("feedbackByHOD")]
    public string FeedbackByHOD { get; set; }
    [FirestoreProperty("EmployeeId")]
    public string EmployeeId { get; set; }
}
