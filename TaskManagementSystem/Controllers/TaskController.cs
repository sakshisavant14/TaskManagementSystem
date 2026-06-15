using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Web.Mvc;
using TaskManagementSystem.Models;

namespace TaskManagementSystem.Controllers
{
    public class TaskController : Controller
    {
        private readonly string _cs =
            ConfigurationManager.ConnectionStrings["DBCS"].ConnectionString;

        // ========================= CREATE =========================
        [HttpGet]
        public ActionResult CreateTask(string projectId = null)
        {
            EnsureManager();

            var model = new TaskModel
            {
                ProjectID = projectId
            };

            ViewBag.Projects = LoadProjects();
            return View("CreateTask", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateTask(TaskModel model)
        {
            EnsureManager();

            if (string.IsNullOrEmpty(model.ProjectID))
                ModelState.AddModelError("ProjectID", "Please select a project.");

            if (!ModelState.IsValid)
            {
                ViewBag.Projects = LoadProjects();
                return View("CreateTask", model);
            }

            string newTaskId = GenerateNextTaskId();

            using (SqlConnection con = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand("sp_CreateTask", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.Add("@TaskID", SqlDbType.NVarChar).Value = newTaskId;
                cmd.Parameters.Add("@ProjectID", SqlDbType.NVarChar).Value = model.ProjectID;
                cmd.Parameters.Add("@TaskTitle", SqlDbType.NVarChar).Value = model.TaskTitle ?? "";
                cmd.Parameters.Add("@Description", SqlDbType.NVarChar).Value = model.Description ?? "";
                cmd.Parameters.Add("@EstimatedStartDate", SqlDbType.DateTime)
                    .Value = (object)model.EstimatedStartDate ?? DBNull.Value;
                cmd.Parameters.Add("@EstimatedEndDate", SqlDbType.DateTime)
                    .Value = (object)model.EstimatedEndDate ?? DBNull.Value;

                con.Open();
                cmd.ExecuteNonQuery();
            }


            TempData["Success"] = $"Task created successfully. ID = {newTaskId}";
            return RedirectToAction("ManagerDashboard", "Account");
        }

        // ========================= EDIT =========================
        [HttpGet]
        public ActionResult EditTask(string id)
        {
            EnsureManager();
            if (string.IsNullOrEmpty(id)) return HttpNotFound();

            var model = GetTaskById(id);
            if (model == null) return HttpNotFound();

            ViewBag.Projects = LoadProjects();
            return View("EditTask", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditTask(TaskModel model)
        {
            EnsureManager();

            if (!ModelState.IsValid)
            {
                ViewBag.Projects = LoadProjects();
                return View("EditTask", model);
            }

            using (SqlConnection con = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand("sp_UpdateTask", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@TaskID", SqlDbType.NVarChar).Value = model.TaskID;
                cmd.Parameters.Add("@ProjectID", SqlDbType.NVarChar).Value = model.ProjectID;
                cmd.Parameters.Add("@TaskTitle", SqlDbType.NVarChar).Value = model.TaskTitle ?? "";
                cmd.Parameters.Add("@Description", SqlDbType.NVarChar).Value = model.Description ?? "";
                cmd.Parameters.Add("@EstimatedStartDate", SqlDbType.DateTime)
                    .Value = (object)model.EstimatedStartDate ?? DBNull.Value;
                cmd.Parameters.Add("@EstimatedEndDate", SqlDbType.DateTime)
                    .Value = (object)model.EstimatedEndDate ?? DBNull.Value;

                con.Open();
                cmd.ExecuteNonQuery();
            }

            TempData["Success"] = "Task updated successfully.";
            return RedirectToAction("ManagerDashboard", "Account");
        }

        // ========================= DELETE =========================
        [HttpGet]
        public ActionResult DeleteTask(string id)
        {
            EnsureManager();
            if (string.IsNullOrEmpty(id)) return HttpNotFound();

            var model = GetTaskById(id);
            if (model == null) return HttpNotFound();

            return View("DeleteTask", model);
        }

        [HttpPost, ActionName("DeleteTask")]
        [ValidateAntiForgeryToken]       
        public ActionResult DeleteTaskConfirmed(string id)
        {
            EnsureManager();

            using (SqlConnection con = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand("sp_DeleteTask", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@TaskID", SqlDbType.NVarChar).Value = id;

                con.Open();
                cmd.ExecuteNonQuery();
            }

            TempData["Success"] = "Task deleted successfully.";
            return RedirectToAction("ManagerDashboard", "Account");
        }

        // ========================= HELPERS =========================
        private TaskModel GetTaskById(string id)
        {
            using (SqlConnection con = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand("sp_GetTaskById", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@TaskID", SqlDbType.NVarChar).Value = id;
                con.Open();

                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read()) return null;

                    return new TaskModel
                    {
                        TaskID = r["TaskID"].ToString(),
                        ProjectID = r["ProjectID"].ToString(),
                        TaskTitle = r["TaskTitle"].ToString(),
                        Description = r["Description"] == DBNull.Value ? "" : r["Description"].ToString(),
                        EstimatedStartDate = r["EstimatedStartDate"] as DateTime?,
                        EstimatedEndDate = r["EstimatedEndDate"] as DateTime?
                    };
                }
            }
        }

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
                            ProjectName = r["ProjectName"].ToString()
                        });
                    }
                }
            }
            return list;
        }

        private string GenerateNextTaskId()
        {
            

            using (SqlConnection con = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand("sp_GetMaxTaskNumber", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                con.Open();
                int max = Convert.ToInt32(cmd.ExecuteScalar());
                return "TSK" + (max + 1).ToString().PadLeft(6, '0');
            }
        }

        private void EnsureManager()
        {
            if (Session["Role"]?.ToString() != "Manager")
                throw new UnauthorizedAccessException("Access denied.");
        }
    }
}
