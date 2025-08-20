using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Security.Cryptography;
using System.Web;
using System.Web.Mvc;
using System.Web.UI;
using Newtonsoft.Json.Linq;
using Twilio.AspNet.Mvc;
using Twilio.TwiML;
using System.Text.Json;
using System.Text;
using Twilio.Types;
using Twilio.Rest.Api.V2010.Account;
using System.Threading.Tasks;
using Twilio;
using WhatsappHelpdesk.Models;

//Api Calling Methode - sms/ReceiveSms

namespace WhatsappHelpdesk.Controllers
{
    public class SmsController : TwilioController
    {
        string vName = "";
        int vMobileNumber = 0;
        int vLanguage = 3;
        int vSchemeNumber = 0;

        public static string SqlConString = "Data Source=101.53.146.20,4671;Initial Catalog=whatsapp;User ID=sivpl_bjpwhatsapp;password=a_123456@;Connection Timeout=300;";
        private SqlConnection conn;

        [HttpPost]
        public async System.Threading.Tasks.Task<ActionResult> ReceiveSms()
        {
            TwilioClient.Init("ACfd206aa45f014022e7d334a002043655", "c65219b6cc15c76379474cfe2dea318d");

            string vMobileNumber = Request.Form["From"];
            string messageBody = Request.Form["Body"];
            bool isInt = int.TryParse(messageBody, out int intValue);
            var response = new MessagingResponse();
            string vMessage = "";
            

            if (isInt==true)
            {
                vSchemeNumber = int.Parse(messageBody); 


                if (vSchemeNumber == 0 )
                {


                    string fullMessage =
                       "🌐 *Please select your preferred language:*\n\n" +
                       "🇮🇳 *हिंदी (Hindi)* में जानकारी के लिए 👉 *1* दबाएँ।\n" +
                       "🇬🇧 *English* information के लिए 👉 *2* दबाएँ।\n" +
                       "🇮🇳 *ગુજરાતી (Gujarati)* માં જાણકારી માટે 👉 *3* દબાવો।\n\n" +
                       "📲 Reply with *1*, *2*, or *3* to continue.";

                    
                    vMessage = await SendMultiPartMessageViaApi(fullMessage, vMobileNumber);
                    SaveUserInput(vMobileNumber, vSchemeNumber.ToString(), vMessage);
                    return Content(vMessage);
                }

                else if (vSchemeNumber > 0 && vSchemeNumber < 5)
                {
                    vLanguage = vSchemeNumber;
                    // Save selected language
                    SaveUserLanguage(vMobileNumber, vLanguage);

                    List<SqlParameter> SqlParametersList = new List<SqlParameter>
                    {
                        new SqlParameter("@pLanguage", vLanguage),
                    };
                    
                    DataTable dt = ExecProcDt("GetSchemesMasterList", SqlParametersList);
                   
                    if (dt.Rows.Count == 0)
                    {
                        vMessage = "❗ No schemes found for the selected language.";
                        vMessage = await SendMultiPartMessageViaApi(vMessage, vMobileNumber);
                        SaveUserInput(vMobileNumber, vSchemeNumber.ToString(), vMessage);
                        return Content(vMessage);

                    }
                    else
                    {
                        string fullMessage = BuildTextFromData(dt, "keyvalue");
                        vMessage= await SendMultiPartMessageViaApi(fullMessage, vMobileNumber);
                        SaveUserInput(vMobileNumber, vSchemeNumber.ToString(), vMessage);
                        return Content(vMessage); 
                    }
                    
                }

                else
                {
                    // Get previously selected language
                    vLanguage = GetUserLanguage(vMobileNumber);
                    if (vLanguage == 0)
                    {
                        vMessage="❗ Please first select a language by pressing 0.";
                        vMessage = await SendMultiPartMessageViaApi(vMessage, vMobileNumber);
                        SaveUserInput(vMobileNumber, vSchemeNumber.ToString(), vMessage);
                        return Content(vMessage);
                    }

                    // Get scheme details
                    List<SqlParameter> SqlParametersList = new List<SqlParameter>
                    {
                        new SqlParameter("@pLanguage", vLanguage),
                        new SqlParameter("@pParentId", vSchemeNumber)
                    };
                    DataTable dt = ExecProcDt("GetSchemeDetails", SqlParametersList);

                    if (dt.Rows.Count == 0)
                    {
                        vMessage = "❗ No details found for this scheme.";
                        vMessage = await SendMultiPartMessageViaApi(vMessage, vMobileNumber);
                        SaveUserInput(vMobileNumber, vSchemeNumber.ToString(), vMessage);
                        return Content(vMessage);
                    }

                    string fullMessage = BuildTextFromData(dt, "keyvalue");
                    vMessage = await SendMultiPartMessageViaApi(fullMessage, vMobileNumber);
                    SaveUserInput(vMobileNumber, vSchemeNumber.ToString(), vMessage);
                    return Content(vMessage);


                }
            }
            else  
            {
                // Possibility of hii
                vMessage = "🌟 *Welcome to the CR Paatil WhatsApp Helpline!*\n\n🤝 We're here to assist you.\n➡️ Press *0* to continue.";
                vMessage = await SendMultiPartMessageViaApi(vMessage, vMobileNumber);
                SaveUserInput(vMobileNumber, messageBody, vMessage);
                return Content(vMessage);
            }

            
        }

       

        public string GetTextAccordingToInputNumber()
        {
            string jsonString = string.Empty;

            return jsonString;
        }

