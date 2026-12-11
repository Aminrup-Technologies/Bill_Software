using System;
using System.Data;
using System.Data.SqlClient;
using System.Configuration;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.IO;
using System.Text;

namespace Bill_Software.corporate.business.app
{
    public partial class vw_dailyrpts : SecurePage
    {
        protected override string RequiredPermissionKey { get { return "vw_dailyrpts"; } }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (HttpContext.Current.Session["USERID"] == null)
            {
                Response.Redirect("~/index.aspx");
            }
            if (!IsPostBack)
            {
                // Default search: previous calendar month through today, so a field
                // month still on the planner is not hidden by a rolling 30-day window.
                DateTime today = DateTime.Today;
                txtSearchFrom.Text = new DateTime(today.Year, today.Month, 1).AddMonths(-1).ToString("dd-MMM-yyyy");
                txtSearchTo.Text = today.ToString("dd-MMM-yyyy");
                BindSalesVisits();
            }
        }

        // ==========================================
        // SEARCH FILTERS & GRID BINDING
        // ==========================================
        protected void btnSearch_Click(object sender, EventArgs e)
        {
            BindSalesVisits();
        }

        protected void btnResetSearch_Click(object sender, EventArgs e)
        {
            DateTime today = DateTime.Today;
            txtSearchFrom.Text = new DateTime(today.Year, today.Month, 1).AddMonths(-1).ToString("dd-MMM-yyyy");
            txtSearchTo.Text = today.ToString("dd-MMM-yyyy");
            ddlSearchStatus.SelectedIndex = 0;
            BindSalesVisits();
        }

