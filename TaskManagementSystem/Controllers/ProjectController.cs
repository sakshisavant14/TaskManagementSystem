using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Web.Mvc;
using TaskManagementSystem.Models;

namespace TaskManagementSystem.Controllers
{
    public class ProjectController : Controller
    {
        private readonly string _cs =
            ConfigurationManager.ConnectionStrings["DBCS"].ConnectionString;

        // ========================= CREATE =========================

        [HttpGet]
        public ActionResult CreateProject()
        {
            EnsureManager();
            return View(new ProjectModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateProject(ProjectModel model)
        {
            EnsureManager();

            if (!ModelState.IsValid)
                return View(model);

            string newProjectId;

            try
            {
                using (SqlConnection con = new SqlConnection(_cs))
                using (SqlCommand cmd = new SqlCommand("InsertProject", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("@ProjectName", SqlDbType.NVarChar, 200)
                                   .Value = model.ProjectName.Trim();

                    cmd.Parameters.Add("@Description", SqlDbType.NVarChar, 2000)
                                   .Value = model.Description ?? "";

                    cmd.Parameters.Add("@StartDate", SqlDbType.Date)
                                   .Value = (object)model.StartDate ?? DBNull.Value;

                    cmd.Parameters.Add("@EndDate", SqlDbType.Date)
                                   .Value = (object)model.EndDate ?? DBNull.Value;

                    con.Open();
                    newProjectId = Convert.ToString(cmd.ExecuteScalar());
                }
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Database error: " + ex.Message);
                return View(model);
            }

            if (string.IsNullOrEmpty(newProjectId))
            {
                ModelState.AddModelError("", "Project creation failed.");
                return View(model);
            }

            TempData["Success"] = $"Project created successfully. ID = {newProjectId}";
            return RedirectToAction("ManagerDashboard", "Account");
        }

        // ========================= EDIT =========================

        [HttpGet]
        public ActionResult EditProject(string id)
        {
            EnsureManager();

            if (string.IsNullOrEmpty(id))
                return HttpNotFound();

            ProjectModel model = null;

            using (SqlConnection con = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand("GetProjectById", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@ProjectID", SqlDbType.NVarChar, 20).Value = id;

                con.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        model = new ProjectModel
                        {
                            ProjectID = r["ProjectID"].ToString(),
                            ProjectName = r["ProjectName"].ToString(),
                            Description = r["Description"] as string,
                            StartDate = r["StartDate"] as DateTime?,
                            EndDate = r["EndDate"] as DateTime?
                        };
                    }
                }
            }

            if (model == null)
                return HttpNotFound();

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditProject(ProjectModel model)
        {
            EnsureManager();

            if (!ModelState.IsValid)
                return View(model);

            using (SqlConnection con = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand("UpdateProject", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.Add("@ProjectID", SqlDbType.NVarChar, 20).Value = model.ProjectID;
                cmd.Parameters.Add("@ProjectName", SqlDbType.NVarChar, 200).Value = model.ProjectName.Trim();
                cmd.Parameters.Add("@Description", SqlDbType.NVarChar, 2000).Value = model.Description ?? "";
                cmd.Parameters.Add("@StartDate", SqlDbType.Date).Value = (object)model.StartDate ?? DBNull.Value;
                cmd.Parameters.Add("@EndDate", SqlDbType.Date).Value = (object)model.EndDate ?? DBNull.Value;

                con.Open();
                cmd.ExecuteNonQuery();
            }

            TempData["Success"] = "Project updated successfully.";
            return RedirectToAction("ManagerDashboard", "Account");
        }

        // ========================= DELETE =========================

        [HttpGet]
        public ActionResult DeleteProject(string id)
        {
            EnsureManager();

            if (string.IsNullOrEmpty(id))
                return HttpNotFound();

            ProjectModel model = null;

            using (SqlConnection con = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand("GetProjectById", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@ProjectID", SqlDbType.NVarChar, 20).Value = id;

                con.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        model = new ProjectModel
                        {
                            ProjectID = r["ProjectID"].ToString(),
                            ProjectName = r["ProjectName"].ToString(),
                            Description = r["Description"] as string,
                            StartDate = r["StartDate"] as DateTime?,
                            EndDate = r["EndDate"] as DateTime?
                        };
                    }
                }
            }

            if (model == null)
                return HttpNotFound();

            return View(model);
        }

        [HttpPost, ActionName("DeleteProject")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteProjectConfirmed(string id)
        {
            EnsureManager();

            if (string.IsNullOrEmpty(id))
                return HttpNotFound();

            using (SqlConnection con = new SqlConnection(_cs))
            using (SqlCommand cmd = new SqlCommand("DeleteProject", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@ProjectID", SqlDbType.NVarChar, 20).Value = id;

                con.Open();
                cmd.ExecuteNonQuery();
            }

            TempData["Success"] = "Project deleted successfully.";
            return RedirectToAction("ManagerDashboard", "Account");
        }

        // ========================= SECURITY =========================

        private void EnsureManager()
        {
            if (Session["Role"]?.ToString() != "Manager")
                throw new UnauthorizedAccessException("Access denied.");
        }
    }
}
