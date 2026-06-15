using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;
using CompareAttribute = System.ComponentModel.DataAnnotations.CompareAttribute;

namespace TaskManagementSystem.Models
{
    public class LoginModel
    {
        [Required]
        public string Username { get; set; }
        [Required]
        public string Password { get; set; }
    }

    public class RegisterModel
    {
        [Required]
        public string Username { get; set; }
        [Required]
        public string Password { get; set; }
        [Required]
        [Compare("Password", ErrorMessage = "Password and Confirm Password must match.")]
        public string ConfirmPassword { get; set; }
        [Required]
        public string Role { get; set; }  
        [Required]
        public string UserFullName { get; set; }
        [Required]
        [EmailAddress(ErrorMessage = "Invalid Email Address")]
        public string Email { get; set; }
        [Required]
        [RegularExpression(@"^\d{10}$", ErrorMessage = "Mobile number must be exactly 10 digits")]
        public string PhoneNo { get; set; }
        [Required]
        public string Department { get; set; }
    }


    public class ManagerDashboardViewModel
    {
        public List<ProjectModel> Projects { get; set; }
        public List<TaskModel> Tasks { get; set; }

        public List<TaskAssignmentModel> AssignedTasks { get; set; }
        public List<TaskAssignmentModel> TaskAssignments { get; set; }

        public List<EmployeeListViewModel> EmployeeList { get; set; }

        /* ✅ PAGINATION SUPPORT */
        public int ProjectPage { get; set; }
        public int ProjectTotalPages { get; set; }

        public int TaskPage { get; set; }
        public int TaskTotalPages { get; set; }
    }

    public class EmployeeDashboardViewModel
    {
        public List<ProjectModel> Projects { get; set; }
        public List<TaskAssignmentModel> MyTasks { get; set; }

    }



    public class ProjectModel
    {
        // VERY IMPORTANT → string, because stored proc returns PR202501
        public string ProjectID { get; set; }

        [Required]
        public string ProjectName { get; set; }

        public string Description { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }

    public class TaskModel
    {
        public string TaskID { get; set; }

        [Required]
        public string ProjectID { get; set; }   // string because FK matches PR202501

        public string ProjectName { get; set; }
        public string TaskTitle { get; set; }
        public string Description { get; set; }
        public DateTime? EstimatedStartDate { get; set; }
        public DateTime? EstimatedEndDate { get; set; }

        public int TotalMinutes { get; set; }
       

    }

    public class TaskAssignmentModel
    {
        public int TaskAssignmentID { get; set; }

        [Required]
        public string TaskID { get; set; }
        public string TaskTitle { get; set; }


        [Required]
        public int EmpUserId { get; set; }  

        public string EmpFullName { get; set; }  

        [Required]
        public DateTime? ManagerStartDate { get; set; }

        [Required]
        public DateTime? ManagerEndDate { get; set; }

        public DateTime? EmployeeStartDate { get; set; }
        public DateTime? EmployeeEndDate { get; set; }
        public int? TotalMinutes { get; set; }

        [Required]
        public string Status { get; set; } = "Pending"; // Pending, Submitted, Rejected, Approved

        public string EmployeeRemark { get; set; }
        public string ManagerRemark { get; set; }

        public string EmployeeSubmissionNotes { get; set; }
        public string EmployeeSubmissionFilePath { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
    public class TaskAssignmentViewModel
    {
        public TaskAssignmentModel TaskAssignment { get; set; }
        public List<SelectListItem> Tasks { get; set; }
        public List<SelectListItem> Employees { get; set; }
    }
    public class EmployeeListViewModel
    {
        public int EmpUserId { get; set; }
        public string EmployeeName { get; set; }
    }
    public class EmployeeTaskDetailsViewModel
    {
        public int EmpUserId { get; set; }
        public string EmployeeName { get; set; }
        public string ProjectName { get; set; }
        public string TaskName { get; set; }
        public string Status { get; set; }

        // ✅ FINAL TIME FIELD
        public int? TotalMinutes { get; set; }
    }

}
