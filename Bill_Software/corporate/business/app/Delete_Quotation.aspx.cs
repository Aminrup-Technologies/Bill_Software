using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace Bill_Software.corporate.business.app
{
    public partial class WebForm25 : System.Web.UI.Page
    {
        private const string RecordTypeQuotation = "Quotation";
        private const string RecordTypePurchaseOrder = "Purchase Order";

        protected void Page_Load(object sender, EventArgs e)
        {
            if (HttpContext.Current.Session["USERID"] == null)
            {
                Response.Redirect("~/index.aspx");
            }
            if (!IsPostBack)
            {
                BindClients();
                txtfromDate.Text = DateTime.Now.ToString("dd-MMM-yyyy");
                txttodate.Text = DateTime.Now.ToString("dd-MMM-yyyy");
            }
        }

        protected void btnSertch_Click(object sender, EventArgs e)
        {
            PanelOK.Visible = false;
            PanelError.Visible = false;

            string recordType;
            if (!TryGetSelectedRecordType(out recordType))
            {
                ShowReject("Select Quotation or Purchase Order.");
                return;
            }

            if (HttpContext.Current.Session["USERID"] == null)
            {
                Response.Redirect("~/index.aspx");
                return;
            }

            string cmdstring = @"select tbl_QuoPriSerTogather.PServiceName,tbl_Quotation.ID,tbl_Quotation.service_tax1,tbl_Quotation.sub_total,tbl_Quotation.Quotation_no,tbl_Quotation.Quotation_date,tbl_Quotation.Gross,tbl_Quotation.Service_tax,tbl_Quotation.Net_amount,tbl_Quotation.mailStatusDate,tbl_Client.Client_Name from tbl_Quotation LEFT OUTER join tbl_Client on tbl_Quotation.Client_Id=tbl_Client.Client_Id AND tbl_Client.CompanyID=@CompanyID LEFT OUTER JOIN tbl_QuoPriSerTogather on tbl_QuoPriSerTogather.qutno = tbl_Quotation.Quotation_no where tbl_Quotation.RecordType=@RecordType AND tbl_Quotation.CompanyID=@CompanyID";

            List<SqlParameter> sqlParams = new List<SqlParameter>();
            sqlParams.Add(new SqlParameter("@CompanyID", CompanyContext.CurrentCompanyID));
            sqlParams.Add(new SqlParameter("@RecordType", recordType));

            if (RadioButtonList1.SelectedIndex == 0)
            {
                BuindCompanyId();
                cmdstring += " AND tbl_Quotation.Client_Id=@ClientId";
                sqlParams.Add(new SqlParameter("@ClientId", lblclientId.Text));
            }
            else if (RadioButtonList1.SelectedIndex == 1)
            {
                cmdstring += " AND cast(tbl_Quotation.Quotation_date as datetime) between @FromDate and @ToDate";
                sqlParams.Add(new SqlParameter("@FromDate", txttodate.Text));
                sqlParams.Add(new SqlParameter("@ToDate", txtfromDate.Text));
            }
            else
            {
                BuindCompanyId();
                cmdstring += " AND tbl_Quotation.Client_Id=@ClientId AND cast(tbl_Quotation.Quotation_date as datetime) between @FromDate and @ToDate";
                sqlParams.Add(new SqlParameter("@ClientId", lblclientId.Text));
                sqlParams.Add(new SqlParameter("@FromDate", txttodate.Text));
                sqlParams.Add(new SqlParameter("@ToDate", txtfromDate.Text));
            }

            cmdstring += " order by tbl_Quotation.ID desc";
            ViewState["DeleteDocumentRecordType"] = recordType;
            Buinddatagrid(cmdstring, sqlParams.ToArray());
            btnSertch.Visible = false;
        }

        private void Buinddatagrid(string cmdstring, SqlParameter[] parameters)
        {
            DataTable dt = new DataTable();
            string connString = ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString;
            using (SqlConnection conn = new SqlConnection(connString))
            using (SqlCommand cmd = new SqlCommand(cmdstring, conn))
            {
                if (parameters != null)
                {
                    cmd.Parameters.AddRange(parameters);
                }
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }

            if (dt.Rows.Count > 0)
            {
                DataList1.Visible = true;
                DataList1.DataSource = dt;
                DataList1.DataBind();
            }
            else
            {
                DataList1.Visible = false;
                PanelError.Visible = true;
                lblErrorMsg.Text = "No Data Found...";
            }
        }

        private void BindClients()
        {
            cmbvendor.Items.Clear();
            string connString = ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString;
            using (SqlConnection conn = new SqlConnection(connString))
            using (SqlCommand cmd = new SqlCommand("SELECT Client_Name FROM tbl_Client WHERE CompanyID=@CompanyID ORDER BY Client_Name", conn))
            {
                cmd.Parameters.AddWithValue("@CompanyID", CompanyContext.CurrentCompanyID);
                conn.Open();
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    while (rdr.Read())
                    {
                        cmbvendor.Items.Add(rdr[0].ToString());
                    }
                }
            }
        }

        private void BuindCompanyId()
        {
            lblclientId.Text = "";
            string connString = ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString;
            using (SqlConnection conn = new SqlConnection(connString))
            using (SqlCommand cmd = new SqlCommand("SELECT Client_Id FROM tbl_Client WHERE Client_Name=@ClientName AND CompanyID=@CompanyID", conn))
            {
                cmd.Parameters.AddWithValue("@ClientName", cmbvendor.Text);
                cmd.Parameters.AddWithValue("@CompanyID", CompanyContext.CurrentCompanyID);
                conn.Open();
                using (SqlDataReader re = cmd.ExecuteReader())
                {
                    if (re.Read())
                    {
                        lblclientId.Text = re["Client_Id"].ToString();
                    }
                }
            }
        }

        protected void btnreset_Click(object sender, EventArgs e)
        {
            Response.Redirect("~/corporate/business/app/Delete_Quotation.aspx");
        }

        protected void DataList1_ItemCommand(object source, DataListCommandEventArgs e)
        {
            string documentNo = Convert.ToString(e.CommandArgument);
            string ID = Convert.ToString(e.CommandArgument);

            if (e.CommandName == "View")
            {
                string recordType;
                if (!TryGetSelectedRecordType(out recordType))
                {
                    ShowReject("Select Quotation or Purchase Order.");
                    return;
                }

                string qdate = buindalldata(ID, recordType);
                if (string.IsNullOrEmpty(qdate))
                {
                    ShowReject("Document was not found for the selected type and company.");
                    return;
                }

                if (recordType == RecordTypePurchaseOrder)
                {
                    Response.Redirect("/corporate/business/print/NewPurchaseOrder.aspx?ID=" + ID);
                    return;
                }

                DateTime fromdate = DateTime.Parse(Convert.ToDateTime(qdate).ToShortDateString());
                DateTime todate = DateTime.Parse(Convert.ToDateTime("12-Jun-2018").ToShortDateString());
                if (fromdate > todate)
                {
                    Response.Redirect("/corporate/business/print/NewQuotation.aspx?ID=" + ID);
                }
                else
                {
                    Response.Redirect("/corporate/business/print/Quotation.aspx?ID=" + ID);
                }
            }

            if (e.CommandName == "Delete")
            {
                DeleteDocument(documentNo);
            }
        }

        private void DeleteDocument(string documentNo)
        {
            PanelOK.Visible = false;
            PanelError.Visible = false;

            if (HttpContext.Current.Session["USERID"] == null)
            {
                Response.Redirect("~/index.aspx");
                return;
            }

            string selectedRecordType;
            if (!TryGetSelectedRecordType(out selectedRecordType))
            {
                ShowReject("Select Quotation or Purchase Order.");
                return;
            }

            if (string.IsNullOrWhiteSpace(documentNo))
            {
                ShowReject("Document number is required.");
                return;
            }

            int companyId = CompanyContext.CurrentCompanyID;
            string rejectReason = null;
            bool deleted = false;
            string connString = ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString;

            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();
                using (SqlTransaction trans = conn.BeginTransaction())
                {
                    try
                    {
                        DataTable target = LockTargetDocument(conn, trans, documentNo, companyId, selectedRecordType);
                        if (target.Rows.Count != 1)
                        {
                            rejectReason = "Document was not found for the current company.";
                            trans.Rollback();
                        }
                        else
                        {
                            string actualRecordType = Convert.ToString(target.Rows[0]["RecordType"]);
                            int actualCompanyId = Convert.ToInt32(target.Rows[0]["CompanyID"]);
                            string actualDocumentNo = Convert.ToString(target.Rows[0]["Quotation_no"]);
                            int parentId = Convert.ToInt32(target.Rows[0]["ID"]);

                            if (actualCompanyId != companyId
                                || !string.Equals(actualDocumentNo, documentNo, StringComparison.Ordinal)
                                || !string.Equals(actualRecordType, selectedRecordType, StringComparison.Ordinal))
                            {
                                rejectReason = "Document type, number, or company does not match the selected document.";
                                trans.Rollback();
                            }
                            else if (!IsDocumentNumberExclusive(conn, trans, documentNo))
                            {
                                rejectReason = "Document number is not unique across companies, so child rows without CompanyID cannot be isolated.";
                                trans.Rollback();
                            }
                            else
                            {
                                string status = "";
                                string pro = Convert.ToString(target.Rows[0]["Status1"]);
                                string inv = Convert.ToString(target.Rows[0]["Status2"]);
                                string pay = Convert.ToString(target.Rows[0]["PaymentStatus"]);

                                if (pro == "Yes" || inv == "Yes" || pay == "Yes")
                                {
                                    if (pro == "Yes") status = "Proforma Invoice";
                                    if (inv == "Yes") status = status + " Tax Invoice";
                                    if (pay == "Yes") status = status + " Payment Invoice";
                                    rejectReason = "Delete " + status;
                                    trans.Rollback();
                                }
                                else
                                {
                                    DeleteOwnedChildRows(conn, trans, documentNo, companyId);
                                    int parentDeleted = DeleteParentRow(conn, trans, parentId, documentNo, companyId, selectedRecordType);
                                    if (parentDeleted != 1)
                                    {
                                        rejectReason = "Parent delete did not affect exactly one row.";
                                        trans.Rollback();
                                    }
                                    else
                                    {
                                        trans.Commit();
                                        deleted = true;
                                    }
                                }
                            }
                        }
                    }
                    catch
                    {
                        try
                        {
                            trans.Rollback();
                        }
                        catch
                        {
                        }
                        rejectReason = "Delete failed. No rows were removed.";
                    }
                }
            }

            if (!deleted)
            {
                ShowReject(rejectReason ?? "Document was not found for the current company.");
                return;
            }

            PanelOK.Visible = true;
            lblOk.Text = "Data Deleted Successfully...";
            DataList1.Visible = false;
        }

        private DataTable LockTargetDocument(SqlConnection conn, SqlTransaction trans, string documentNo, int companyId, string recordType)
        {
            DataTable dt = new DataTable();
            using (SqlCommand cmd = new SqlCommand("SELECT ID, Quotation_no, CompanyID, RecordType, Status1, Status2, PaymentStatus FROM tbl_Quotation WITH (UPDLOCK, HOLDLOCK) WHERE Quotation_no=@QuotationNo AND CompanyID=@CompanyID AND RecordType=@RecordType", conn, trans))
            {
                cmd.Parameters.Add(ParentNumberParameter(documentNo));
                cmd.Parameters.Add(CompanyIdParameter(companyId));
                cmd.Parameters.Add(RecordTypeParameter(recordType));
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }
            return dt;
        }

        private bool IsDocumentNumberExclusive(SqlConnection conn, SqlTransaction trans, string documentNo)
        {
            using (SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM tbl_Quotation WITH (UPDLOCK, HOLDLOCK) WHERE Quotation_no=@QuotationNo", conn, trans))
            {
                cmd.Parameters.Add(ParentNumberParameter(documentNo));
                return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
            }
        }

        private void DeleteOwnedChildRows(SqlConnection conn, SqlTransaction trans, string documentNo, int companyId)
        {
            ExecuteDelete(conn, trans, "DELETE FROM tbl_Quotaion_details WHERE Quotation_no=@QuotationNo AND CompanyID=@CompanyID", new SqlParameter("@QuotationNo", SqlDbType.VarChar, -1) { Value = documentNo }, CompanyIdParameter(companyId));
            ExecuteDelete(conn, trans, "DELETE FROM tbl_quotation_vat WHERE Quotation_no=@QuotationNo", VatNumberParameter(documentNo));
            ExecuteDelete(conn, trans, "DELETE FROM tbl_QutPrimaryService WHERE qut_no=@QuotationNo AND CompanyID=@CompanyID", PrimaryNumberParameter(documentNo), CompanyIdParameter(companyId));
            ExecuteDelete(conn, trans, "DELETE FROM tbl_QutPaymentPhase WHERE qut_no=@QuotationNo AND CompanyID=@CompanyID", PhaseNumberParameter(documentNo), CompanyIdParameter(companyId));
            ExecuteDelete(conn, trans, "DELETE FROM tbl_QuoPserTerm WHERE qutno=@QuotationNo AND CompanyID=@CompanyID", TermNumberParameter(documentNo), CompanyIdParameter(companyId));
            ExecuteDelete(conn, trans, "DELETE FROM tbl_QutSiteAddress WHERE qut_no=@QuotationNo AND CompanyID=@CompanyID", SiteNumberParameter(documentNo), CompanyIdParameter(companyId));
        }

        private int DeleteParentRow(SqlConnection conn, SqlTransaction trans, int parentId, string documentNo, int companyId, string recordType)
        {
            using (SqlCommand cmd = new SqlCommand("DELETE FROM tbl_Quotation WHERE ID=@ID AND Quotation_no=@QuotationNo AND CompanyID=@CompanyID AND RecordType=@RecordType", conn, trans))
            {
                cmd.Parameters.Add(new SqlParameter("@ID", SqlDbType.Int) { Value = parentId });
                cmd.Parameters.Add(ParentNumberParameter(documentNo));
                cmd.Parameters.Add(CompanyIdParameter(companyId));
                cmd.Parameters.Add(RecordTypeParameter(recordType));
                return cmd.ExecuteNonQuery();
            }
        }

        private void ExecuteDelete(SqlConnection conn, SqlTransaction trans, string sql, params SqlParameter[] parameters)
        {
            using (SqlCommand cmd = new SqlCommand(sql, conn, trans))
            {
                cmd.Parameters.AddRange(parameters);
                cmd.ExecuteNonQuery();
            }
        }

        private static SqlParameter ParentNumberParameter(string documentNo)
        {
            return new SqlParameter("@QuotationNo", SqlDbType.VarChar, -1) { Value = documentNo };
        }

        private static SqlParameter CompanyIdParameter(int companyId)
        {
            return new SqlParameter("@CompanyID", SqlDbType.Int) { Value = companyId };
        }

        private static SqlParameter RecordTypeParameter(string recordType)
        {
            return new SqlParameter("@RecordType", SqlDbType.VarChar, 50) { Value = recordType };
        }

        private static SqlParameter VatNumberParameter(string documentNo)
        {
            return new SqlParameter("@QuotationNo", SqlDbType.VarChar, 100) { Value = documentNo };
        }

        private static SqlParameter PrimaryNumberParameter(string documentNo)
        {
            return new SqlParameter("@QuotationNo", SqlDbType.NVarChar, 250) { Value = documentNo };
        }

        private static SqlParameter PhaseNumberParameter(string documentNo)
        {
            return new SqlParameter("@QuotationNo", SqlDbType.NVarChar, 250) { Value = documentNo };
        }

        private static SqlParameter TermNumberParameter(string documentNo)
        {
            return new SqlParameter("@QuotationNo", SqlDbType.NVarChar, 550) { Value = documentNo };
        }

        private static SqlParameter SiteNumberParameter(string documentNo)
        {
            return new SqlParameter("@QuotationNo", SqlDbType.NVarChar, -1) { Value = documentNo };
        }

        private string buindalldata(string ID, string recordType)
        {
            string qdate = "";
            string connString = ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString;
            using (SqlConnection conn = new SqlConnection(connString))
            using (SqlCommand cmd = new SqlCommand("SELECT Quotation_no, Quotation_date, Client_Id, sub_total, Service_tax, Net_amount, cgstOrsgst, igst, RecordType FROM tbl_Quotation WHERE ID=@ID AND CompanyID=@CompanyID AND RecordType=@RecordType", conn))
            {
                cmd.Parameters.AddWithValue("@ID", ID);
                cmd.Parameters.AddWithValue("@CompanyID", CompanyContext.CurrentCompanyID);
                cmd.Parameters.AddWithValue("@RecordType", recordType);
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dtmain = new DataTable();
                    da.Fill(dtmain);
                    if (dtmain.Rows.Count > 0)
                    {
                        qdate = dtmain.Rows[0]["Quotation_date"].ToString();
                    }
                }
            }
            return qdate;
        }

        private bool TryGetSelectedRecordType(out string recordType)
        {
            recordType = "";
            if (rblDocumentType == null || rblDocumentType.SelectedItem == null)
            {
                return false;
            }

            string selected = rblDocumentType.SelectedValue;
            if (selected == RecordTypeQuotation || selected == RecordTypePurchaseOrder)
            {
                recordType = selected;
                return true;
            }
            return false;
        }

        private void ShowReject(string message)
        {
            PanelError.Visible = true;
            lblErrorMsg.Text = message;
        }
    }
}
