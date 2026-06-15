using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Web;
using System.Web.Mvc;
using TaskManagementSystem.Models;

namespace TaskManagementSystem.Controllers
{
    public class TaskAssignmentController : Controller
    {
        private readonly string _cs =
            ConfigurationManager.ConnectionStrings["DBCS"].ConnectionString;

        // ========================= ASSIGN TASK =========================
        [HttpGet]
        public ActionResult AssignTask()
        {
            EnsureManager();

            var vm = new TaskAssignmentViewModel
            {
                Tasks = LoadTasks(),
                Employees = LoadEmployees(),
                TaskAssignment = new TaskAssignmentModel()
            };

            return PartialView("_AssignTask", vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AssignTask(TaskAssignmentViewModel model)
        {
            EnsureManager();

            if (!ModelState.IsValid)
            {
                model.Tasks = LoadTasks();
                model.Employees = LoadEmployees();
                return PartialView("_AssignTask", model);
            }

            using (SqlConnection con = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand("sp_AssignTask", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@TaskID", SqlDbType.NVarChar).Value = model.TaskAssignment.TaskID;
                cmd.Parameters.Add("@EmpUserId", SqlDbType.Int).Value = model.TaskAssignment.EmpUserId;
                cmd.Parameters.Add("@StartDate", SqlDbType.DateTime).Value = model.TaskAssignment.ManagerStartDate;
                cmd.Parameters.Add("@EndDate", SqlDbType.DateTime).Value = model.TaskAssignment.ManagerEndDate;

                con.Open();
                cmd.ExecuteNonQuery();
            }

        

        TempData["Success"] = "Task assigned successfully.";
            return RedirectToAction("ManagerDashboard", "Account");
        }

        // ========================= EMPLOYEE TASK LIST =========================
        [HttpGet]
        public ActionResult MyTasks()
        {
            EnsureEmployee();

            int empId = (int)Session["EmpUserId"];
            var list = new List<TaskAssignmentModel>();

            using (SqlConnection con = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand("sp_GetEmployeeTasks", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@EmpUserId", SqlDbType.Int).Value = empId;

                con.Open();
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new TaskAssignmentModel
                        {
                            TaskAssignmentID = (int)r["TaskAssignmentID"],
                            TaskID = r["TaskID"].ToString(),
                            TaskTitle = r["TaskTitle"].ToString(),
                            ManagerStartDate = r["ManagerStartDate"] as DateTime?,
                            ManagerEndDate = r["ManagerEndDate"] as DateTime?,
                            Status = r["Status"].ToString(),
                            TotalMinutes = r["TotalMinutes"] == DBNull.Value
                                ? (int?)null
                                : Convert.ToInt32(r["TotalMinutes"])
                        });
                    }
                }
            }

            return PartialView("_MyTasks", list);
        }

        // ========================= START WORK =========================
        [HttpGet]
        public ActionResult StartTask(int id)
        {
            EnsureEmployee();

            using (SqlConnection con = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand("sp_StartTask", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@TaskAssignmentID", SqlDbType.Int).Value = id;

                con.Open();
                cmd.ExecuteNonQuery();
            }

            return RedirectToAction("SubmitTask", new { id });
        }

        // ========================= SUBMIT TASK =========================
        [HttpGet]
        public ActionResult SubmitTask(int id)
        {
            EnsureEmployee();

            TaskAssignmentModel model = null;

            using (SqlConnection con = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand("sp_GetTaskForSubmission", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@TaskAssignmentID", SqlDbType.Int).Value = id;

                con.Open();
                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        model = new TaskAssignmentModel
                        {
                            TaskAssignmentID = (int)r["TaskAssignmentID"],
                            TaskID = r["TaskID"].ToString(),
                            Status = r["Status"].ToString()
                        };
                    }
                }
            }

            if (model == null || model.Status != "InProgress")
                return HttpNotFound();

            return View(model);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SubmitTask(TaskAssignmentModel model, HttpPostedFileBase file)
        {
            EnsureEmployee();

            DateTime startDate;

              using (SqlConnection con = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand(
                "SELECT EmployeeStartDate FROM TaskAssignments WHERE TaskAssignmentID = @id", con))
            {
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = model.TaskAssignmentID;

                con.Open();
                object result = cmd.ExecuteScalar();

                if (result == null || result == DBNull.Value)
                    return HttpNotFound();

                startDate = Convert.ToDateTime(result);
            }

            DateTime endDate = DateTime.Now;
            int totalMinutes = (int)(endDate - startDate).TotalMinutes;

            string filePath = null;
            if (file != null && file.ContentLength > 0)
            {
                string dir = Server.MapPath("~/Uploads/TaskFiles");
                Directory.CreateDirectory(dir);

                string fileName = $"Task_{model.TaskAssignmentID}_{DateTime.Now.Ticks}{Path.GetExtension(file.FileName)}";
                file.SaveAs(Path.Combine(dir, fileName));

                filePath = "/Uploads/TaskFiles/" + fileName;
            }

            using (SqlConnection con = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand("sp_SubmitTask", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.Add("@TaskAssignmentID", SqlDbType.Int).Value = model.TaskAssignmentID;
                cmd.Parameters.Add("@EndDate", SqlDbType.DateTime).Value = endDate;
                cmd.Parameters.Add("@TotalMinutes", SqlDbType.Int).Value = totalMinutes;
                cmd.Parameters.Add("@Notes", SqlDbType.NVarChar, 500)
                    .Value = model.EmployeeSubmissionNotes ?? "";
                cmd.Parameters.Add("@FilePath", SqlDbType.NVarChar, 300)
                    .Value = (object)filePath ?? DBNull.Value;

                con.Open();
                cmd.ExecuteNonQuery();
            }

            TempData["Success"] = "Task submitted successfully.";
            return RedirectToAction("EmployeeDashboard", "Account");
        }

        // ========================= REVIEW TASK =========================
        [HttpGet]
        public ActionResult ReviewTask(int id)
        {
            EnsureManager();

            TaskAssignmentModel model = null;

            using (SqlConnection con = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT TaskAssignmentID, TaskID, Status,
                       EmployeeSubmissionNotes, TotalMinutes,
                       EmployeeSubmissionFilePath
                FROM TaskAssignments
                WHERE TaskAssignmentID=@id", con))
            {
                cmd.Parameters.AddWithValue("@id", id);
                con.Open();

                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        model = new TaskAssignmentModel
                        {
                            TaskAssignmentID = (int)r["TaskAssignmentID"],
                            TaskID = r["TaskID"].ToString(),
                            Status = r["Status"].ToString(),
                            EmployeeSubmissionNotes = r["EmployeeSubmissionNotes"]?.ToString(),
                            TotalMinutes = Convert.ToInt32(r["TotalMinutes"]),
                            EmployeeSubmissionFilePath = r["EmployeeSubmissionFilePath"]?.ToString()
                        };
                    }
                }
            }

            if (model == null || model.Status != "Submitted")
                return HttpNotFound();

            return PartialView("_ReviewTask", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ReviewTask(int id, string actionType, string managerRemark)
        {
            EnsureManager();

            if (string.IsNullOrWhiteSpace(managerRemark))
            {
                TempData["Error"] = "Manager remark is required.";
                return RedirectToAction("ReviewTask", new { id });
            }

            string status = actionType == "Approve" ? "Approved" : "Rejected";

            using (SqlConnection con = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand("sp_ReviewTask", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@TaskAssignmentID", SqlDbType.Int).Value = id;
                cmd.Parameters.Add("@Status", SqlDbType.NVarChar).Value = status;
                cmd.Parameters.Add("@Remark", SqlDbType.NVarChar).Value = managerRemark;

                con.Open();
                cmd.ExecuteNonQuery();
            }

            TempData["Success"] = $"Task {status.ToLower()} successfully.";
            return RedirectToAction("ManagerDashboard", "Account");
        }

        // ========================= HELPERS =========================
        private List<SelectListItem> LoadEmployees()
        {
            var list = new List<SelectListItem>();
            using (SqlConnection con = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand(
                "SELECT UserId, UserFullName FROM Users WHERE Role='Employee'", con))
            {
                con.Open();
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                        list.Add(new SelectListItem
                        {
                            Value = r["UserId"].ToString(),
                            Text = r["UserFullName"].ToString()
                        });
                }
            }
            return list;
        }

        private List<SelectListItem> LoadTasks()
        {
            var list = new List<SelectListItem>();
            using (SqlConnection con = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand(
                "SELECT TaskID, TaskTitle FROM Tasks", con))
            {
                con.Open();
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                        list.Add(new SelectListItem
                        {
                            Value = r["TaskID"].ToString(),
                            Text = r["TaskID"] + " - " + r["TaskTitle"]

                        });
                }
            }
            return list;
        }

        private void EnsureManager()
        {
            if (Session["Role"]?.ToString() != "Manager")
                throw new UnauthorizedAccessException();
        }

        private void EnsureEmployee()
        {
            if (Session["Role"]?.ToString() != "Employee")
                throw new UnauthorizedAccessException();
        }
    }
}