        DataTable ExecProcDt(string procName, List<SqlParameter> paramList)
        {
            using (SqlConnection conn = new SqlConnection(SqlConString))
            using (SqlCommand cmd = new SqlCommand(procName, conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddRange(paramList.ToArray());
                SqlDataAdapter da = new SqlDataAdapter(cmd);
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        string BuildTextFromData(DataTable dt, string colName)
        {
            StringBuilder sb = new StringBuilder();
            foreach (DataRow row in dt.Rows)
            {
                string line = row[colName].ToString().Replace("\\n", "\n");
                sb.AppendLine(line);
            }
            return sb.ToString().Trim();
        }
     

        

        void SaveUserLanguage(string mobile, int lang)
        {
            using (SqlConnection conn = new SqlConnection(SqlConString))
            {
                conn.Open();
                string sql = @"
            MERGE user_input_lang AS target
            USING (SELECT @Mobile AS mobno) AS source
            ON target.mobno = source.mobno
            WHEN MATCHED THEN
                UPDATE SET language = @Lang --, LastUpdated = GETDATE()
            WHEN NOT MATCHED THEN
                INSERT (mobno, language) VALUES (@Mobile, @Lang);";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Mobile", mobile);
                    cmd.Parameters.AddWithValue("@Lang", lang);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        int GetUserLanguage(string mobile)
        {
            using (SqlConnection conn = new SqlConnection(SqlConString))
            {
                conn.Open();
                string sql = "SELECT Distinct language FROM user_input_lang WHERE mobno = @Mobile";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Mobile", mobile);
                    object result = cmd.ExecuteScalar();
                    return result != null ? Convert.ToInt32(result) : 0;
                }
            }
        }

        void SaveUserInput(string mobile, string Input,string Response)
        {
            using (SqlConnection conn = new SqlConnection(SqlConString))
            {
                conn.Open();
                string sql = @"
            INSERT INTO USER_INPUT_HISTORY_NEW (USER_MOBNO, USER_INPUT,USER_INPUT_RESPONSE)
            VALUES (@Mobile, @Input,@Response);";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Mobile", mobile);
                    cmd.Parameters.AddWithValue("@Input", Input);
                    cmd.Parameters.AddWithValue("@Response", Response);
                    cmd.ExecuteNonQuery();
                }
            }
        }


        List<string> SplitMessageByRows(string message, int maxChunkSize)
        {
            var parts = new List<string>();
            var currentPart = new StringBuilder();
            var lines = message.Split(new[] { '\n' }, StringSplitOptions.None);

            foreach (string line in lines)
            {
                // +1 to include the newline character
                if (currentPart.Length + line.Length + 1 > maxChunkSize)
                {
                    parts.Add(currentPart.ToString().TrimEnd());
                    currentPart.Clear();
                }

                currentPart.AppendLine(line);
            }

            if (currentPart.Length > 0)
            {
                parts.Add(currentPart.ToString().TrimEnd());
            }

            return parts;
        }



      public async Task<string> SendMultiPartMessageViaApi(string fullMessage, string toMobile)
      {
            try
            {
                string messageBody = string.Empty;
                int maxChunkSize = 1500;
                var parts = SplitMessageByRows(fullMessage, maxChunkSize);
                int totalParts = parts.Count;
                StringBuilder sentMessages = new StringBuilder();
                string sender = "whatsapp:+912612300000";
                string recipient =  toMobile; // It's For Live;
                //string recipient = "whatsapp:+91"+toMobile;// It's For Local;

                for (int i = 0; i < totalParts; i++)
                {
                    if (totalParts == 1)
                    {
                        // Only one part — send without (1/1)
                        messageBody = parts[i];
                    }
                    else
                    {
                        // Multiple parts — show part number prefix
                        messageBody = $"*({i + 1}/{totalParts})*\n{parts[i]}";
                    }
                    // Append From/To info at the bottom of the message (optional)
                   // messageBody += $"\n\n_From: {sender}_\n_To: {recipient}_";
                    //messageBody = $"*({i + 1}/{totalParts})*\n{parts[i]}";

                    var message = await MessageResource.CreateAsync(
                        from: new PhoneNumber(sender), // Your Twilio sandbox number
                         to: new PhoneNumber(recipient),
                        body: messageBody
                    );

                    // Optional: delay between messages for better pacing (e.g., 1 sec)
                    //await Task.Delay(1000);
                    sentMessages.AppendLine(messageBody);
                    await System.Threading.Tasks.Task.Delay(1000);
                    
                }
                return sentMessages.ToString().Trim();
            }
            catch (Exception ex)
            {
                return $"❌ Error sending message: {ex.Message}";
            }

      }

        /*01-07-2025*/
        public ActionResult ViewInputHistory()
        {
            return View();
        }

        [HttpPost]
        public ActionResult ViewInputHistory(string fromDate, string toDate)
        {
            List<UserInputHistory> historyList = new List<UserInputHistory>();

            List<SqlParameter> paramList = new List<SqlParameter>
            {
                new SqlParameter("@pFROM_DATE", fromDate),
                new SqlParameter("@pTO_DATE", toDate)
            };

            DataTable dt = ExecProcDt("GetUserInputHistory", paramList);
            foreach (DataRow row in dt.Rows)
            {
                historyList.Add(new UserInputHistory
                {
                    Mobile = row["MOBILENO"].ToString(),
                    Input = $"Total Msgs: {row["MSG_COUNT"]}",
                    Date = DateTime.Now // Placeholder since SP does not return individual message timestamps
                });
            }

            return View(historyList);
        }



    }
}