        private void BindSalesVisits()
        {
            string user = HttpContext.Current.Session["USERID"]?.ToString() ?? "";

            // Base query — strict tenant isolation
            string query = @"
            SELECT Id, VisitDate, CustomerName, VisitType, VisitPhase, Status, ApprovalStatus 
            FROM tbl_SalesVisitReport
            WHERE CreatedByCode = @CreatedByCode AND CompanyID = @CompanyID ";

            // Dynamically build WHERE clause based on filters
            // CAST(VisitDate AS DATE) strips the time component to prevent midnight-boundary edge cases
            if (!string.IsNullOrEmpty(txtSearchFrom.Text) && !string.IsNullOrEmpty(txtSearchTo.Text))
            {
                query += " AND CAST(VisitDate AS DATE) BETWEEN @FromDate AND @ToDate ";
            }
            if (ddlSearchStatus.SelectedValue != "")
            {
                query += " AND Status = @Status ";
            }

            query += " ORDER BY VisitDate DESC";

            using (SqlConnection con = new SqlConnection(ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString))
            using (SqlCommand cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.AddWithValue("@CreatedByCode", user);
                cmd.Parameters.AddWithValue("@CompanyID", CompanyContext.CurrentCompanyID);
                if (!string.IsNullOrEmpty(txtSearchFrom.Text) && !string.IsNullOrEmpty(txtSearchTo.Text))
                {
                    // Pass DateTime objects, not strings — eliminates midnight-boundary ambiguity
                    DateTime dtFrom, dtTo;
                    DateTime.TryParse(txtSearchFrom.Text, out dtFrom);
                    DateTime.TryParse(txtSearchTo.Text, out dtTo);
                    cmd.Parameters.Add("@FromDate", SqlDbType.Date).Value = dtFrom.Date;
                    cmd.Parameters.Add("@ToDate", SqlDbType.Date).Value = dtTo.Date;
                }
                if (ddlSearchStatus.SelectedValue != "") cmd.Parameters.AddWithValue("@Status", ddlSearchStatus.SelectedValue);

                con.Open();
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    gvSalesVisits.DataSource = dt;
                    gvSalesVisits.DataBind();
                }
            }
        }

        protected string GetApprovalClass(object statusObj)
        {
            string status = Convert.ToString(statusObj ?? "").Trim();
            if (string.Equals(status, "Approved", StringComparison.OrdinalIgnoreCase)) return "approval-chip approval-approved";
            if (string.Equals(status, "Pending", StringComparison.OrdinalIgnoreCase)) return "approval-chip approval-pending";
            if (string.Equals(status, "Rejected", StringComparison.OrdinalIgnoreCase)) return "approval-chip approval-rejected";
            return "approval-chip approval-default";
        }

        // ==========================================
        // MEGA MODAL LOGIC
        // ==========================================
        protected void gvSalesVisits_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "OpenMegaModal")
            {
                string visitId = e.CommandArgument.ToString();
                hfMegaVisitId.Value = visitId;
                PanelOK.Visible = false;
                PanelError.Visible = false;

                LoadMegaModal(visitId);
                ScriptManager.RegisterStartupScript(this, GetType(), "ShowMega", "showMegaModal('tabDetails');", true);
            }
        }

        private void LoadMegaModal(string visitId)
        {
            int id;
            if (!AuthGuard.TryParsePositiveInt(visitId, out id) || !AuthGuard.UserOwnsVisit(id))
                return;

            string connStr = ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString;
            using (SqlConnection con = new SqlConnection(connStr))
            {
                con.Open();

                // 1. Load Core Details with subquery — CompanyID-isolated
                string query = @"
                    SELECT v.*, 
                           (SELECT COUNT(*) FROM tbl_SalesVisitResponses r WHERE r.VisitId = v.Id AND r.RespondentRole = 'Manager') AS MgrCommentCount
                    FROM tbl_SalesVisitReport v 
                    WHERE v.Id = @Id AND v.CompanyID = @CompanyID AND v.CreatedByCode = @UserId";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@Id", visitId);
                    cmd.Parameters.AddWithValue("@CompanyID", CompanyContext.CurrentCompanyID);
                    cmd.Parameters.AddWithValue("@UserId", Session["USERID"].ToString());
                    using (SqlDataReader rdr = cmd.ExecuteReader())
                    {
                        if (rdr.Read())
                        {
                            lblMegaHeaderTitle.Text = $"#{visitId} - {rdr["CustomerName"]}";

                            // Populate EDIT Form Fields (using edit_ prefix)
                            edit_txtVisitDate.Text = Convert.ToDateTime(rdr["VisitDate"]).ToString("dd-MMM-yyyy");
                            edit_txtCustomerName.Text = rdr["CustomerName"].ToString();
                            edit_txtDepartment.Text = rdr["Department"].ToString();
                            edit_txtContactPerson.Text = rdr["ContactPerson"].ToString();
                            edit_txtDiscussion.Text = rdr["DiscussionPoints"].ToString();

                            if (edit_ddlVisitType.Items.FindByValue(rdr["VisitType"].ToString()) != null) edit_ddlVisitType.SelectedValue = rdr["VisitType"].ToString();
                            if (edit_ddlFollowUp.Items.FindByValue(rdr["FollowUpRequired"].ToString()) != null) edit_ddlFollowUp.SelectedValue = rdr["FollowUpRequired"].ToString();
                            if (edit_ddlStatus.Items.FindByValue(rdr["Status"].ToString()) != null) edit_ddlStatus.SelectedValue = rdr["Status"].ToString();

                            edit_txtNextFollowUp.Text = rdr["NextFollowUpDate"] != DBNull.Value ? Convert.ToDateTime(rdr["NextFollowUpDate"]).ToString("dd-MMM-yyyy") : "";

                            if (rdr["AttachmentName"] != DBNull.Value && rdr["AttachmentName"].ToString() != "")
                            {
                                hlCurrentAttachment.Text = "📎 View Current Attachment";
                                hlCurrentAttachment.NavigateUrl = "~/Uploads/" + rdr["AttachmentName"].ToString();
                            }
                            else
                            {
                                hlCurrentAttachment.Text = "";
                                hlCurrentAttachment.NavigateUrl = "";
                            }

                            // 🚨 EDIT LOCK LOGIC 🚨
                            DateTime visitDate = Convert.ToDateTime(rdr["VisitDate"]);
                            string approvalStatus = rdr["ApprovalStatus"].ToString();
                            bool isEditable = true;
                            string warningMsg = "";

                            if (approvalStatus != "Pending")
                            {
                                isEditable = false;
                                warningMsg = $"This file is locked because it has been {approvalStatus}.";
                            }
                            else if ((DateTime.Now - visitDate).TotalDays > 45)
                            {
                                isEditable = false;
                                warningMsg = "This file is locked because it is older than 45 days.";
                            }
                            else
                            {
                                int mgrComments = Convert.ToInt32(rdr["MgrCommentCount"]);
                                if (mgrComments > 0)
                                {
                                    isEditable = false;
                                    warningMsg = "Editing is locked because a Manager has already reviewed and commented on this file.";
                                }
                            }

                            pnlEditForm.Enabled = isEditable;
                            btnUpdateVisit.Visible = isEditable;
                            lblEditWarning.Visible = !isEditable;
                            lblEditWarning.Text = warningMsg;

                            // Tab 2: Map
                            string lat = rdr["Latitude"] != DBNull.Value ? rdr["Latitude"].ToString() : "";
                            string lon = rdr["Longitude"] != DBNull.Value ? rdr["Longitude"].ToString() : "";
                            if (!string.IsNullOrEmpty(lat) && !string.IsNullOrEmpty(lon))
                            {
                                string mapUrl = $"https://maps.google.com/maps?q={lat},{lon}&hl=en&z=15&output=embed";
                                megaMapContainer.InnerHtml = $"<iframe width='100%' height='100%' frameborder='0' scrolling='no' src='{mapUrl}'></iframe>";
                            }
                            else
                            {
                                megaMapContainer.InnerHtml = "<div style='display:flex; height:100%; align-items:center; justify-content:center;'><span style='color: #888; font-style: italic;'>Location was not captured.</span></div>";
                            }
                        }
                    }
                }

                // 2. Fetch Expenses (Read-Only)
                using (SqlCommand cmdExp = new SqlCommand("SELECT ExpenseDate, ExpenseCategory, Description, Amount, ApprovalStatus FROM tbl_Expenses WHERE VisitId = @Id", con))
                {
                    cmdExp.Parameters.AddWithValue("@Id", visitId);
                    using (SqlDataAdapter da = new SqlDataAdapter(cmdExp))
                    {
                        DataTable dtExp = new DataTable();
                        da.Fill(dtExp);
                        gvMegaExpenses.DataSource = dtExp;
                        gvMegaExpenses.DataBind();
                    }
                }

                // 3. Load Chat
                BindMegaComments(visitId, con);
            }
        }

        protected void btnUpdateVisit_Click(object sender, EventArgs e)
        {
            string visitId = hfMegaVisitId.Value;
            int id;
            if (!AuthGuard.TryParsePositiveInt(visitId, out id) || !AuthGuard.UserOwnsVisit(id))
                return;

            string connStr = ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString;

            try
            {
                using (SqlConnection conn = new SqlConnection(connStr))
                {
                    string query = @"
                    UPDATE tbl_SalesVisitReport
                    SET VisitDate = @VisitDate, CustomerName = @CustomerName, Department = @Department, ContactPerson = @ContactPerson,
                        VisitType = @VisitType, DiscussionPoints = @DiscussionPoints, FollowUpRequired = @FollowUpRequired, 
                        NextFollowUpDate = @NextFollowUpDate, Status = @Status, AttachmentName = COALESCE(@AttachmentName, AttachmentName),
                        VisitPhase = CASE
                            WHEN @Status IN ('Completed', 'Escalated') THEN 'Executed'
                            WHEN @Status = 'Pending Execution' THEN 'Planned'
                            ELSE VisitPhase
                        END,
                        ExecutionDateTime = CASE
                            WHEN @Status IN ('Completed', 'Escalated') THEN COALESCE(ExecutionDateTime, @VisitDate)
                            ELSE ExecutionDateTime
                        END
                    WHERE Id = @Id AND CompanyID = @CompanyID AND CreatedByCode = @UserId
                      AND ApprovalStatus = 'Pending' 
                      AND NOT EXISTS (SELECT 1 FROM tbl_SalesVisitResponses WHERE VisitId = tbl_SalesVisitReport.Id AND RespondentRole = 'Manager')";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", visitId);
                        cmd.Parameters.AddWithValue("@CompanyID", CompanyContext.CurrentCompanyID);
                        cmd.Parameters.AddWithValue("@UserId", Session["USERID"].ToString());
                        cmd.Parameters.AddWithValue("@VisitDate", Convert.ToDateTime(edit_txtVisitDate.Text));
                        cmd.Parameters.AddWithValue("@CustomerName", edit_txtCustomerName.Text.Trim());
                        cmd.Parameters.AddWithValue("@Department", edit_txtDepartment.Text.Trim());
                        cmd.Parameters.AddWithValue("@ContactPerson", edit_txtContactPerson.Text.Trim());
                        cmd.Parameters.AddWithValue("@VisitType", edit_ddlVisitType.SelectedValue);
                        cmd.Parameters.AddWithValue("@DiscussionPoints", edit_txtDiscussion.Text.Trim());
                        cmd.Parameters.AddWithValue("@FollowUpRequired", edit_ddlFollowUp.SelectedValue);
                        cmd.Parameters.AddWithValue("@Status", edit_ddlStatus.SelectedValue);

                        if (!string.IsNullOrEmpty(edit_txtNextFollowUp.Text)) cmd.Parameters.AddWithValue("@NextFollowUpDate", Convert.ToDateTime(edit_txtNextFollowUp.Text));
                        else cmd.Parameters.AddWithValue("@NextFollowUpDate", DBNull.Value);

                        string fileName = null;
                        if (edit_fileAttachment.HasFile)
                        {
                            fileName = DateTime.Now.ToString("yyyyMMddHHmmss") + "_" + Path.GetFileName(edit_fileAttachment.FileName);
                            string uploadPath = Server.MapPath("~/Uploads/");
                            if (!Directory.Exists(uploadPath)) Directory.CreateDirectory(uploadPath);
                            edit_fileAttachment.SaveAs(Path.Combine(uploadPath, fileName));
                        }
                        cmd.Parameters.AddWithValue("@AttachmentName", (object)fileName ?? DBNull.Value);

                        conn.Open();
                        int rowsAffected = cmd.ExecuteNonQuery();

                        if (rowsAffected > 0)
                        {
                            lblOk.Text = "Visit file updated successfully!";
                            PanelOK.Visible = true;
                            BindSalesVisits();
                            ScriptManager.RegisterStartupScript(this, GetType(), "HideMega", "hideMegaModal();", true);
                        }
                        else
                        {
                            lblErrorMsg.Text = "Update failed. The file may be locked by a Manager.";
                            PanelError.Visible = true;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                lblErrorMsg.Text = "Error updating file. Please try again.";
                PanelError.Visible = true;
            }
        }

        // ==========================================
        // CHAT & EMAILS
        // ==========================================
        private void BindMegaComments(string visitId, SqlConnection con)
        {
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT r.RespondentCode, r.RespondentRole, r.ResponseText, r.ResponseDate, u.Name
                FROM tbl_SalesVisitResponses r
                INNER JOIN tbl_login u ON r.RespondentCode = u.User_Id
                WHERE r.VisitId = @VisitId ORDER BY r.ResponseDate ASC", con))
            {
                cmd.Parameters.AddWithValue("@VisitId", visitId);
                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    StringBuilder sb = new StringBuilder();
                    while (dr.Read())
                    {
                        // FLIPPED COLORS: Current user = Salesperson (Right/Green). Managers = Left/White.
                        bool isSalesperson = dr["RespondentRole"].ToString().Equals("Salesperson", StringComparison.OrdinalIgnoreCase);
                        string bubbleClass = isSalesperson ? "chat-right" : "chat-left";

                        string senderName = dr["Name"].ToString();
                        string msgText = dr["ResponseText"].ToString().Replace(Environment.NewLine, "<br/>");
                        string timeString = Convert.ToDateTime(dr["ResponseDate"]).ToString("dd-MMM hh:mm tt");

                        sb.AppendFormat(
                            "<div class='chat-message {0}'><span class='chat-sender'>{1}</span><span class='chat-text'>{2}</span><span class='chat-time'>{3}</span></div>",
                            bubbleClass, senderName, msgText, timeString
                        );
                    }
                    litMegaComments.Text = sb.ToString();
                }
            }
        }

        protected void btnMegaSendChat_Click(object sender, EventArgs e)
        {
            string visitId = hfMegaVisitId.Value;
            string comment = txtMegaNewComment.Text.Trim();
            int id;

            if (!string.IsNullOrEmpty(comment) && AuthGuard.TryParsePositiveInt(visitId, out id) && AuthGuard.UserOwnsVisit(id))
            {
                string userCode = Session["USERID"].ToString();

                using (SqlConnection con = new SqlConnection(ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString))
                {
                    con.Open();
                    using (SqlCommand cmd = new SqlCommand("INSERT INTO tbl_SalesVisitResponses (VisitId, RespondentRole, RespondentCode, ResponseText, ResponseDate) VALUES (@VisitId, 'Salesperson', @Code, @Text, GETDATE())", con))
                    {
                        cmd.Parameters.AddWithValue("@VisitId", visitId);
                        cmd.Parameters.AddWithValue("@Code", userCode);
                        cmd.Parameters.AddWithValue("@Text", comment);
                        cmd.ExecuteNonQuery();
                    }
                }
                SendChatEmailNotification(visitId, comment, userCode);
            }

            txtMegaNewComment.Text = "";
            LoadMegaModal(visitId);
            ScriptManager.RegisterStartupScript(this, GetType(), "ShowMegaChat", "showMegaModal('tabAction');", true);
        }

        private string GetVisitEmailBody(string visitId, SqlConnection con)
        {
            string htmlDetails = "";
            string visitQuery = "SELECT v.*, mgr.Name AS ApprovedByName FROM tbl_SalesVisitReport v LEFT JOIN tbl_login mgr ON v.ApprovedBy = mgr.User_Id WHERE v.Id = @Id AND v.CompanyID = @CompanyID";

            using (SqlCommand cmd = new SqlCommand(visitQuery, con))
            {
                cmd.Parameters.AddWithValue("@Id", visitId);
                cmd.Parameters.AddWithValue("@CompanyID", CompanyContext.CurrentCompanyID);
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    if (rdr.Read())
                    {
                        string attachmentLink = string.IsNullOrEmpty(rdr["AttachmentName"].ToString()) ? "N/A" : $"<a href='https://www.exc.aagroupindia.com/Uploads/{rdr["AttachmentName"]}' target='_blank'>📎 View Document</a>";
                        htmlDetails = $@"
                            <table border='1' cellspacing='0' cellpadding='8' style='border-collapse:collapse; width:100%; max-width: 800px; font-family:Arial,sans-serif; font-size:14px; color:#333; border: 1px solid #ccc;'>
                                <tr style='background-color:#f4f8fb;'><td style='width:35%;'><b>Visit Date</b></td><td>{Convert.ToDateTime(rdr["VisitDate"]):dd-MMM-yyyy}</td></tr>
                                <tr><td><b>Salesperson</b></td><td>{rdr["Salesperson"]}</td></tr>
                                <tr style='background-color:#f4f8fb;'><td><b>Customer Name</b></td><td>{rdr["CustomerName"]}</td></tr>
                                <tr><td><b>Department</b></td><td>{rdr["Department"]}</td></tr>
                                <tr style='background-color:#f4f8fb;'><td><b>Contact Person</b></td><td>{rdr["ContactPerson"]}</td></tr>
                                <tr><td><b>Visit Type</b></td><td>{rdr["VisitType"]}</td></tr>
                                <tr style='background-color:#f4f8fb;'><td><b>Discussion Points</b></td><td>{rdr["DiscussionPoints"].ToString().Replace(Environment.NewLine, "<br/>")}</td></tr>
                                <tr><td><b>Follow-Up Required</b></td><td>{rdr["FollowUpRequired"]}</td></tr>
                                <tr style='background-color:#f4f8fb;'><td><b>Next Follow-Up Date</b></td><td>{(rdr["NextFollowUpDate"] == DBNull.Value ? "N/A" : Convert.ToDateTime(rdr["NextFollowUpDate"]).ToString("dd-MMM-yyyy"))}</td></tr>
                                <tr><td><b>Status</b></td><td><b style='color:#19658A;'>{rdr["Status"]}</b></td></tr>
                                <tr style='background-color:#f4f8fb;'><td><b>Manager Remarks</b></td><td>{rdr["ManagerRemarks"]}</td></tr>
                                <tr><td><b>Approved Date</b></td><td>{(rdr["ApprovedDate"] == DBNull.Value ? "N/A" : Convert.ToDateTime(rdr["ApprovedDate"]).ToString("dd-MMM-yyyy HH:mm tt"))}</td></tr>
                                <tr style='background-color:#f4f8fb;'><td><b>Approved By</b></td><td>{rdr["ApprovedByName"]}</td></tr>
                                <tr><td><b>Attachment</b></td><td>{attachmentLink}</td></tr>
                            </table>";
                    }
                }
            }

            string commentQuery = "SELECT r.RespondentRole, u.Name AS RespondentName, r.ResponseText, r.ResponseDate FROM tbl_SalesVisitResponses r INNER JOIN tbl_login u ON r.RespondentCode = u.User_Id WHERE r.VisitId = @VisitId ORDER BY r.ResponseDate ASC";
            using (SqlCommand cmdComments = new SqlCommand(commentQuery, con))
            {
                cmdComments.Parameters.AddWithValue("@VisitId", visitId);
                using (SqlDataReader rdrC = cmdComments.ExecuteReader())
                {
                    if (rdrC.HasRows)
                    {
                        htmlDetails += "<br/><h4 style='font-family:Arial,sans-serif; color:#19658A; margin-bottom: 5px; border-bottom: 1px solid #eee; padding-bottom: 5px; max-width: 800px;'>Conversations:</h4><div style='font-family:Arial,sans-serif; font-size:14px; max-width: 800px;'>";
                        while (rdrC.Read())
                        {
                            bool isManager = rdrC["RespondentRole"].ToString().Equals("Manager", StringComparison.OrdinalIgnoreCase);
                            string align = isManager ? "right" : "left";
                            string bgColor = isManager ? "#e1f5fe" : "#fce4ec";
                            htmlDetails += $@"<div style='text-align:{align}; margin:8px 0;'><div style='display:inline-block; text-align:left; background-color:{bgColor}; padding:10px 15px; border-radius:8px; max-width:75%; border: 1px solid #ddd;'><b style='color:#19658A; font-size:12px;'>{rdrC["RespondentName"]}</b> <small style='color:#666;'>({Convert.ToDateTime(rdrC["ResponseDate"]):dd-MMM HH:mm})</small><br/><div style='margin-top:4px; color:#333; line-height: 1.4;'>{rdrC["ResponseText"].ToString().Replace(Environment.NewLine, "<br/>")}</div></div></div>";
                        }
                        htmlDetails += "</div>";
                    }
                }
            }
            return htmlDetails;
        }

        private void SendChatEmailNotification(string visitId, string commentText, string senderUserCode)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString))
                {
                    conn.Open();
                    string query = @"
                        SELECT SVR.CustomerName, Manager.Email AS ManagerEmail
                        FROM tbl_SalesVisitReport SVR 
                        INNER JOIN tbl_login Creator ON Creator.User_Id = SVR.CreatedByCode 
                        LEFT JOIN tbl_login Manager ON Manager.User_Id = Creator.ReportingManagerId
                        WHERE SVR.Id = @Id AND SVR.CompanyID = @CompanyID";

                    string emailTo = "";
                    string customerName = "";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", visitId);
                        cmd.Parameters.AddWithValue("@CompanyID", CompanyContext.CurrentCompanyID);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                customerName = reader["CustomerName"]?.ToString();
                                emailTo = reader["ManagerEmail"]?.ToString();
                            }
                        }
                    }

                    if (string.IsNullOrWhiteSpace(emailTo)) return;

                    string dataRichHtml = GetVisitEmailBody(visitId, conn);
                    string body = $@"<html><body style='font-family: Arial, sans-serif; color: #333;'>
                            <h2 style='color: #0056b3; margin-bottom: 15px;'>Sales Visit Report – Salesperson Reply</h2>
                            <div style='margin-bottom: 20px;'>{dataRichHtml}</div>
                            <div style='border: 2px solid #0056b3; padding: 15px; margin-top: 20px; max-width: 800px;'>
                                <h3 style='color: #0056b3; margin-top: 0; margin-bottom: 15px;'>Salesperson Reply</h3>
                                <p style='margin: 0 0 10px 0;'><b>Reply Date:</b> {DateTime.Now.ToString("dd-MMM-yyyy HH:mm tt")}</p>
                                <p style='margin: 0;'>{commentText.Replace(Environment.NewLine, "<br/>")}</p>
                            </div>
                            </body></html>";

                    // Secrets Management: Use CommunicationGateway (reads from Web.config), never hardcode credentials
                    CommunicationGateway.SendCustomEmail(emailTo, $"Sales Visit Report - Salesperson Reply", body);
                }
            }
            catch (Exception) { /* Fail silently */ }
        }
    }
}