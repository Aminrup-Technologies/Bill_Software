using System;
using System.Collections.Generic;
using System.Linq;
using System.Data;
using System.Data.SqlClient;
using System.Configuration;
using System.Diagnostics;
using System.Web;
using System.Web.UI.WebControls;
using System.Text;

namespace Bill_Software.corporate.business.app
{
    public partial class Edit_quatation_v2 : System.Web.UI.Page
    {
        DB_UTILITY DbCL = new DB_UTILITY();
        DataTable dtphasetype = new DataTable();
        DataTable dtPhasefees = new DataTable();
        DataTable dtPCat = new DataTable();
        DataTable dtPCat1 = new DataTable();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (HttpContext.Current.Session["USERID"] == null)
            {
                Response.Redirect("~/index.aspx");
                return;
            }

            if (!IsPostBack)
            {
                BindDropdowns();
                txtfromDate.Text = DateTime.Now.ToString("dd-MMM-yyyy");
                txttodate.Text = DateTime.Now.ToString("dd-MMM-yyyy");
                WizardMultiView.ActiveViewIndex = 0;
            }
        }

        private void BindDropdowns()
        {
            string connStr = ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString;
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();

                // 1. GLOBAL RESOURCE: Sales Persons (No Company Filter, displays "Name [User_Id]")
                string salesQuery = "SELECT Id, (Name + ' [' + User_Id + ']') AS DisplayName FROM tbl_login WHERE IsActive = 1 ORDER BY Name";
                using (SqlCommand cmd = new SqlCommand(salesQuery, conn))
                {
                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        DataTable dtSales = new DataTable();
                        da.Fill(dtSales);

                        cmbSalesPerson.DataSource = dtSales;
                        cmbSalesPerson.DataTextField = "DisplayName";
                        cmbSalesPerson.DataValueField = "Id";
                        cmbSalesPerson.DataBind();
                        cmbSalesPerson.Items.Insert(0, new ListItem("-- Select Sales Person --", "0"));
                    }
                }

