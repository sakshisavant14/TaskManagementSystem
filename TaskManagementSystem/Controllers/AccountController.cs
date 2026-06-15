using ClosedXML.Excel;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Web.Mvc;
using TaskManagementSystem.Models;

namespace TaskManagementSystem.Controllers
{
    public class AccountController : Controller
    {
        private readonly string _cs =
            ConfigurationManager.ConnectionStrings["DBCS"].ConnectionString;

        // ========================= LOGIN =========================
        public ActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(LoginModel model)
           {
            if (!ModelState.IsValid) return View(model);

            using (SqlConnection con = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand(
                "sp_UserLogin", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@Username", SqlDbType.NVarChar, 100)
                     .Value = model.Username;

                cmd.Parameters.Add("@Password", SqlDbType.NVarChar, 100)
                              .Value = model.Password;

                con.Open();
                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read())
                    {
                        ViewBag.Error = "Invalid username or password.";
                        return View(model);
                    }

                    Session["UserId"] = (int)r["UserId"];
                    Session["EmpUserId"] = (int)r["UserId"];
                    Session["Username"] = model.Username; 
                    Session["Role"] = r["Role"].ToString();
                }
            }

            return Session["Role"].ToString() == "Manager"
                ? RedirectToAction("ManagerDashboard")
                : RedirectToAction("EmployeeDashboard");
        }

        // ========================= LOGOUT =========================

        [HttpGet]
        public ActionResult Logout()
        {
            Session.Clear();
            Session.Abandon();

            return RedirectToAction("Login", "Account");
        }
        //========================Register==============================

        [HttpGet]
        public ActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register(RegisterModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            int result;

            using (SqlConnection con = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand("sp_UserRegister", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.Add("@Username", SqlDbType.NVarChar, 100).Value = model.Username;
                cmd.Parameters.Add("@Password", SqlDbType.NVarChar, 256).Value = model.Password; 
                cmd.Parameters.Add("@Role", SqlDbType.NVarChar, 50).Value = model.Role;
                cmd.Parameters.Add("@UserFullName", SqlDbType.NVarChar, 150).Value = model.UserFullName;
                cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 150).Value = model.Email;
                cmd.Parameters.Add("@PhoneNo", SqlDbType.NVarChar, 10).Value = model.PhoneNo;
                cmd.Parameters.Add("@Department", SqlDbType.NVarChar, 100).Value = model.Department;

                SqlParameter output = new SqlParameter("@Result", SqlDbType.Int)
                {
                    Direction = ParameterDirection.Output
                };
                cmd.Parameters.Add(output);

                con.Open();
                cmd.ExecuteNonQuery();

                result = Convert.ToInt32(output.Value);
            }

            if (result == -1)
            {
                ModelState.AddModelError("", "Username or Email already exists.");
                return View(model);
            }

            TempData["Success"] = "Registration successful. Please login.";
            return RedirectToAction("Login");
        }

        // ========================= MANAGER DASHBOARD =========================
        public ActionResult ManagerDashboard()
        {
            EnsureRole("Manager","Developer");

            var vm = new ManagerDashboardViewModel
            {
                Projects = LoadProjects(),
                Tasks = LoadTasks(),
                TaskAssignments = LoadTaskAssignments(),
                EmployeeList = LoadEmployees()
            };
                 
            ViewBag.Success = TempData["Success"];
            return View(vm);
        }

        // ========================= EMPLOYEE DASHBOARD =========================
        public ActionResult EmployeeDashboard()
         {
            EnsureRole("Employee","Developer");

            int empId = (int)Session["EmpUserId"];

            var vm = new EmployeeDashboardViewModel
            {
                Projects = LoadProjects(),


                MyTasks = LoadEmployeeAssignments(empId)
            };

            return View(vm);
        }

        // ========================= EMPLOYEE REPORT =========================
        public ActionResult EmployeeDetails(int empUserId)
        {
            EnsureRole("Manager");

            ViewBag.EmployeeName = GetEmployeeName(empUserId);
            return View(GetEmployeeTaskDetails(empUserId));
        }

        public ActionResult ExportEmployeeTasks(int empUserId)
        {
            EnsureRole("Manager");

            var data = GetEmployeeTaskDetails(empUserId);

            using (var wb = new XLWorkbook())
            {
                var ws = wb.Worksheets.Add("Employee Tasks");

                ws.Cell(1, 1).Value = "Employee";
                ws.Cell(1, 2).Value = "Project";
                ws.Cell(1, 3).Value = "Task";
                ws.Cell(1, 4).Value = "Status";
                ws.Cell(1, 5).Value = "Time Spent (HH:MM)";

                int row = 2;
                foreach (var d in data)
                {
                    int totalMinutes = d.TotalMinutes ?? 0; // ✅ null-safe

                    TimeSpan ts = TimeSpan.FromMinutes(totalMinutes);

                    ws.Cell(row, 1).Value = d.EmployeeName;
                    ws.Cell(row, 2).Value = d.ProjectName;
                    ws.Cell(row, 3).Value = d.TaskName;
                    ws.Cell(row, 4).Value = d.Status;
                    ws.Cell(row, 5).Value = $"{(int)ts.TotalHours:D2}:{ts.Minutes:D2}";
                    row++;
                }
                using (var ms = new MemoryStream())
                {
                    wb.SaveAs(ms);
                    return File(
                        ms.ToArray(),
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        "EmployeeTasks.xlsx");
                }
            }
        }