                // 2. ISOLATED RESOURCE: Clients (Strictly Filtered by CompanyContext)
                string clientQuery = "SELECT Client_Id, Client_Name FROM tbl_Client WHERE CompanyID = @CompanyID ORDER BY Client_Name";
                using (SqlCommand cmd = new SqlCommand(clientQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@CompanyID", CompanyContext.CurrentCompanyID);
                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        DataTable dtClients = new DataTable();
                        da.Fill(dtClients);

                        cmbvendor.DataSource = dtClients;
                        cmbvendor.DataTextField = "Client_Name";
                        cmbvendor.DataValueField = "Client_Name"; // Vendor search maps by name
                        cmbvendor.DataBind();
                        cmbvendor.Items.Insert(0, new ListItem("--Select Client to Search--", "0"));

                        cmbClient.DataSource = dtClients;
                        cmbClient.DataTextField = "Client_Name";
                        cmbClient.DataValueField = "Client_Id"; // Edit mapping binds by ID
                        cmbClient.DataBind();
                        cmbClient.Items.Insert(0, new ListItem("--Select Client--", "0"));
                    }
                }
            }

            DbCL.FillCombo(ddlPlaceOfSupply, "Select City_Name from tbl_City order by City_Name asc");
        }

        private void ShowAlert(string message, bool isError)
        {
            PanelGlobalAlert.Visible = true;
            lblGlobalAlert.Text = message;
            PanelGlobalAlert.BackColor = isError ? System.Drawing.Color.FromArgb(255, 238, 238) : System.Drawing.Color.FromArgb(238, 255, 221);
            lblGlobalAlert.ForeColor = isError ? System.Drawing.Color.Red : System.Drawing.Color.Green;
        }

        // ================= WIZARD VIEW 0: SEARCH & SELECT =================

        protected void btnSertch_Click(object sender, EventArgs e)
        {
            string clientId = GetClientId(cmbvendor.Text);

            // Full-Stack CompanyContext segregation applied to Search
            string cmdstring = @"
            SELECT s.PServiceName, q.ID, q.service_tax1, q.sub_total, q.Quotation_no, 
                   q.Quotation_date, q.Gross, q.Service_tax, q.Net_amount, q.mailStatusDate, 
                   c.Client_Name, q.RecordType 
            FROM tbl_Quotation q
            LEFT OUTER JOIN tbl_Client c ON q.Client_Id = c.Client_Id 
            OUTER APPLY (
                SELECT TOP 1 PServiceName FROM tbl_QuoPriSerTogather 
                WHERE qutno = q.Quotation_no ORDER BY TimeStamp DESC
            ) s
            WHERE q.CompanyID = @CompanyID ";

            SqlCommand cmd = new SqlCommand();
            cmd.Parameters.AddWithValue("@CompanyID", CompanyContext.CurrentCompanyID);

            if (RadioButtonList1.SelectedIndex == 0) // Only Client
            {
                cmdstring += " AND q.Client_Id = @ClientId ";
                cmd.Parameters.AddWithValue("@ClientId", clientId);
            }
            else if (RadioButtonList1.SelectedIndex == 1) // Only Date
            {
                cmdstring += " AND CAST(q.Quotation_date AS DATETIME) BETWEEN @FromDate AND @ToDate ";
                cmd.Parameters.AddWithValue("@FromDate", txtfromDate.Text);
                cmd.Parameters.AddWithValue("@ToDate", txttodate.Text);
            }
            else // Client & Date
            {
                cmdstring += " AND q.Client_Id = @ClientId ";
                cmdstring += " AND CAST(q.Quotation_date AS DATETIME) BETWEEN @FromDate AND @ToDate ";
                cmd.Parameters.AddWithValue("@ClientId", clientId);
                cmd.Parameters.AddWithValue("@FromDate", txtfromDate.Text);
                cmd.Parameters.AddWithValue("@ToDate", txttodate.Text);
            }

            cmdstring += " ORDER BY q.ID DESC";
            cmd.CommandText = cmdstring;

            DbCL.Sqlconnection();
            DbCL.ConnectDb();
            cmd.Connection = DbCL.Conn;

            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                DataTable dt = new DataTable();
                da.Fill(dt);
                if (dt.Rows.Count > 0)
                {
                    DataList1.DataSource = dt;
                    DataList1.DataBind();
                    PanelGlobalAlert.Visible = false;
                }
                else
                {
                    DataList1.DataSource = null;
                    DataList1.DataBind();
                    ShowAlert("No records found.", true);
                }
            }
            DbCL.Conn.Close();
            cmd.Dispose();
        }

        private string GetClientId(string clientName)
        {
            using (SqlConnection con = new SqlConnection(ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString))
            using (SqlCommand cmd = new SqlCommand("SELECT Client_Id FROM tbl_Client WHERE Client_Name=@name AND CompanyID=@CompanyID", con))
            {
                cmd.Parameters.AddWithValue("@name", clientName);
                cmd.Parameters.AddWithValue("@CompanyID", CompanyContext.CurrentCompanyID);
                con.Open();
                object res = cmd.ExecuteScalar();
                return res != null ? res.ToString() : "";
            }
        }

        protected void btnreset_Click(object sender, EventArgs e)
        {
            Response.Redirect("~/corporate/business/app/Edit_quatation_v2.aspx");
        }

        protected void DataList1_ItemCommand(object source, DataListCommandEventArgs e)
        {
            if (e.CommandName == "Select")
            {
                string Quotation_no = Convert.ToString(e.CommandArgument);
                lbl_recordno.Text = Quotation_no;
                lblqno.Text = Quotation_no;

                string cmdstring = @"select Product_Code as ProductId, Product_id as Product_code, Product_name as ProductName, Type, sail_rate as Sail_Rate, 
                                     Service_tax_rate as Tax_Rate, Unit, Quantity, ProductOrServiceCat, specification as Brand, Misc as Specification, 
                                     ItemNo, MaterialNo, PackSize, ItemRemarks, discount_rate as Discount_Rate, Sl_no, DeliveryDate, Department 
                                     from tbl_Quotaion_details 
                                     where Quotation_no=@Quotation_no AND CompanyID=@CompanyID AND IsLatest = 1 AND IsDeleted = 0 order by CAST(Sl_no as int)";

                SqlParameter[] pram = {
                    new SqlParameter("@Quotation_no", Quotation_no),
                    new SqlParameter("@CompanyID", CompanyContext.CurrentCompanyID)
                };

                DataTable dtLoaded = DbCL.SPreturn_dt(cmdstring, pram);
                HydrateMasterBaselinesFromProductMaster(dtLoaded);
                ViewState["PhaseProductData"] = dtLoaded;
                gd_Service_Product.DataSource = dtLoaded;
                gd_Service_Product.DataBind();

                Bindcombo();

                if (dtLoaded != null && dtLoaded.Rows.Count > 0)
                {
                    string originalCategory = dtLoaded.Rows[0]["ProductOrServiceCat"].ToString();
                    ListItem catItem = cmbproduct_service.Items.FindByText(originalCategory);
                    if (catItem == null) catItem = cmbproduct_service.Items.FindByValue(originalCategory);

                    if (catItem != null)
                    {
                        cmbproduct_service.ClearSelection();
                        catItem.Selected = true;

                        PanelCatalogGrid.Visible = true;
                        string catQuery = "select Id, Product_code, ProductID, ProductOrServiceCat, Brand, ProductName, Specification, Type,Sail_Rate,Tax_Rate,Unit from tbl_NewProduct where ProductOrServiceCat=@Cat AND CompanyID=@CompanyID order by Id,ProductName";
                        SqlParameter[] catParam = {
                            new SqlParameter("@Cat", originalCategory),
                            new SqlParameter("@CompanyID", CompanyContext.CurrentCompanyID)
                        };
                        DataTable dtproductWithCat = DbCL.SPreturn_dt(catQuery, catParam);

                        if (dtproductWithCat.Rows.Count > 0)
                        {
                            gridProdWithCat.DataSource = dtproductWithCat;
                            gridProdWithCat.DataBind();
                            ViewState["dtprocat"] = dtproductWithCat;
                        }
                    }
                }

                BindQuotationDetails(Quotation_no);
                BindPaymentPhases(Quotation_no);
                LoadPrimaryServices(Quotation_no);
                ToggleGridColumns();

                WizardMultiView.ActiveViewIndex = 1;
            }
        }

        // ================= WIZARD VIEW 1: BASIC DETAILS =================

        protected void btnNext1_Click(object sender, EventArgs e)
        {
            PanelGlobalAlert.Visible = false;
            WizardMultiView.ActiveViewIndex = 2;
        }

        private void BindQuotationDetails(string quotationNo)
        {
            string storedSalesPersonId = "";
            string query = "SELECT * FROM tbl_Quotation WHERE Quotation_no = @Quotation_no AND CompanyID = @CompanyID";
            using (SqlConnection conn = new SqlConnection(ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@Quotation_no", quotationNo);
                cmd.Parameters.AddWithValue("@CompanyID", CompanyContext.CurrentCompanyID);
                conn.Open();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        DateTime tempDate;
                        if (DateTime.TryParseExact(reader["Quotation_date"].ToString(), "dd-MMM-yyyy", null, System.Globalization.DateTimeStyles.None, out tempDate))
                            txtquotationDate.Text = tempDate.ToString("dd-MMM-yyyy");
                        else
                            txtquotationDate.Text = reader["Quotation_date"].ToString();

                        string cid = reader["Client_Id"].ToString();
                        if (cmbClient.Items.FindByValue(cid) != null) cmbClient.SelectedValue = cid;

                        storedSalesPersonId = reader["SalesPersonId"] == DBNull.Value
                            ? ""
                            : Convert.ToString(reader["SalesPersonId"]);

                        txt_valdays.Text = reader["ValidityDays"].ToString();
                        SetDropdownValue(DDL_ItemViewType, reader["DetailedView"].ToString());
                        SetDropdownValue(DDL_DiscountView, reader["DiscountView"].ToString());
                        SetDropdownValue(ddlPlaceOfSupply, reader["PlaceofSupply"].ToString());

                        string delTenure = reader["DeliveryTenure"].ToString();
                        if (DDL_DeliveryTerms.Items.FindByText(delTenure) != null)
                        {
                            SetDropdownValue(DDL_DeliveryTerms, delTenure);
                            manualInputRow.Style["display"] = "none";
                        }
                        else
                        {
                            DDL_DeliveryTerms.SelectedValue = "4";
                            txt_deltrms.Text = delTenure;
                            manualInputRow.Style["display"] = "";
                        }

                        string pkgCharges = reader["PackingCharges"].ToString();
                        if (DDL_pkgfrwd.Items.FindByText(pkgCharges) != null)
                        {
                            SetDropdownValue(DDL_pkgfrwd, pkgCharges);
                            manualInputPkgRow.Style["display"] = "none";
                        }
                        else
                        {
                            DDL_pkgfrwd.SelectedValue = "3";
                            txt_pkgfrwd.Text = pkgCharges;
                            manualInputPkgRow.Style["display"] = "";
                        }

                        txt_remarks.Text = reader["Remarks"].ToString();
                        txt_tcs_amnt.Text = reader["TCS_Amount"] != DBNull.Value ? Convert.ToDecimal(reader["TCS_Amount"]).ToString("0.00") : "0.00";
                        txt_tcs_percent.Text = reader["TCS_Percent"] != DBNull.Value ? Convert.ToDecimal(reader["TCS_Percent"]).ToString("0.00") : "0.00";
                        txt_delivery_amnt.Text = reader["Freight_Amount"] != DBNull.Value ? Convert.ToDecimal(reader["Freight_Amount"]).ToString("0.00") : "0.00";
                        txt_freight_percent.Text = reader["Freight_VAT_Percent"] != DBNull.Value ? Convert.ToDecimal(reader["Freight_VAT_Percent"]).ToString("0.00") : "0.00";
                        TextBox1.Text = reader["OtherCharge_Name"].ToString();
                        txt_othr_amnt.Text = reader["OtherCharge_Amount"] != DBNull.Value ? Convert.ToDecimal(reader["OtherCharge_Amount"]).ToString("0.00") : "0.00";

                        string rType = reader["RecordType"].ToString();
                        if (rType == "Quotation")
                        {
                            rbQt.Checked = true; rbPo.Checked = false; PO_DataInputs.Visible = false;
                        }
                        else
                        {
                            rbQt.Checked = false; rbPo.Checked = true; PO_DataInputs.Visible = true;
                            txb_ponumber.Text = reader["PO_Number"].ToString();
                            txb_donumber.Text = reader["DO_Number"].ToString();
                            txb_podate.Text = FormatDate(reader["PO_Date"].ToString());
                            txb_strtdt.Text = FormatDate(reader["Validity_StartDate"].ToString());
                            txb_enddt.Text = FormatDate(reader["Validity_EndDate"].ToString());
                        }

                        RadioButtonGst.SelectedValue = reader["cgstOrsgst"].ToString().Trim().ToUpper() == "YES" ? "1" : "0";

                        if (reader["ReferenceData"].ToString() == "Yes")
                        {
                            rbYes.Checked = true; rbNo.Checked = false;
                            txt_clientrefname.Text = reader["ReferenceName"].ToString();
                            txt_clientrefid.Text = reader["ReferenceId"].ToString();
                            txt_clientrefdate.Text = FormatDate(reader["ReferenceDate"].ToString());
                        }
                        else
                        {
                            rbYes.Checked = false; rbNo.Checked = true;
                            txt_clientrefname.Text = "N/A"; txt_clientrefid.Text = "N/A"; txt_clientrefdate.Text = "01-Jan-2000";
                        }
                    }
                }
            }

            SelectStoredSalesPerson(storedSalesPersonId);
        }

        private object SelectedSalesPersonValue()
        {
            string selected = cmbSalesPerson.SelectedValue;
            if (string.IsNullOrEmpty(selected) || selected == "0")
                return DBNull.Value;
            return selected;
        }

        private void SelectStoredSalesPerson(string salesPersonId)
        {
            if (string.IsNullOrWhiteSpace(salesPersonId)) return;

            if (cmbSalesPerson.Items.FindByValue(salesPersonId) == null)
            {
                using (SqlConnection conn = new SqlConnection(ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString))
                using (SqlCommand cmd = new SqlCommand("SELECT (Name + ' [' + User_Id + ']') FROM tbl_login WHERE Id = @Id", conn))
                {
                    cmd.Parameters.AddWithValue("@Id", salesPersonId);
                    conn.Open();
                    object name = cmd.ExecuteScalar();
                    if (name != null && name != DBNull.Value)
                        cmbSalesPerson.Items.Add(new ListItem(Convert.ToString(name), salesPersonId));
                }
            }

            if (cmbSalesPerson.Items.FindByValue(salesPersonId) != null)
                cmbSalesPerson.SelectedValue = salesPersonId;
        }

        private void SetDropdownValue(DropDownList ddl, string text)
        {
            ListItem item = ddl.Items.FindByText(text);
            ddl.ClearSelection();
            if (item != null) item.Selected = true;
        }

        // ================= WIZARD VIEW 2: CATALOG =================

        private void Bindcombo()
        {
            string cmdstring = "select ProductOrServiceCat from tbl_NewparentProduct WHERE CompanyID=@CompanyID order by ProductOrServiceCat asc";
            cmbproduct_service.Items.Clear();
            cmbproduct_service.Items.Add("--Select--");
            using (SqlConnection con = new SqlConnection(ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString))
            using (SqlCommand cmd = new SqlCommand(cmdstring, con))
            {
                cmd.Parameters.AddWithValue("@CompanyID", CompanyContext.CurrentCompanyID);
                con.Open();
                using (SqlDataReader re = cmd.ExecuteReader()) { while (re.Read()) cmbproduct_service.Items.Add(re.GetValue(0).ToString()); }
            }
        }

        protected void btnPrev2_Click(object sender, EventArgs e)
        {
            PanelGlobalAlert.Visible = false;
            WizardMultiView.ActiveViewIndex = 1;
        }

        protected void Button2_Click(object sender, EventArgs e)
        {
            PanelCatalogGrid.Visible = true;
            string cmdstring = "select Id, Product_code, ProductID, ProductOrServiceCat, Brand, ProductName, Specification, Type,Sail_Rate,Tax_Rate,Unit from tbl_NewProduct where ProductOrServiceCat=@Cat AND CompanyID=@CompanyID order by Id,ProductName";
            SqlParameter[] pram = {
                new SqlParameter("@Cat", cmbproduct_service.Text),
                new SqlParameter("@CompanyID", CompanyContext.CurrentCompanyID)
            };
            DataTable dtproductWithCat = DbCL.SPreturn_dt(cmdstring, pram);
            if (dtproductWithCat.Rows.Count > 0)
            {
                gridProdWithCat.DataSource = dtproductWithCat;
                gridProdWithCat.DataBind();
                ViewState["dtprocat"] = dtproductWithCat;
            }
        }

        protected void btnNext2_Click(object sender, EventArgs e)
        {
            PanelGlobalAlert.Visible = false;

            if (ViewState["PhaseProductData"] == null)
            {
                dtPCat.Columns.Add("ProductId", typeof(string));
                dtPCat.Columns.Add("Product_code", typeof(string));
                dtPCat.Columns.Add("ProductName", typeof(string));
                dtPCat.Columns.Add("Specification", typeof(string));
                dtPCat.Columns.Add("Sail_Rate", typeof(string));
                dtPCat.Columns.Add("Discount_Rate", typeof(string));
                dtPCat.Columns.Add("Tax_Rate", typeof(string));
                dtPCat.Columns.Add("Quantity", typeof(string));
                dtPCat.Columns.Add("Brand", typeof(string));
                dtPCat.Columns.Add("Type", typeof(string));
                dtPCat.Columns.Add("Unit", typeof(string));
                dtPCat.Columns.Add("ItemNo", typeof(string));
                dtPCat.Columns.Add("MaterialNo", typeof(string));
                dtPCat.Columns.Add("PackSize", typeof(string));
                dtPCat.Columns.Add("ItemRemarks", typeof(string));
                dtPCat.Columns.Add("ProductOrServiceCat", typeof(string));
                dtPCat.Columns.Add("DeliveryDate", typeof(string));
                dtPCat.Columns.Add("Department", typeof(string));
                dtPCat.Columns.Add("Sl_no", typeof(string));
                dtPCat.Columns.Add("Master_Sail_Rate", typeof(string));
                dtPCat.Columns.Add("Master_Tax_Rate", typeof(string));
                dtPCat.Columns.Add("Master_Unit", typeof(string));
                ViewState["PhaseProductData"] = dtPCat;
            }
            else
            {
                dtPCat = (DataTable)ViewState["PhaseProductData"];
            }

            // Phase A.6.2: Add to Cart is unblocked — Rate/Tax/Unit are edited on Step 3 cart.
            EnsureMasterBaselineColumns(dtPCat);

            bool itemsAdded = false;
            for (int i = 0; i < gridProdWithCat.Rows.Count; i++)
            {
                CheckBox chkdtp = (CheckBox)gridProdWithCat.Rows[i].FindControl("chkdtp");
                if (chkdtp != null && chkdtp.Checked)
                {
                    string sailRateText = ((Label)gridProdWithCat.Rows[i].FindControl("Sail_Rate"))?.Text ?? "";
                    string unit = ((Label)gridProdWithCat.Rows[i].FindControl("Unit"))?.Text ?? "";
                    string tax = ((Label)gridProdWithCat.Rows[i].FindControl("Tax_Rate"))?.Text ?? "";

                    DataRow dr = dtPCat.NewRow();
                    dr["ProductId"] = ((Label)gridProdWithCat.Rows[i].FindControl("ProductID")).Text;
                    dr["Product_code"] = ((Label)gridProdWithCat.Rows[i].FindControl("Product_code")).Text;
                    dr["ProductName"] = ((Label)gridProdWithCat.Rows[i].FindControl("ProductName")).Text;
                    dr["Brand"] = ((Label)gridProdWithCat.Rows[i].FindControl("Brand")).Text;
                    dr["Specification"] = ((Label)gridProdWithCat.Rows[i].FindControl("Specification")).Text;
                    dr["Quantity"] = "1";
                    dr["Discount_Rate"] = "0";
                    dr["ItemNo"] = "";
                    dr["MaterialNo"] = "";
                    dr["PackSize"] = "";
                    dr["ItemRemarks"] = "";
                    dr["Sail_Rate"] = sailRateText;
                    dr["Tax_Rate"] = tax;
                    dr["Type"] = ((Label)gridProdWithCat.Rows[i].FindControl("Type")).Text;
                    dr["Unit"] = unit;
                    dr["ProductOrServiceCat"] = ((Label)gridProdWithCat.Rows[i].FindControl("ProductOrServiceCat")).Text;

                    if (dtPCat.Columns.Contains("DeliveryDate")) dr["DeliveryDate"] = "";
                    if (dtPCat.Columns.Contains("Department")) dr["Department"] = "";
                    if (dtPCat.Columns.Contains("Sl_no")) dr["Sl_no"] = "0";
                    dr["Master_Sail_Rate"] = sailRateText;
                    dr["Master_Tax_Rate"] = tax;
                    dr["Master_Unit"] = unit;

                    dtPCat.Rows.Add(dr);
                    itemsAdded = true;
                    chkdtp.Checked = false;
                }
            }

            if (itemsAdded || dtPCat.Rows.Count > 0)
            {
                ViewState["PhaseProductData"] = dtPCat;
                gd_Service_Product.DataSource = dtPCat;
                gd_Service_Product.DataBind();
                ToggleGridColumns();
                TakePservice(cmbproduct_service.Text);
                WizardMultiView.ActiveViewIndex = 3;
            }
            else
            {
                ShowAlert("Please check at least one product before proceeding.", true);
            }
        }

        private void TakePservice(string pservice)
        {
            if (string.IsNullOrWhiteSpace(pservice) || pservice == "--Select--") return;

            if (ViewState["pService"] == null)
            {
                dtPCat1.Columns.Add("ProductCatagory", typeof(string));
                ViewState["pService"] = dtPCat1;
            }
            dtPCat1 = (DataTable)ViewState["pService"];

            bool exists = false;
            foreach (DataRow row in dtPCat1.Rows) { if (row["ProductCatagory"].ToString() == pservice) exists = true; }
            if (!exists)
            {
                DataRow dr = dtPCat1.NewRow();
                dr["ProductCatagory"] = pservice;
                dtPCat1.Rows.Add(dr);
            }
            gridps.DataSource = dtPCat1; gridps.DataBind();
            ViewState["pService"] = dtPCat1;
        }

        // ================= WIZARD VIEW 3: CART =================

        private void SaveCartToViewState()
        {
            DataTable dt = ViewState["PhaseProductData"] as DataTable;
            if (dt == null) return;
            // Inactive wizard steps restore an empty grid. Do not wipe the cart with that.
            if (gd_Service_Product.Rows.Count != dt.Rows.Count) return;

            // Loaded lines come from Service_tax_rate (int) and numeric rates.
            // Grid text such as 18.5 must stay text so the cart check can reject it.
            EnsureCartTextColumn(dt, "Tax_Rate");
            EnsureCartTextColumn(dt, "Sail_Rate");
            EnsureCartTextColumn(dt, "Discount_Rate");

            for (int i = 0; i < gd_Service_Product.Rows.Count; i++)
            {
                GridViewRow row = gd_Service_Product.Rows[i];
                if (row.RowType == DataControlRowType.DataRow)
                {
                    Func<string, string> GetGridValue = (controlId) =>
                    {
                        System.Web.UI.Control ctrl = row.FindControl(controlId);
                        if (ctrl is TextBox) return ((TextBox)ctrl).Text;
                        if (ctrl is Label) return ((Label)ctrl).Text;
                        return "";
                    };

                    dt.Rows[i]["Quantity"] = GetGridValue("Quantity");
                    dt.Rows[i]["Sail_Rate"] = GetGridValue("Sail_Rate");
                    dt.Rows[i]["Discount_Rate"] = GetGridValue("Discount_Rate");
                    if (dt.Columns.Contains("Unit"))
                        dt.Rows[i]["Unit"] = GetGridValue("Unit");
                    if (dt.Columns.Contains("Tax_Rate"))
                        dt.Rows[i]["Tax_Rate"] = GetGridValue("Tax_Rate");
                    dt.Rows[i]["Brand"] = GetGridValue("Brand");
                    dt.Rows[i]["Specification"] = GetGridValue("Specification");
                    dt.Rows[i]["ItemNo"] = GetGridValue("ItemNo");
                    dt.Rows[i]["MaterialNo"] = GetGridValue("MaterialNo");
                    dt.Rows[i]["PackSize"] = GetGridValue("PackSize");
                    dt.Rows[i]["ItemRemarks"] = GetGridValue("ItemRemarks");

                    if (!rbQt.Checked && dt.Columns.Contains("DeliveryDate"))
                    {
                        dt.Rows[i]["DeliveryDate"] = GetGridValue("DeliveryDate");
                        dt.Rows[i]["Department"] = GetGridValue("Department");
                    }
                }
            }
            ViewState["PhaseProductData"] = dt;
        }

        private static void EnsureCartTextColumn(DataTable dt, string columnName)
        {
            if (dt == null || !dt.Columns.Contains(columnName)) return;
            DataColumn current = dt.Columns[columnName];
            if (current.DataType == typeof(string)) return;

            DataColumn text = new DataColumn(columnName + "__text", typeof(string));
            dt.Columns.Add(text);
            foreach (DataRow row in dt.Rows)
            {
                object value = row[current];
                row[text] = value == DBNull.Value || value == null
                    ? ""
                    : Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture);
            }
            int ordinal = current.Ordinal;
            dt.Columns.Remove(current);
            text.ColumnName = columnName;
            text.SetOrdinal(ordinal);
        }

        protected void btnAddMoreProducts_Click(object sender, EventArgs e)
        {
            PanelGlobalAlert.Visible = false;
            SaveCartToViewState();
            WizardMultiView.ActiveViewIndex = 2;
        }

        protected void gd_Service_Product_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            SaveCartToViewState();
            DataTable dt = (DataTable)ViewState["PhaseProductData"];
            int index = Convert.ToInt32(e.CommandArgument);

            if (e.CommandName == "MoveUp" && index > 0)
            {
                DataRow dr = dt.NewRow();
                dr.ItemArray = dt.Rows[index].ItemArray;
                dt.Rows.RemoveAt(index);
                dt.Rows.InsertAt(dr, index - 1);
            }
            else if (e.CommandName == "MoveDown" && index < dt.Rows.Count - 1)
            {
                DataRow dr = dt.NewRow();
                dr.ItemArray = dt.Rows[index].ItemArray;
                dt.Rows.RemoveAt(index);
                dt.Rows.InsertAt(dr, index + 1);
            }
            else if (e.CommandName == "DeleteRow")
            {
                dt.Rows.RemoveAt(index);
            }

            ViewState["PhaseProductData"] = dt;
            gd_Service_Product.DataSource = dt;
            gd_Service_Product.DataBind();
            ToggleGridColumns();
            ClientScript.RegisterStartupScript(this.GetType(), "recalc", "calculateCart();", true);
        }

        protected void btnPrev3_Click(object sender, EventArgs e)
        {
            PanelGlobalAlert.Visible = false;
            SaveCartToViewState();
            WizardMultiView.ActiveViewIndex = 2;
        }

        protected void btnNext3_Click(object sender, EventArgs e)
        {
            PanelGlobalAlert.Visible = false;
            SaveCartToViewState();
            DataTable currentCart = (DataTable)ViewState["PhaseProductData"];

            if (currentCart == null || currentCart.Rows.Count == 0)
            {
                ShowAlert("Cart is empty! Add products to proceed.", true);
                return;
            }

            // Server-side mirror of validateCart(): Qty, Rate, Unit, Tax (0 tax allowed).
            string cartError;
            if (!TryValidateCartCompleteness(currentCart, out cartError))
            {
                ShowAlert(cartError, true);
                return;
            }

            // Optional Product Master sync — never silent; default is document-only.
            if (rblLineSyncScope != null && rblLineSyncScope.SelectedValue == "Master")
            {
                string syncMsg;
                if (!TrySyncCartLinesToProductMaster(currentCart, out syncMsg))
                {
                    ShowAlert(syncMsg, true);
                    return;
                }
                if (!string.IsNullOrWhiteSpace(syncMsg))
                    ShowAlert(syncMsg, false);
            }

            bindphaseType(lblqno.Text);
            WizardMultiView.ActiveViewIndex = 4;
        }

        protected void btnPrev4_Click(object sender, EventArgs e)
        {
            PanelGlobalAlert.Visible = false;
            WizardMultiView.ActiveViewIndex = 3;
        }

        // ================= WIZARD FINAL SAVE METHODS =================

        protected void btnSabe_Click(object sender, EventArgs e)
        {
            try { DataUpdaterMethod(); }
            catch (Exception ex)
            {
                Debug.WriteLine("Edit_quatation_v2.btnSabe_Click: " + ex);
                if (ex.StackTrace != null)
                    Debug.WriteLine("Edit_quatation_v2.btnSabe_Click stack: " + ex.StackTrace);
                ShowAlert(DescribeSaveFailure(ex), true);
            }
        }

        protected void btnNew_Click(object sender, EventArgs e)
        {
            try { MagicianNew(); }
            catch (Exception ex)
            {
                Debug.WriteLine("Edit_quatation_v2.btnNew_Click: " + ex);
                if (ex.StackTrace != null)
                    Debug.WriteLine("Edit_quatation_v2.btnNew_Click stack: " + ex.StackTrace);
                ShowAlert(DescribeSaveFailure(ex), true);
            }
        }

        // --- CORE UPDATE LOGIC: Soft-Delete Details, Update Header ---
        private void DataUpdaterMethod()
        {
            string userId = HttpContext.Current.Session["USERID"]?.ToString() ?? "FLM03";
            string qno = lblqno.Text;
            int companyId = CompanyContext.CurrentCompanyID;

            string query = "select Status1, Status2, PaymentStatus from tbl_Quotation where Quotation_no=@Quotation_no AND CompanyID=@CompanyID";
            SqlParameter[] checkParam = {
                new SqlParameter("@Quotation_no", qno),
                new SqlParameter("@CompanyID", companyId)
            };
            DataTable dtProInvPay = DbCL.SPreturn_dt(query, checkParam);

            if (dtProInvPay.Rows.Count > 0)
            {
                string pro = dtProInvPay.Rows[0]["Status1"].ToString();
                string inv = dtProInvPay.Rows[0]["Status2"].ToString();
                string pay = dtProInvPay.Rows[0]["PaymentStatus"].ToString();

                if (pro == "Yes" || inv == "Yes" || pay == "Yes")
                {
                    ShowAlert("Cannot update. Please delete associated invoices/DO first.", true);
                    return;
                }
            }

            SaveCartToViewState();
            string saveBlock;
            if (!TryValidateDocumentForSave(out saveBlock))
            {
                ShowAlert(saveBlock, true);
                return;
            }

            decimal new_sub_total = 0, new_total_Service = 0, new_Gross_amount = 0;
            string cnnString = ConfigurationManager.ConnectionStrings["DbConn"].ToString();

            using (SqlConnection conn = new SqlConnection(cnnString))
            {
                conn.Open();
                using (SqlCommand lockCmd = new SqlCommand("sp_getapplock", conn))
                {
                    lockCmd.CommandType = CommandType.StoredProcedure;
                    lockCmd.Parameters.AddWithValue("@Resource", "Lock_Quotation_" + qno);
                    lockCmd.Parameters.AddWithValue("@LockMode", "Exclusive");
                    lockCmd.Parameters.AddWithValue("@LockOwner", "Session");
                    lockCmd.Parameters.AddWithValue("@DbPrincipal", "public");

                    SqlParameter returnCode = new SqlParameter("@return_value", SqlDbType.Int) { Direction = ParameterDirection.ReturnValue };
                    lockCmd.Parameters.Add(returnCode); lockCmd.ExecuteNonQuery();

                    if ((int)returnCode.Value < 0) { ShowAlert("System is currently processing this record. Try again.", true); return; }
                }

                SqlTransaction trans = conn.BeginTransaction();
                try
                {
                    // Full-Stack CompanyContext isolation applied dynamically
                    string versionQuery = "SELECT ISNULL(MAX(Version), 0) + 1 FROM tbl_Quotaion_details WHERE Quotation_no = @Quotation_no AND CompanyID=@CompanyID";
                    using (SqlCommand vCmd = new SqlCommand(versionQuery, conn, trans))
                    {
                        vCmd.Parameters.AddWithValue("@Quotation_no", qno);
                        vCmd.Parameters.AddWithValue("@CompanyID", companyId);
                        int newVersion = Convert.ToInt32(vCmd.ExecuteScalar());

                        string softDeleteQuery = @"UPDATE tbl_Quotaion_details SET IsDeleted = 1, IsLatest = 0, DeletedById = @DeletedById, DeletedOn = GETDATE() WHERE Quotation_no = @Quotation_no AND CompanyID = @CompanyID AND IsDeleted = 0 AND IsLatest = 1";
                        using (SqlCommand sCmd = new SqlCommand(softDeleteQuery, conn, trans))
                        {
                            sCmd.Parameters.AddWithValue("@Quotation_no", qno);
                            sCmd.Parameters.AddWithValue("@CompanyID", companyId);
                            sCmd.Parameters.AddWithValue("@DeletedById", userId);
                            sCmd.ExecuteNonQuery();
                        }

                        int h = 0;
                        DataTable dtCart = ViewState["PhaseProductData"] as DataTable;

                        if (dtCart != null)
                        {
                            foreach (DataRow row in dtCart.Rows)
                            {
                                h++;
                                decimal Quantity = ParseDecimal(row["Quantity"].ToString());
                                decimal Sail_Rate = ParseDecimal(row["Sail_Rate"].ToString());
                                decimal Tax_Rate = ParseDecimal(row["Tax_Rate"].ToString());
                                decimal Discount_Rate = ParseDecimal(row["Discount_Rate"].ToString());

                                decimal discounted_rate = Sail_Rate - (Sail_Rate * Discount_Rate / 100);
                                decimal taxMultiplier = (Tax_Rate + 100) / 100;
                                decimal Total_sail_rate = taxMultiplier * discounted_rate;
                                decimal Total_sail_rate1 = Total_sail_rate * Quantity;
                                decimal Total_sail_rate2 = discounted_rate * Quantity;
                                decimal Service_tax = (Tax_Rate * Quantity * discounted_rate) / 100;

                                new_sub_total += Total_sail_rate2;
                                new_total_Service += Service_tax;
                                new_Gross_amount += Total_sail_rate1;

                                using (SqlCommand cmd = new SqlCommand(@"INSERT INTO tbl_Quotaion_details 
                        (Sl_no, Quotation_no, Product_id, Product_Code, Product_name, Quantity, sail_rate, Service_tax_rate, discount_rate, new_sailrate, 
                         Total_sail_rate, Total_sail_rate1, Total_sail_rate2, specification, Misc, InvStatus, Type, Unit, ProductOrServiceCat, 
                         ItemRemarks, ItemNo, MaterialNo, PackSize, DeliveryDate, Department, AddedById, AddedOn, Version, IsDeleted, IsLatest, CompanyID)
                        VALUES 
                        (@Sl_no, @Quotation_no, @Product_id, @Product_Code, @Product_name, @Quantity, @sail_rate, @Service_tax_rate, @discount_rate, @new_sailrate, 
                         @Total_sail_rate, @Total_sail_rate1, @Total_sail_rate2, @specification, @Misc, 'No', @Type, @Unit, @ProductOrServiceCat, 
                         @ItemRemarks, @ItemNo, @MaterialNo, @PackSize, @DeliveryDate, @Department, @AddedById, GETDATE(), @Version, 0, 1, @CompanyID)", conn, trans))
                                {
                                    cmd.Parameters.AddWithValue("@Sl_no", h);
                                    cmd.Parameters.AddWithValue("@Quotation_no", qno);
                                    cmd.Parameters.AddWithValue("@Product_id", row["Product_code"].ToString());
                                    cmd.Parameters.AddWithValue("@Product_Code", row["ProductId"].ToString());
                                    cmd.Parameters.AddWithValue("@Product_name", row["ProductName"].ToString());
                                    cmd.Parameters.AddWithValue("@Quantity", Quantity);
                                    cmd.Parameters.AddWithValue("@sail_rate", Sail_Rate);
                                    cmd.Parameters.Add("@Service_tax_rate", SqlDbType.Int).Value = Convert.ToInt32(Tax_Rate);
                                    cmd.Parameters.AddWithValue("@discount_rate", Discount_Rate);
                                    cmd.Parameters.AddWithValue("@new_sailrate", discounted_rate);
                                    cmd.Parameters.AddWithValue("@Total_sail_rate", Total_sail_rate);
                                    cmd.Parameters.AddWithValue("@Total_sail_rate1", Total_sail_rate1);
                                    cmd.Parameters.AddWithValue("@Total_sail_rate2", Total_sail_rate2);
                                    cmd.Parameters.AddWithValue("@specification", row["Brand"].ToString());
                                    cmd.Parameters.AddWithValue("@Misc", row["Specification"].ToString());
                                    cmd.Parameters.AddWithValue("@Type", row["Type"].ToString());
                                    cmd.Parameters.AddWithValue("@Unit", row["Unit"].ToString());
                                    cmd.Parameters.AddWithValue("@ProductOrServiceCat", row["ProductOrServiceCat"].ToString());
                                    cmd.Parameters.AddWithValue("@ItemRemarks", row["ItemRemarks"].ToString());
                                    cmd.Parameters.AddWithValue("@ItemNo", row["ItemNo"].ToString());
                                    cmd.Parameters.AddWithValue("@MaterialNo", row["MaterialNo"].ToString());
                                    cmd.Parameters.AddWithValue("@PackSize", row["PackSize"].ToString());
                                    cmd.Parameters.AddWithValue("@DeliveryDate", rbQt.Checked ? "" : row["DeliveryDate"]?.ToString() ?? "");
                                    cmd.Parameters.AddWithValue("@Department", rbQt.Checked ? "" : row["Department"]?.ToString() ?? "");
                                    cmd.Parameters.AddWithValue("@AddedById", userId);
                                    cmd.Parameters.AddWithValue("@Version", newVersion);
                                    cmd.Parameters.AddWithValue("@CompanyID", companyId);
                                    cmd.ExecuteNonQuery();
                                }
                            }
                        }

                        decimal tcsAmount = ParseDecimal(txt_tcs_amnt.Text);
                        decimal tcsPercent = ParseDecimal(txt_tcs_percent.Text);
                        decimal deliveryAmount = ParseDecimal(txt_delivery_amnt.Text);
                        decimal freightPercent = ParseDecimal(txt_freight_percent.Text);
                        if (freightPercent > 0)
                            deliveryAmount = Math.Round(new_sub_total * freightPercent / 100m, 2);
                        decimal otherAmount = ParseDecimal(txt_othr_amnt.Text);
                        decimal finalNet = Math.Round(new_Gross_amount + tcsAmount + deliveryAmount + otherAmount, 2);

                        string updateHeader = @"UPDATE tbl_Quotation SET 
                Gross = @Gross, Service_tax = @STax, Net_amount = @Net, service_tax1 = @STax1, sub_total = @SubT,
                ValidityDays = @VDays, DeliveryTenure = @DTenure, PackingCharges = @PCharge, 
                cgstOrsgst = @CGST, igst = @IGST, PlaceofSupply = @POS, 
                ReferenceData = @RefD, ReferenceName = @RefN, ReferenceId = @RefI, ReferenceDate = @RefDt,
                Remarks = @Remarks, DetailedView = @DView, DiscountView = @DiscView, 
                RecordType = @RType, DO_Number = @DONum, PO_Number = @PONum, PO_Date = @PODt, 
                Validity_StartDate = @VStart, Validity_EndDate = @VEnd,
                TCS_Amount = @TCSA, TCS_Percent = @TCSP, Freight_Amount = @FrA, Freight_VAT_Percent = @FrP, 
                OtherCharge_Name = @OthName, OtherCharge_Amount = @OthAmnt, SalesPersonId = @SalesPersonId,
                ModifiedById = @ModBy, ModifiedOn = GETDATE() 
                WHERE Quotation_no = @QNo AND CompanyID = @CompanyID";

                        using (SqlCommand hCmd = new SqlCommand(updateHeader, conn, trans))
                        {
                            hCmd.Parameters.AddWithValue("@Gross", Math.Round(new_Gross_amount, 2));
                            hCmd.Parameters.AddWithValue("@STax", Math.Round(new_total_Service, 2));
                            hCmd.Parameters.AddWithValue("@Net", finalNet);
                            hCmd.Parameters.AddWithValue("@STax1", Math.Round(new_total_Service, 2));
                            hCmd.Parameters.AddWithValue("@SubT", new_sub_total);
                            hCmd.Parameters.AddWithValue("@VDays", txt_valdays.Text);
                            hCmd.Parameters.AddWithValue("@DTenure", DDL_DeliveryTerms.SelectedValue == "4" ? txt_deltrms.Text : SelectedItemText(DDL_DeliveryTerms));
                            hCmd.Parameters.AddWithValue("@PCharge", DDL_pkgfrwd.SelectedValue == "3" ? txt_pkgfrwd.Text : SelectedItemText(DDL_pkgfrwd));
                            hCmd.Parameters.AddWithValue("@CGST", RadioButtonGst.SelectedValue == "1" ? "YES" : "");
                            hCmd.Parameters.AddWithValue("@IGST", RadioButtonGst.SelectedValue == "0" ? "YES" : "");
                            hCmd.Parameters.AddWithValue("@POS", SelectedItemText(ddlPlaceOfSupply));
                            hCmd.Parameters.AddWithValue("@RefD", rbYes.Checked ? "Yes" : "No");
                            hCmd.Parameters.AddWithValue("@RefN", rbYes.Checked ? txt_clientrefname.Text : "N/A");
                            hCmd.Parameters.AddWithValue("@RefI", rbYes.Checked ? txt_clientrefid.Text : "N/A");
                            hCmd.Parameters.AddWithValue("@RefDt", rbYes.Checked ? GetSafeDateNew(txt_clientrefdate.Text) : (object)"1900-01-01");
                            hCmd.Parameters.AddWithValue("@Remarks", txt_remarks.Text);
                            hCmd.Parameters.AddWithValue("@DView", SelectedItemText(DDL_ItemViewType));
                            hCmd.Parameters.AddWithValue("@DiscView", SelectedItemText(DDL_DiscountView));
                            hCmd.Parameters.AddWithValue("@RType", rbPo.Checked ? "Purchase Order" : "Quotation");
                            hCmd.Parameters.AddWithValue("@DONum", rbPo.Checked ? txb_donumber.Text : "N/A");
                            hCmd.Parameters.AddWithValue("@PONum", rbPo.Checked ? txb_ponumber.Text : "N/A");
                            hCmd.Parameters.AddWithValue("@PODt", rbPo.Checked ? GetSafeDateNew(txb_podate.Text) : (object)"1900-01-01");
                            hCmd.Parameters.AddWithValue("@VStart", rbPo.Checked ? GetSafeDateNew(txb_strtdt.Text) : (object)"1900-01-01");
                            hCmd.Parameters.AddWithValue("@VEnd", rbPo.Checked ? GetSafeDateNew(txb_enddt.Text) : (object)"1900-01-01");
                            hCmd.Parameters.AddWithValue("@TCSA", tcsAmount);
                            hCmd.Parameters.AddWithValue("@TCSP", tcsPercent);
                            hCmd.Parameters.AddWithValue("@FrA", deliveryAmount);
                            hCmd.Parameters.AddWithValue("@FrP", freightPercent);
                            hCmd.Parameters.AddWithValue("@OthName", TextBox1.Text.Trim());
                            hCmd.Parameters.AddWithValue("@OthAmnt", otherAmount);
                            hCmd.Parameters.AddWithValue("@SalesPersonId", SelectedSalesPersonValue());
                            hCmd.Parameters.AddWithValue("@ModBy", userId);
                            hCmd.Parameters.AddWithValue("@QNo", qno);
                            hCmd.Parameters.AddWithValue("@CompanyID", companyId);
                            hCmd.ExecuteNonQuery();
                        }

                        insertPaymentPhaseNew(qno, conn, trans);
                        insertprimaryServiceNew(qno, conn, trans);

                        // --- PROACTIVE NOTIFICATION LOGGING ---
                        InsertSystemNotification(trans, conn,
                            "Document Updated",
                            $"Document {qno} (Version {newVersion}) was successfully modified.",
                            "SALES", "INFO");

                        trans.Commit();
                        updatedueamountdetails(Convert.ToDouble(finalNet));

                        ShowAlert("Data Updated Successfully! Version: " + newVersion, false);
                        btnSabe.Visible = btnNew.Visible = false;
                    }
                }
                catch (Exception ex)
                {
                    try { trans?.Rollback(); } catch { }
                    // Ponytail #3: Never expose raw exception details to client
                    Debug.WriteLine("Edit_quatation_v2.DataUpdaterMethod: " + ex);
                    if (ex.StackTrace != null)
                        Debug.WriteLine("Edit_quatation_v2.DataUpdaterMethod stack: " + ex.StackTrace);
                    ShowAlert(DescribeSaveFailure(ex), true);
                }
            }
        }

        // --- CORE VERSIONING LOGIC: Archive Old Header, Create Brand New Revision ---
        private void MagicianNew()
        {
            SaveCartToViewState();
            string saveBlock;
            if (!TryValidateDocumentForSave(out saveBlock))
            {
                ShowAlert(saveBlock, true);
                return;
            }

            Bindquotationno();
            string oldRecordID = lbl_recordno.Text.Trim();
            string newRecordID = lblqno.Text;
            int slNo = idreturn() + 1;
            string userId = HttpContext.Current.Session["USERID"]?.ToString() ?? "FLM03";
            int companyId = CompanyContext.CurrentCompanyID;

            decimal new_sub_total = 0, new_total_Service = 0, new_Gross_amount = 0;
            string cnnString = ConfigurationManager.ConnectionStrings["DbConn"].ToString();

            using (SqlConnection conn = new SqlConnection(cnnString))
            {
                conn.Open();
                using (SqlCommand lockCmd = new SqlCommand("sp_getapplock", conn))
                {
                    lockCmd.CommandType = CommandType.StoredProcedure;
                    lockCmd.Parameters.AddWithValue("@Resource", "Lock_Quotation_" + newRecordID);
                    lockCmd.Parameters.AddWithValue("@LockMode", "Exclusive");
                    lockCmd.Parameters.AddWithValue("@LockOwner", "Session");
                    lockCmd.Parameters.AddWithValue("@DbPrincipal", "public");
                    SqlParameter returnCode = new SqlParameter("@return_value", SqlDbType.Int) { Direction = ParameterDirection.ReturnValue };
                    lockCmd.Parameters.Add(returnCode); lockCmd.ExecuteNonQuery();

                    if ((int)returnCode.Value < 0) { ShowAlert("System processing. Try again.", true); return; }
                }

                SqlTransaction trans = conn.BeginTransaction();
                try
                {
                    object salesPersonId = SelectedSalesPersonValue();

                    // Archive the OLD Header record securely
                    string archiveOld = "UPDATE tbl_Quotation SET IsLatest = 0 WHERE Quotation_no = @OldQuote AND CompanyID = @CompanyID";
                    using (SqlCommand cmd = new SqlCommand(archiveOld, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@OldQuote", oldRecordID);
                        cmd.Parameters.AddWithValue("@CompanyID", companyId);
                        cmd.ExecuteNonQuery();
                    }

                    int h = 0;
                    DataTable dtCart = ViewState["PhaseProductData"] as DataTable;

                    if (dtCart != null)
                    {
                        foreach (DataRow row in dtCart.Rows)
                        {
                            h++;
                            decimal Quantity = ParseDecimal(row["Quantity"].ToString());
                            decimal Sail_Rate = ParseDecimal(row["Sail_Rate"].ToString());
                            decimal Tax_Rate = ParseDecimal(row["Tax_Rate"].ToString());
                            decimal Discount_Rate = ParseDecimal(row["Discount_Rate"].ToString());

                            decimal discounted_rate = Sail_Rate - (Sail_Rate * Discount_Rate / 100);
                            decimal taxMultiplier = (Tax_Rate + 100) / 100;
                            decimal Total_sail_rate = taxMultiplier * discounted_rate;
                            decimal Total_sail_rate1 = Total_sail_rate * Quantity;
                            decimal Total_sail_rate2 = discounted_rate * Quantity;
                            decimal Service_tax = (Tax_Rate * Quantity * discounted_rate) / 100;

                            new_sub_total += Total_sail_rate2;
                            new_total_Service += Service_tax;
                            new_Gross_amount += Total_sail_rate1;

                            using (SqlCommand cmd = new SqlCommand(@"INSERT INTO tbl_Quotaion_details 
                    (Sl_no, Quotation_no, Product_id, Product_Code, Product_name, Quantity, sail_rate, Service_tax_rate, discount_rate, new_sailrate, 
                     Total_sail_rate, Total_sail_rate1, Total_sail_rate2, specification, Misc, InvStatus, Type, Unit, ProductOrServiceCat, 
                     ItemRemarks, ItemNo, MaterialNo, PackSize, DeliveryDate, Department, AddedById, AddedOn, Version, IsDeleted, IsLatest, CompanyID) 
                    VALUES 
                    (@Sl_no, @Quotation_no, @Product_id, @Product_Code, @Product_name, @Quantity, @sail_rate, @Service_tax_rate, @discount_rate, @new_sailrate, 
                     @Total_sail_rate, @Total_sail_rate1, @Total_sail_rate2, @specification, @Misc, 'No', @Type, @Unit, @ProductOrServiceCat, 
                     @ItemRemarks, @ItemNo, @MaterialNo, @PackSize, @DeliveryDate, @Department, @AddedById, GETDATE(), 1, 0, 1, @CompanyID)", conn, trans))
                            {
                                cmd.Parameters.AddWithValue("@Sl_no", h);
                                cmd.Parameters.AddWithValue("@Quotation_no", newRecordID);
                                cmd.Parameters.AddWithValue("@Product_id", row["Product_code"].ToString());
                                cmd.Parameters.AddWithValue("@Product_Code", row["ProductId"].ToString());
                                cmd.Parameters.AddWithValue("@Product_name", row["ProductName"].ToString());
                                cmd.Parameters.AddWithValue("@Quantity", Quantity);
                                cmd.Parameters.AddWithValue("@sail_rate", Sail_Rate);
                                cmd.Parameters.Add("@Service_tax_rate", SqlDbType.Int).Value = Convert.ToInt32(Tax_Rate);
                                cmd.Parameters.AddWithValue("@discount_rate", Discount_Rate);
                                cmd.Parameters.AddWithValue("@new_sailrate", discounted_rate);
                                cmd.Parameters.AddWithValue("@Total_sail_rate", Total_sail_rate);
                                cmd.Parameters.AddWithValue("@Total_sail_rate1", Total_sail_rate1);
                                cmd.Parameters.AddWithValue("@Total_sail_rate2", Total_sail_rate2);
                                cmd.Parameters.AddWithValue("@specification", row["Brand"].ToString());
                                cmd.Parameters.AddWithValue("@Misc", row["Specification"].ToString());
                                cmd.Parameters.AddWithValue("@Type", row["Type"].ToString());
                                cmd.Parameters.AddWithValue("@Unit", row["Unit"].ToString());
                                cmd.Parameters.AddWithValue("@ProductOrServiceCat", row["ProductOrServiceCat"].ToString());
                                cmd.Parameters.AddWithValue("@ItemRemarks", row["ItemRemarks"].ToString());
                                cmd.Parameters.AddWithValue("@ItemNo", row["ItemNo"].ToString());
                                cmd.Parameters.AddWithValue("@MaterialNo", row["MaterialNo"].ToString());
                                cmd.Parameters.AddWithValue("@PackSize", row["PackSize"].ToString());
                                cmd.Parameters.AddWithValue("@DeliveryDate", rbQt.Checked ? "" : row["DeliveryDate"]?.ToString() ?? "");
                                cmd.Parameters.AddWithValue("@Department", rbQt.Checked ? "" : row["Department"]?.ToString() ?? "");
                                cmd.Parameters.AddWithValue("@AddedById", userId);
                                cmd.Parameters.AddWithValue("@CompanyID", companyId);
                                cmd.ExecuteNonQuery();
                            }
                        }
                    }

                    decimal tcsAmount = ParseDecimal(txt_tcs_amnt.Text);
                    decimal tcsPercent = ParseDecimal(txt_tcs_percent.Text);
                    decimal deliveryAmount = ParseDecimal(txt_delivery_amnt.Text);
                    decimal freightPercent = ParseDecimal(txt_freight_percent.Text);
                    if (freightPercent > 0)
                        deliveryAmount = Math.Round(new_sub_total * freightPercent / 100m, 2);
                    decimal otherAmount = ParseDecimal(txt_othr_amnt.Text);
                    decimal finalNet = Math.Round(new_Gross_amount + tcsAmount + deliveryAmount + otherAmount, 2);

                    using (SqlCommand cmd = new SqlCommand(@"INSERT INTO tbl_Quotation 
                    (Quotation_no, Quotation_date, Client_Id, Gross, Service_tax, Net_amount, Status1, Status2, Sl_no, status3, service_tax1, sub_total, cgstOrsgst, igst, PlaceofSupply, PaymentStatus, ReferenceData, ReferenceName, ReferenceId, ReferenceDate, ValidityDays, DeliveryTenure, PackingCharges, Remarks, DetailedView, RecordType, DO_Number, PO_Number, PO_Date, Validity_StartDate, Validity_EndDate, AddedById, DiscountView, TCS_Amount, TCS_Percent, Freight_Amount, Freight_VAT_Percent, OtherCharge_Name, OtherCharge_Amount, IsLatest, Version, SalesPersonId, CompanyID)
                    VALUES (@QNo, @QDate, @CId, @Gross, @STax, @Net, 'No', 'No', @Sl, 'No', @STax1, @Sub, @CGST, @IGST, @POS, 'No', @RefD, @RefN, @RefI, @RefDt, @VDays, @DTenure, @PCharge, @Rem, @DView, @RType, @DO, @PO, @PODate, @VStart, @VEnd, @UserId, @DiscView, @TCSA, @TCSP, @FrA, @FrP, @OthN, @OthA, 1, 1, @SalesPersonId, @CompanyID)", conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@QNo", newRecordID);
                        cmd.Parameters.AddWithValue("@QDate", GetSafeDateNew(txtquotationDate.Text));
                        cmd.Parameters.AddWithValue("@CId", cmbClient.SelectedValue);
                        cmd.Parameters.AddWithValue("@Gross", Math.Round(new_Gross_amount, 2));
                        cmd.Parameters.AddWithValue("@STax", Math.Round(new_total_Service, 2));
                        cmd.Parameters.AddWithValue("@Net", finalNet);
                        cmd.Parameters.AddWithValue("@Sl", slNo);
                        cmd.Parameters.AddWithValue("@STax1", Math.Round(new_total_Service, 2));
                        cmd.Parameters.AddWithValue("@Sub", new_sub_total);
                        cmd.Parameters.AddWithValue("@CGST", RadioButtonGst.SelectedValue == "1" ? "YES" : "");
                        cmd.Parameters.AddWithValue("@IGST", RadioButtonGst.SelectedValue == "0" ? "YES" : "");
                        cmd.Parameters.AddWithValue("@POS", SelectedItemText(ddlPlaceOfSupply));
                        cmd.Parameters.AddWithValue("@RefD", rbYes.Checked ? "Yes" : "No");
                        cmd.Parameters.AddWithValue("@RefN", rbYes.Checked ? txt_clientrefname.Text : "N/A");
                        cmd.Parameters.AddWithValue("@RefI", rbYes.Checked ? txt_clientrefid.Text : "N/A");
                        cmd.Parameters.AddWithValue("@RefDt", rbYes.Checked ? GetSafeDateNew(txt_clientrefdate.Text) : (object)"1900-01-01");
                        cmd.Parameters.AddWithValue("@VDays", txt_valdays.Text);
                        cmd.Parameters.AddWithValue("@DTenure", DDL_DeliveryTerms.SelectedValue == "4" ? txt_deltrms.Text : SelectedItemText(DDL_DeliveryTerms));
                        cmd.Parameters.AddWithValue("@PCharge", DDL_pkgfrwd.SelectedValue == "3" ? txt_pkgfrwd.Text : SelectedItemText(DDL_pkgfrwd));
                        cmd.Parameters.AddWithValue("@Rem", txt_remarks.Text);
                        cmd.Parameters.AddWithValue("@DView", SelectedItemText(DDL_ItemViewType));
                        cmd.Parameters.AddWithValue("@RType", rbPo.Checked ? "Purchase Order" : "Quotation");
                        cmd.Parameters.AddWithValue("@DO", rbPo.Checked ? txb_donumber.Text : "N/A");
                        cmd.Parameters.AddWithValue("@PO", rbPo.Checked ? txb_ponumber.Text : "N/A");
                        cmd.Parameters.AddWithValue("@PODate", rbPo.Checked ? GetSafeDateNew(txb_podate.Text) : (object)"1900-01-01");
                        cmd.Parameters.AddWithValue("@VStart", rbPo.Checked ? GetSafeDateNew(txb_strtdt.Text) : (object)"1900-01-01");
                        cmd.Parameters.AddWithValue("@VEnd", rbPo.Checked ? GetSafeDateNew(txb_enddt.Text) : (object)"1900-01-01");
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        cmd.Parameters.AddWithValue("@DiscView", SelectedItemText(DDL_DiscountView));
                        cmd.Parameters.AddWithValue("@TCSA", tcsAmount);
                        cmd.Parameters.AddWithValue("@TCSP", tcsPercent);
                        cmd.Parameters.AddWithValue("@FrA", deliveryAmount);
                        cmd.Parameters.AddWithValue("@FrP", freightPercent);
                        cmd.Parameters.AddWithValue("@OthN", TextBox1.Text.Trim());
                        cmd.Parameters.AddWithValue("@OthA", otherAmount);
                        cmd.Parameters.AddWithValue("@SalesPersonId", salesPersonId);
                        cmd.Parameters.AddWithValue("@CompanyID", companyId);
                        cmd.ExecuteNonQuery();
                    }

                    insertPaymentPhaseNew(newRecordID, conn, trans);
                    insertprimaryServiceNew(newRecordID, conn, trans);

                    // --- PROACTIVE NOTIFICATION LOGGING ---
                    InsertSystemNotification(trans, conn,
                        "New Document Version Generated",
                        $"Revision {newRecordID} generated from {oldRecordID}.",
                        "SALES", "SUCCESS");

                    trans.Commit();
                    lbl_recordno.Text = newRecordID;
                    ShowAlert("New Record Created Successfully: " + newRecordID, false);
                    btnSabe.Visible = btnNew.Visible = false;
                }
                catch (Exception ex)
                {
                    try { trans?.Rollback(); } catch { }
                    // Ponytail #3: Never expose raw exception details to client
                    Debug.WriteLine("Edit_quatation_v2.MagicianNew: " + ex);
                    if (ex.StackTrace != null)
                        Debug.WriteLine("Edit_quatation_v2.MagicianNew stack: " + ex.StackTrace);
                    ShowAlert(DescribeSaveFailure(ex), true);
                }
            }
        }

        // ================= SUPPORT METHODS & NOTIFICATION =================

        private decimal ParseDecimal(string text)
        {
            decimal val;
            if (decimal.TryParse(text, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out val)) return val;
            return 0m;
        }

        /// <summary>
        /// Display name for completeness messages. Derived for UX only; not a new mandatory field.
        /// </summary>
        private static string GetProductDisplayName(string productName, string productCode)
        {
            if (!string.IsNullOrWhiteSpace(productName)) return productName.Trim();
            if (!string.IsNullOrWhiteSpace(productCode)) return productCode.Trim();
            return "Selected product";
        }

        /// <summary>
        /// Cart completeness: Quantity &gt; 0, Base Rate &gt; 0 (A.5), Unit required, Tax numeric (0 allowed).
        /// </summary>
        private bool TryValidateCartCompleteness(DataTable cart, out string errorMessage)
        {
            errorMessage = null;
            if (cart == null || cart.Rows.Count == 0)
            {
                errorMessage = "Cart is empty! Add products to proceed.";
                return false;
            }

            var errors = new List<string>();
            for (int i = 0; i < cart.Rows.Count; i++)
            {
                DataRow row = cart.Rows[i];
                string displayName = GetProductDisplayName(
                    row["ProductName"]?.ToString(),
                    row.Table.Columns.Contains("Product_code") ? row["Product_code"]?.ToString() : null);

                if (ParseDecimal(row["Quantity"]?.ToString()) <= 0m)
                    errors.Add(displayName + ": Quantity must be greater than 0.");
                if (ParseDecimal(row["Sail_Rate"]?.ToString()) <= 0m)
                    errors.Add(displayName + ": Base Rate must be greater than 0.");
                if (IsMissingUnit(row.Table.Columns.Contains("Unit") ? row["Unit"]?.ToString() : null))
                    errors.Add(displayName + ": Unit (UOM) is required.");
                if (IsInvalidTaxRate(row.Table.Columns.Contains("Tax_Rate") ? row["Tax_Rate"]?.ToString() : null))
                    errors.Add(displayName + ": GST / Tax % must be a whole number from 0 to 100.");
            }

            if (errors.Count == 0) return true;
            errorMessage = string.Join(" ", errors.ToArray());
            return false;
        }

        private static bool IsMissingUnit(string unit)
        {
            return string.IsNullOrWhiteSpace(unit);
        }

        /// <summary>Missing/non-numeric Tax is invalid; Tax = 0 is allowed.</summary>
        private bool IsInvalidTaxRate(string taxText)
        {
            if (string.IsNullOrWhiteSpace(taxText)) return true;
            decimal tax;
            if (!decimal.TryParse(
                taxText.Trim(),
                System.Globalization.NumberStyles.AllowDecimalPoint,
                System.Globalization.CultureInfo.InvariantCulture,
                out tax))
                return true;
            // tbl_Quotaion_details.Service_tax_rate is int. A fractional percent becomes the generic save error.
            if (tax < 0m || tax > 100m) return true;
            return tax != decimal.Truncate(tax);
        }

        private static string SelectedItemText(ListControl list)
        {
            if (list == null || list.SelectedItem == null) return "";
            return list.SelectedItem.Text ?? "";
        }

        private static string DescribeSaveFailure(Exception ex)
        {
            SqlException sql = ex as SqlException;
            if (sql == null) sql = ex.InnerException as SqlException;
            if (sql != null)
            {
                switch (sql.Number)
                {
                    case 8152:
                    case 2628:
                        return "A cart or terms value is longer than the database allows. Shorten specification, brand, remarks, or item fields and save again.";
                    case 8114:
                    case 8115:
                    case 245:
                        return "A rate, tax, freight, or percent value could not be stored. Use plain numbers and save again.";
                    case 515:
                        return "A required field is missing. Check the client, particulars view, and cart lines, then save again.";
                    case 2627:
                    case 2601:
                        return "This quotation number was just used. Save again to take the next number.";
                }
            }
            return "An unexpected error occurred while saving the document. Please try again.";
        }

        private bool TryValidateDocumentForSave(out string errorMessage)
        {
            DataTable cart = ViewState["PhaseProductData"] as DataTable;
            if (!TryValidateCartCompleteness(cart, out errorMessage)) return false;
            if (!TryValidateCartStorage(cart, out errorMessage)) return false;
            return TryValidateCommercialTerms(out errorMessage);
        }

        private bool TryValidateCartStorage(DataTable cart, out string errorMessage)
        {
            errorMessage = null;
            var errors = new System.Collections.Generic.List<string>();
            for (int i = 0; i < cart.Rows.Count; i++)
            {
                DataRow row = cart.Rows[i];
                string displayName = GetProductDisplayName(
                    row["ProductName"]?.ToString(),
                    row.Table.Columns.Contains("Product_code") ? row["Product_code"]?.ToString() : null);
                if ((row["Brand"]?.ToString() ?? "").Length > 250)
                    errors.Add(displayName + ": Brand is longer than 250 characters.");
                if ((row["Specification"]?.ToString() ?? "").Length > 200)
                    errors.Add(displayName + ": Specification is longer than 200 characters.");
                if ((row["ItemRemarks"]?.ToString() ?? "").Length > 300)
                    errors.Add(displayName + ": Item remarks are longer than 300 characters.");
                if ((row["ItemNo"]?.ToString() ?? "").Length > 100)
                    errors.Add(displayName + ": Item number is longer than 100 characters.");
                if ((row["MaterialNo"]?.ToString() ?? "").Length > 100)
                    errors.Add(displayName + ": Material number is longer than 100 characters.");
                if ((row["PackSize"]?.ToString() ?? "").Length > 100)
                    errors.Add(displayName + ": Pack size is longer than 100 characters.");
                string productId = row.Table.Columns.Contains("ProductId") ? (row["ProductId"]?.ToString() ?? "") : "";
                if (productId.Length > 100)
                    errors.Add(displayName + ": Product ID is longer than 100 characters.");
            }
            if (errors.Count == 0) return true;
            errorMessage = string.Join(" ", errors.ToArray());
            return false;
        }

        private bool TryValidateCommercialTerms(out string errorMessage)
        {
            errorMessage = null;
            if (DDL_ItemViewType.SelectedItem == null || DDL_ItemViewType.SelectedValue == "0")
            {
                errorMessage = "Please select a Particulars View type.";
                return false;
            }
            if (DDL_DiscountView.SelectedItem == null)
            {
                errorMessage = "Please select Discount Visibility.";
                return false;
            }
            string tenure = DDL_DeliveryTerms.SelectedValue == "4"
                ? (txt_deltrms.Text ?? "").Trim()
                : SelectedItemText(DDL_DeliveryTerms);
            if (tenure.Length > 50)
            {
                errorMessage = "Delivery tenure is longer than 50 characters.";
                return false;
            }
            string packing = DDL_pkgfrwd.SelectedValue == "3"
                ? (txt_pkgfrwd.Text ?? "").Trim()
                : SelectedItemText(DDL_pkgfrwd);
            if (packing.Length > 50)
            {
                errorMessage = "Package forwarding is longer than 50 characters.";
                return false;
            }
            if ((txt_remarks.Text ?? "").Length > 500)
            {
                errorMessage = "Remarks are longer than 500 characters.";
                return false;
            }
            if ((TextBox1.Text ?? "").Trim().Length > 100)
            {
                errorMessage = "Other charge name is longer than 100 characters.";
                return false;
            }
            if (SelectedItemText(DDL_ItemViewType).Trim().Length > 50 || SelectedItemText(DDL_DiscountView).Trim().Length > 50)
            {
                errorMessage = "Particulars view or discount visibility is longer than 50 characters.";
                return false;
            }
            return true;
        }

        private static void EnsureMasterBaselineColumns(DataTable dt)
        {
            if (dt == null) return;
            if (!dt.Columns.Contains("Master_Sail_Rate")) dt.Columns.Add("Master_Sail_Rate", typeof(string));
            if (!dt.Columns.Contains("Master_Tax_Rate")) dt.Columns.Add("Master_Tax_Rate", typeof(string));
            if (!dt.Columns.Contains("Master_Unit")) dt.Columns.Add("Master_Unit", typeof(string));
        }

        /// <summary>
        /// Load conflict-safe baselines from current Product Master (Edit load path).
        /// Falls back to document line values when master row is missing.
        /// </summary>
        private void HydrateMasterBaselinesFromProductMaster(DataTable dt)
        {
            if (dt == null) return;
            EnsureMasterBaselineColumns(dt);
            int companyId = CompanyContext.CurrentCompanyID;
            string connStr = ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString;
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                for (int i = 0; i < dt.Rows.Count; i++)
                {
                    DataRow row = dt.Rows[i];
                    string productIdCol = row.Table.Columns.Contains("ProductId") ? "ProductId"
                        : (row.Table.Columns.Contains("ProductID") ? "ProductID" : null);
                    string productId = productIdCol != null ? (row[productIdCol]?.ToString()?.Trim() ?? "") : "";
                    string docSail = row.Table.Columns.Contains("Sail_Rate") ? (row["Sail_Rate"]?.ToString() ?? "") : "";
                    string docTax = row.Table.Columns.Contains("Tax_Rate") ? (row["Tax_Rate"]?.ToString() ?? "") : "";
                    string docUnit = row.Table.Columns.Contains("Unit") ? (row["Unit"]?.ToString() ?? "") : "";

                    if (string.IsNullOrWhiteSpace(productId))
                    {
                        row["Master_Sail_Rate"] = docSail;
                        row["Master_Tax_Rate"] = docTax;
                        row["Master_Unit"] = docUnit;
                        continue;
                    }

                    using (SqlCommand cmd = new SqlCommand(
                        @"SELECT Sail_Rate, Tax_Rate, Unit FROM tbl_NewProduct
WHERE ProductID = @ProductID AND CompanyID = @CompanyID", conn))
                    {
                        cmd.Parameters.Add("@ProductID", SqlDbType.VarChar, 100).Value = productId;
                        cmd.Parameters.Add("@CompanyID", SqlDbType.Int).Value = companyId;
                        using (SqlDataReader rdr = cmd.ExecuteReader())
                        {
                            if (rdr.Read())
                            {
                                row["Master_Sail_Rate"] = rdr["Sail_Rate"] == DBNull.Value ? "" : rdr["Sail_Rate"].ToString();
                                row["Master_Tax_Rate"] = rdr["Tax_Rate"] == DBNull.Value ? "" : rdr["Tax_Rate"].ToString();
                                row["Master_Unit"] = rdr["Unit"] == DBNull.Value ? "" : rdr["Unit"].ToString();
                            }
                            else
                            {
                                row["Master_Sail_Rate"] = docSail;
                                row["Master_Tax_Rate"] = docTax;
                                row["Master_Unit"] = docUnit;
                            }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Conflict-safe Product Master sync for lines whose Rate/Tax/Unit differ from baseline.
        /// UPDATE is parameterized and scoped by ProductID + CompanyID + original values.
        /// </summary>
        private bool TrySyncCartLinesToProductMaster(DataTable cart, out string message)
        {
            message = null;
            if (cart == null || cart.Rows.Count == 0)
            {
                message = "No cart lines to sync.";
                return false;
            }

            EnsureMasterBaselineColumns(cart);
            int companyId = CompanyContext.CurrentCompanyID;
            string userId = HttpContext.Current.Session["USERID"] != null
                ? HttpContext.Current.Session["USERID"].ToString()
                : "";

            int updated = 0, skipped = 0, conflicts = 0, missing = 0;
            var conflictNames = new List<string>();

            string connStr = ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString;
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                for (int i = 0; i < cart.Rows.Count; i++)
                {
                    DataRow row = cart.Rows[i];
                    string productIdCol = row.Table.Columns.Contains("ProductId") ? "ProductId"
                        : (row.Table.Columns.Contains("ProductID") ? "ProductID" : null);
                    string productId = productIdCol != null ? (row[productIdCol]?.ToString()?.Trim() ?? "") : "";
                    string displayName = GetProductDisplayName(
                        row["ProductName"]?.ToString(),
                        row.Table.Columns.Contains("Product_code") ? row["Product_code"]?.ToString() : null);

                    string sail = (row["Sail_Rate"]?.ToString() ?? "").Trim();
                    string tax = (row["Tax_Rate"]?.ToString() ?? "").Trim();
                    string unit = (row["Unit"]?.ToString() ?? "").Trim();
                    string origSail = (row["Master_Sail_Rate"]?.ToString() ?? "").Trim();
                    string origTax = (row["Master_Tax_Rate"]?.ToString() ?? "").Trim();
                    string origUnit = (row["Master_Unit"]?.ToString() ?? "").Trim();

                    if (string.IsNullOrWhiteSpace(productId))
                    {
                        missing++;
                        continue;
                    }

                    if (sail == origSail && tax == origTax && unit == origUnit)
                    {
                        skipped++;
                        continue;
                    }

                    // Schema (flamex_uat dbo.tbl_NewProduct): Sail_Rate/Tax_Rate = varchar(MAX),
                    // Unit/ProductID = nvarchar, ModifiedByUserId = varchar(50), CompanyID = int.
                    // Do not bind Decimal or ISNULL(..., numeric) — that forces varchar→numeric conversion.
                    const string sql = @"
UPDATE tbl_NewProduct
SET Sail_Rate = @Sail_Rate,
    Tax_Rate = @Tax_Rate,
    Unit = @Unit,
    ModifiedByUserId = @ModifiedByUserId,
    ModifiedOn = GETDATE()
WHERE ProductID = @ProductID
  AND CompanyID = @CompanyID
  AND ISNULL(Sail_Rate, '') = @OrigSail
  AND ISNULL(Tax_Rate, '') = @OrigTax
  AND ISNULL(Unit, '') = @OrigUnit";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.Add("@Sail_Rate", SqlDbType.VarChar, -1).Value = sail;
                        cmd.Parameters.Add("@Tax_Rate", SqlDbType.VarChar, -1).Value = tax;
                        cmd.Parameters.Add("@Unit", SqlDbType.NVarChar, -1).Value = unit;
                        cmd.Parameters.Add("@ModifiedByUserId", SqlDbType.VarChar, 50).Value =
                            string.IsNullOrEmpty(userId) ? (object)DBNull.Value : userId;
                        cmd.Parameters.Add("@ProductID", SqlDbType.NVarChar, 250).Value = productId;
                        cmd.Parameters.Add("@CompanyID", SqlDbType.Int).Value = companyId;
                        cmd.Parameters.Add("@OrigSail", SqlDbType.VarChar, -1).Value = origSail;
                        cmd.Parameters.Add("@OrigTax", SqlDbType.VarChar, -1).Value = origTax;
                        cmd.Parameters.Add("@OrigUnit", SqlDbType.NVarChar, -1).Value = origUnit;

                        int affected = cmd.ExecuteNonQuery();
                        if (affected > 0)
                        {
                            updated++;
                            row["Master_Sail_Rate"] = sail;
                            row["Master_Tax_Rate"] = tax;
                            row["Master_Unit"] = unit;
                        }
                        else
                        {
                            conflicts++;
                            conflictNames.Add(displayName);
                        }
                    }
                }
            }

            ViewState["PhaseProductData"] = cart;

            var parts = new List<string>();
            parts.Add("Product Master sync: " + updated + " updated, " + skipped + " unchanged, " + conflicts + " conflict(s), " + missing + " missing ProductID.");
            if (conflictNames.Count > 0)
                parts.Add("Conflicts (master changed since load or product not found): " + string.Join(", ", conflictNames.ToArray()) + ".");

            message = string.Join(" ", parts.ToArray());
            return true;
        }

        private string GetSafeDateNew(string dateText)
        {
            DateTime dt;

            if (DateTime.TryParseExact(
                    dateText,
                    "dd-MMM-yyyy",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None,
                    out dt))
            {
                return dt.ToString("dd-MMM-yyyy", System.Globalization.CultureInfo.InvariantCulture);
            }

            if (DateTime.TryParse(dateText, out dt))
            {
                return dt.ToString("dd-MMM-yyyy", System.Globalization.CultureInfo.InvariantCulture);
            }

            return "01-Jan-1900";
        }

        private object GetSafeDate(string dateText)
        {
            DateTime dt;
            if (DateTime.TryParseExact(dateText, "dd-MMM-yyyy", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out dt)) return dt;
            if (DateTime.TryParse(dateText, out dt)) return dt;
            return "1900-01-01";
        }

        private string FormatDate(string input)
        {
            DateTime dt;
            if (DateTime.TryParseExact(input, "dd-MMM-yyyy", null, System.Globalization.DateTimeStyles.None, out dt)) return dt.ToString("dd-MMM-yyyy");
            if (DateTime.TryParse(input, out dt)) return dt.ToString("dd-MMM-yyyy");
            return "";
        }

        private void Bindquotationno()
        {
            string currentNo = lbl_recordno.Text.Trim();
            string newQuotationNo = "";
            char lastChar = currentNo[currentNo.Length - 1];

            if (!char.IsDigit(lastChar))
            {
                char nextLetter = (char)(lastChar + 1);
                newQuotationNo = currentNo.Substring(0, currentNo.Length - 1) + nextLetter;
            }
            else
            {
                newQuotationNo = currentNo + "A";
            }

            while (QuotationNoExists(newQuotationNo))
            {
                lastChar = newQuotationNo[newQuotationNo.Length - 1];
                newQuotationNo = newQuotationNo.Substring(0, newQuotationNo.Length - 1) + (char)(lastChar + 1);
            }

            lblqno.Text = newQuotationNo;
        }

        private bool QuotationNoExists(string quotationNo)
        {
            using (SqlConnection con = new SqlConnection(ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString))
            using (SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM tbl_Quotation WHERE Quotation_no = @QuotationNo AND CompanyID = @CompanyID", con))
            {
                cmd.Parameters.AddWithValue("@QuotationNo", quotationNo);
                cmd.Parameters.AddWithValue("@CompanyID", CompanyContext.CurrentCompanyID);
                con.Open();
                return (int)cmd.ExecuteScalar() > 0;
            }
        }

        private int idreturn()
        {
            int b = 0; DbCL.Sqlconnection(); DbCL.ConnectDb();
            string d = txtquotationDate.Text, m = d.Substring(3, 3), y = d.Substring(7, 4), d4, d5, d6;
            if (m == "Jan" || m == "Feb" || m == "Mar") { d4 = (Convert.ToInt32(y) - 1).ToString(); d5 = "31-Mar-" + d4; d6 = "31-Mar-" + y; }
            else { d4 = (Convert.ToInt32(y) + 1).ToString(); d5 = "31-Mar-" + y; d6 = "31-Mar-" + d4; }
            using (SqlCommand cmd = new SqlCommand("select Sl_no from tbl_Quotation where ID=(select max(ID) from tbl_Quotation where cast(Quotation_date as datetime) between '" + d5 + "' and '" + d6 + "' AND CompanyID = " + CompanyContext.CurrentCompanyID + ")", DbCL.Conn))
            using (SqlDataReader re = cmd.ExecuteReader()) { if (re.Read() && re["Sl_no"] != DBNull.Value) b = Convert.ToInt32(re["Sl_no"]); }
            DbCL.Conn.Close(); return b;
        }

        protected void listPhaseType_TextChanged(object sender, EventArgs e)
        {
            for (int i = 0; i < listPhaseType.Items.Count; i++)
            {
                if (listPhaseType.Items[i].Selected)
                {
                    string pt = listPhaseType.Items[i].Text;
                    if (ViewState["phaseAmountData"] != null)
                    {
                        dtPhasefees = (DataTable)ViewState["phaseAmountData"];
                        bool s = false; foreach (DataRow r in dtPhasefees.Rows) { if (r["PaymentPhase"].ToString() == pt) s = true; }
                        if (!s) { DataRow dr = dtPhasefees.NewRow(); dr[0] = pt; dr[1] = ""; dr[2] = (pt == "Full & Final Instalment" || pt == "Payment After Delivery" || pt == "100% Against PI") ? "100" : ""; dtPhasefees.Rows.Add(dr); }
                    }
                    else
                    {
                        dtPhasefees.Columns.Add("PaymentPhase"); dtPhasefees.Columns.Add("PhaseDesc"); dtPhasefees.Columns.Add("AmountPer");
                        DataRow dr = dtPhasefees.NewRow(); dr[0] = pt; dr[1] = ""; dr[2] = (pt == "Full & Final Instalment" || pt == "Payment After Delivery" || pt == "100% Against PI") ? "100" : ""; dtPhasefees.Rows.Add(dr);
                    }
                }
            }
            GridView3.DataSource = dtPhasefees; GridView3.DataBind(); ViewState["phaseAmountData"] = dtPhasefees;
        }

        protected void AmountPer_TextChanged(object sender, EventArgs e)
        {
            double t = 0;
            foreach (GridViewRow r in GridView3.Rows)
            {
                if (((Label)r.Cells[1].FindControl("PaymentPhase")).Text != "Full & Final Instalment")
                {
                    double s;
                    if (double.TryParse(((TextBox)r.Cells[0].FindControl("AmountPer")).Text, out s)) t += s;
                }
                else { ((TextBox)r.Cells[0].FindControl("AmountPer")).Text = (100 - t).ToString(); }
            }
        }

        protected void GridView3_RowDeleting(object sender, GridViewDeleteEventArgs e)
        {
            DataTable d = (DataTable)ViewState["phaseAmountData"]; d.Rows[e.RowIndex].Delete();
            ViewState["phaseAmountData"] = d.Rows.Count > 0 ? d : null;
            GridView3.DataSource = (DataTable)ViewState["phaseAmountData"]; GridView3.DataBind();
        }

        // Child Table INSERTS heavily secured with CompanyID Parameter
        private void insertPaymentPhaseNew(string qutno, SqlConnection conn, SqlTransaction trans)
        {
            using (SqlCommand delCmd = new SqlCommand("DELETE FROM tbl_QutPaymentPhase WHERE qut_no = @qno AND CompanyID = @CompanyID", conn, trans))
            {
                delCmd.Parameters.AddWithValue("@qno", qutno);
                delCmd.Parameters.AddWithValue("@CompanyID", CompanyContext.CurrentCompanyID);
                delCmd.ExecuteNonQuery();
            }

            foreach (GridViewRow r in GridView3.Rows)
            {
                using (SqlCommand cmd = new SqlCommand("INSERT INTO tbl_QutPaymentPhase(qut_no, phase_type, PhaseDesc, amountper, TimeStamp, CompanyID) VALUES (@qut_no, @pt, @pd, @ap, GETDATE(), @CompanyID)", conn, trans))
                {
                    cmd.Parameters.AddWithValue("@qut_no", qutno);
                    cmd.Parameters.AddWithValue("@pt", ((Label)r.Cells[1].FindControl("PaymentPhase")).Text);
                    cmd.Parameters.AddWithValue("@pd", ((TextBox)r.Cells[2].FindControl("PhaseDesc")).Text);
                    cmd.Parameters.AddWithValue("@ap", GridView3.Rows.Count == 1 ? "100" : ((TextBox)r.Cells[0].FindControl("AmountPer")).Text);
                    cmd.Parameters.AddWithValue("@CompanyID", CompanyContext.CurrentCompanyID);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private void insertprimaryServiceNew(string qutno, SqlConnection conn, SqlTransaction trans)
        {
            int companyId = CompanyContext.CurrentCompanyID;

            using (SqlCommand delCmd = new SqlCommand("DELETE FROM tbl_QutPrimaryService WHERE qut_no = @qno AND CompanyID = @CompanyID", conn, trans)) { delCmd.Parameters.AddWithValue("@qno", qutno); delCmd.Parameters.AddWithValue("@CompanyID", companyId); delCmd.ExecuteNonQuery(); }
            using (SqlCommand delCmd = new SqlCommand("DELETE FROM tbl_QuoPserTerm WHERE qutno = @qno AND CompanyID = @CompanyID", conn, trans)) { delCmd.Parameters.AddWithValue("@qno", qutno); delCmd.Parameters.AddWithValue("@CompanyID", companyId); delCmd.ExecuteNonQuery(); }
            using (SqlCommand delCmd = new SqlCommand("DELETE FROM tbl_QuoPriSerTogather WHERE qutno = @qno AND CompanyID = @CompanyID", conn, trans)) { delCmd.Parameters.AddWithValue("@qno", qutno); delCmd.Parameters.AddWithValue("@CompanyID", companyId); delCmd.ExecuteNonQuery(); }

            string ps = ""; int i = 0;
            foreach (GridViewRow r in gridps.Rows)
            {
                string pc = ((Label)r.Cells[0].FindControl("ProductCatagory")).Text;
                using (SqlCommand cmd = new SqlCommand("INSERT INTO tbl_QutPrimaryService(qut_no, PrimaryService, TimeStamp, CompanyID) VALUES (@q, @ps, GETDATE(), @CompanyID)", conn, trans))
                { cmd.Parameters.AddWithValue("@q", qutno); cmd.Parameters.AddWithValue("@ps", pc); cmd.Parameters.AddWithValue("@CompanyID", companyId); cmd.ExecuteNonQuery(); }

                using (SqlCommand cmd = new SqlCommand("SELECT PrimaryServiceTerms FROM tbl_PrimaryServiceTerms WHERE PrimaryService=@p", conn, trans))
                {
                    cmd.Parameters.AddWithValue("@p", pc);
                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable(); da.Fill(dt);
                        foreach (DataRow dr in dt.Rows)
                        {
                            using (SqlCommand c = new SqlCommand("INSERT INTO tbl_QuoPserTerm (qutno, PServiceName, PSerTer, TimeStamp, CompanyID) VALUES (@q, @pn, @pt, GETDATE(), @CompanyID)", conn, trans))
                            { c.Parameters.AddWithValue("@q", qutno); c.Parameters.AddWithValue("@pn", pc); c.Parameters.AddWithValue("@pt", dr[0]); c.Parameters.AddWithValue("@CompanyID", companyId); c.ExecuteNonQuery(); }
                        }
                    }
                }
                pc = "“" + pc + "”";
                if (i == 0) ps = pc; else if (i == 1) ps += " and " + pc; else ps += " , " + pc;
                i++;
            }
            if (!string.IsNullOrEmpty(ps))
            {
                using (SqlCommand cmd = new SqlCommand("INSERT INTO tbl_QuoPriSerTogather (qutno, PServiceName, TimeStamp, CompanyID) VALUES (@q, @ps, GETDATE(), @CompanyID)", conn, trans))
                { cmd.Parameters.AddWithValue("@q", qutno); cmd.Parameters.AddWithValue("@ps", ps); cmd.Parameters.AddWithValue("@CompanyID", companyId); cmd.ExecuteNonQuery(); }
            }
        }

        protected void RadioButtonGst_SelectedIndexChanged(object sender, EventArgs e) { ToggleGridColumns(); }

        private void updatedueamountdetails(double netamount)
        {
            string a = findtotalamount();
            double amount = netamount - Convert.ToDouble(a);
            // Notice: Updatedue logic needs to be safe. Since payment relates to invoices, skipping CompanyID here unless you have it in that table.
            DbCL.executeRdr("update tbl_invoice_due set Due_amount='" + amount.ToString() + "' where qutation_no='" + lblqno.Text + "'");
        }

        private string findtotalamount()
        {
            string amount = "0";
            DbCL.Sqlconnection(); DbCL.ConnectDb();
            using (SqlCommand cmd = new SqlCommand("select sum(cast(Given_amount as real)) as amount from tbl_invoice_payment where Quotation_No='" + lblqno.Text + "'", DbCL.Conn))
            using (SqlDataReader re = cmd.ExecuteReader())
            {
                if (re.Read() && re["amount"].ToString() != "") amount = re["amount"].ToString();
            }
            DbCL.Conn.Close(); return amount;
        }

        protected void ToggleGridColumns()
        {
            if (gd_Service_Product.Columns.Count > 20)
            {
                bool isQuotation = rbQt.Checked;
                gd_Service_Product.Columns[22].Visible = !isQuotation;
                gd_Service_Product.Columns[23].Visible = !isQuotation;
            }
        }

        // --- CORE RULE: PROACTIVE NOTIFICATION HELPER ---
        private void InsertSystemNotification(SqlTransaction trans, SqlConnection conn, string title, string message, string moduleCode, string severity)
        {
            string sql = @"INSERT INTO tbl_SystemNotification 
                           (Title, Message, ModuleCode, Severity, StartDate, EndDate, IsActive, CreatedBy, CreatedOn, CompanyID) 
                           VALUES 
                           (@Title, @Message, @ModuleCode, @Severity, GETDATE(), DATEADD(day, 7, GETDATE()), 1, @CreatedBy, GETDATE(), @CompanyID)";

            using (SqlCommand cmd = new SqlCommand(sql, conn, trans))
            {
                cmd.Parameters.AddWithValue("@Title", title);
                cmd.Parameters.AddWithValue("@Message", message);
                cmd.Parameters.AddWithValue("@ModuleCode", moduleCode);
                cmd.Parameters.AddWithValue("@Severity", severity);
                cmd.Parameters.AddWithValue("@CreatedBy", Session["USERID"]?.ToString() ?? "System");
                cmd.Parameters.AddWithValue("@CompanyID", CompanyContext.CurrentCompanyID);
                cmd.ExecuteNonQuery();
            }
        }
        // =======================================================================
        // MISSING HELPER METHODS RESTORED (With CompanyContext Security Added)
        // =======================================================================

        private void BindPaymentPhases(string qutno)
        {
            // Injecting CompanyContext to ensure tenant data isolation
            string query = "SELECT phase_type AS PaymentPhase, PhaseDesc, amountper AS AmountPer FROM tbl_QutPaymentPhase WHERE qut_no = @qutno AND CompanyID = @CompanyID";
            SqlParameter[] param = {
                new SqlParameter("@qutno", qutno),
                new SqlParameter("@CompanyID", CompanyContext.CurrentCompanyID)
            };

            DataTable dt = DbCL.SPreturn_dt(query, param);

            if (dt != null && dt.Rows.Count > 0)
            {
                GridView3.DataSource = dt;
                GridView3.DataBind();
                ViewState["phaseAmountData"] = dt;
            }
            else
            {
                GridView3.DataSource = null;
                GridView3.DataBind();
            }
        }

        private void LoadPrimaryServices(string qutNo)
        {
            DataTable dt = new DataTable();
            dt.Columns.Add(new DataColumn("ProductCatagory", typeof(string)));

            using (SqlConnection conn = new SqlConnection(ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString))
            {
                // Injecting CompanyContext to ensure tenant data isolation
                string query = "SELECT PrimaryService FROM tbl_QutPrimaryService WHERE qut_no = @qut_no AND CompanyID = @CompanyID";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@qut_no", qutNo);
                    cmd.Parameters.AddWithValue("@CompanyID", CompanyContext.CurrentCompanyID);
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            DataRow dr = dt.NewRow();
                            dr["ProductCatagory"] = reader["PrimaryService"].ToString();
                            dt.Rows.Add(dr);
                        }
                    }
                }
            }

            gridps.DataSource = dt;
            gridps.DataBind();
            ViewState["pService"] = dt;
        }

        private void bindphaseType(string qutno)
        {
            // Assuming tbl_PaymentPhase is a global master table (no CompanyID). 
            // If it is tenant-specific, add the WHERE CompanyID = @CompanyID clause here too.
            string str = "SELECT id, PaymentPhase FROM tbl_PaymentPhase ORDER BY id";
            DataTable dtphasetype = DbCL.SPreturn_dt(str, null);

            listPhaseType.Items.Clear();

            // Injecting CompanyContext for the transaction lookup
            string selectedQuery = "SELECT phase_type FROM tbl_QutPaymentPhase WHERE qut_no = @qutno AND CompanyID = @CompanyID";
            SqlParameter[] param = {
                new SqlParameter("@qutno", qutno),
                new SqlParameter("@CompanyID", CompanyContext.CurrentCompanyID)
            };
            DataTable selectedPhases = DbCL.SPreturn_dt(selectedQuery, param);

            List<string> selectedValues = new List<string>();
            if (selectedPhases != null)
            {
                foreach (DataRow row in selectedPhases.Rows)
                {
                    selectedValues.Add(row["phase_type"].ToString());
                }
            }

            if (dtphasetype != null)
            {
                foreach (DataRow row in dtphasetype.Rows)
                {
                    string value = row["PaymentPhase"].ToString();
                    ListItem item = new ListItem(value);

                    if (selectedValues.Contains(value))
                    {
                        item.Selected = true;
                    }

                    listPhaseType.Items.Add(item);
                }
            }
        }
    }
}