        // ========================= HELPERS =========================

        private List<ProjectModel> LoadProjects()
        {
            var list = new List<ProjectModel>();

            using (SqlConnection con = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand("sp_GetProjects", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                con.Open();

                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new ProjectModel
                        {
                            ProjectID = r["ProjectID"].ToString(),
                            ProjectName = r["ProjectName"].ToString(),
                            StartDate = r["StartDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["StartDate"]),
                            EndDate = r["EndDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["EndDate"])
                        });
                    }
                }
            }
            return list;
        }


        private List<TaskModel> LoadTasks()
        {
            var list = new List<TaskModel>();

            using (SqlConnection con = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand("sp_GetTasks", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                con.Open();

                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new TaskModel
                        {
                            TaskID = r["TaskID"].ToString(),
                            ProjectID = r["ProjectID"].ToString(),
                            ProjectName = r["ProjectName"].ToString(),
                            TaskTitle = r["TaskTitle"].ToString(),
                            Description = r["Description"]?.ToString(),
                            EstimatedStartDate = r["EstimatedStartDate"] as DateTime?,
                            EstimatedEndDate = r["EstimatedEndDate"] as DateTime?
                        });
                    }
                }
            }
            return list;
        }

        private List<TaskAssignmentModel> LoadTaskAssignments()
        {
            var list = new List<TaskAssignmentModel>();

            using (SqlConnection con = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand("sp_GetTaskAssignments", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                con.Open();

                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new TaskAssignmentModel
                        {
                            TaskAssignmentID = Convert.ToInt32(r["TaskAssignmentID"]),
                            TaskID = r["TaskID"].ToString(),
                            TaskTitle = r["TaskTitle"].ToString(),
                            EmpUserId = Convert.ToInt32(r["EmpUserId"]),
                            EmpFullName = r["UserFullName"].ToString(),
                            Status = r["Status"].ToString(),
                            TotalMinutes = r["TotalMinutes"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["TotalMinutes"])
                        });
                    }
                }
            }
            return list;
        }


        private List<EmployeeListViewModel> LoadEmployees()
        {
            var list = new List<EmployeeListViewModel>();

            using (SqlConnection con = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand("sp_GetEmployees", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                con.Open();

                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new EmployeeListViewModel
                        {
                            EmpUserId = Convert.ToInt32(r["UserId"]),
                            EmployeeName = r["UserFullName"].ToString()
                        });
                    }
                }
            }
            return list;
        }


        private List<TaskAssignmentModel> LoadEmployeeAssignments(int empUserId)
        {
            var list = new List<TaskAssignmentModel>();

            using (SqlConnection con = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand("sp_GetEmployeeAssignments", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@EmpUserId", SqlDbType.Int).Value = empUserId;

                con.Open(); 

                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new TaskAssignmentModel
                        {
                            TaskAssignmentID = Convert.ToInt32(r["TaskAssignmentID"]),
                            TaskID = r["TaskID"].ToString(),
                            TaskTitle = r["TaskTitle"].ToString(),
                            Status = r["Status"].ToString(),
                            TotalMinutes = r["TotalMinutes"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["TotalMinutes"])
                        });
                    }
                }
            }
            return list;
        }


        private List<EmployeeTaskDetailsViewModel> GetEmployeeTaskDetails(int empUserId)
        {
            var list = new List<EmployeeTaskDetailsViewModel>();

            using (SqlConnection con = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand("sp_GetEmployeeTaskDetails", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@EmpUserId", SqlDbType.Int).Value = empUserId;

                con.Open();

                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new EmployeeTaskDetailsViewModel
                        {
                            EmployeeName = r["UserFullName"].ToString(),
                            ProjectName = r["ProjectName"].ToString(),
                            TaskName = r["TaskTitle"].ToString(),
                            Status = r["Status"].ToString(),
                            TotalMinutes = r["TotalMinutes"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["TotalMinutes"])
                        });
                    }
                }
            }
            return list;
        }


        private string GetEmployeeName(int empUserId)
        {
            using (SqlConnection con = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand(
                "SELECT UserFullName FROM Users WHERE UserId=@id", con))
            {
                cmd.Parameters.AddWithValue("@id", empUserId);
                con.Open();
                return cmd.ExecuteScalar()?.ToString();
            } 
        }

        private void EnsureRole(params string[] allowedRoles)
        {
            string userRole = Session["Role"]?.ToString();

            if (userRole == null || !allowedRoles.Contains(userRole))
            {
                Response.Redirect("~/Account/Login");
            }
        }

    }
}
