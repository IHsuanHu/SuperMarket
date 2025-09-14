using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.Common;
using System.Drawing;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SuperMarket
{
    public partial class ChatForm : Form
    {
        // ---------- CONFIG ----------
        private DatabaseConnection dbConnection = new DatabaseConnection();
        private readonly string geminiApiKey = APISettings.ApiKey;
        private readonly string geminiEndpoint = APISettings.GenerateContentEndpoint;
       
        public ChatForm()
        {
            InitializeComponent();

            // Registers the event handler
            sendButton.Click += SendButton_Click;
            inputBox.KeyDown += TxtUserInput_KeyDown;

            // initial welcom message
            chatHistory.AppendText("Thank you for contacting the Supermarket Support System. Please enter your query (e.g. 'price of apple')\n");
            
            if (!Program.UseRedis)
            {
                chatHistory.AppendText("Since Redis is down, please enter only specific names for simple checking (e.g., apple, Sam)\n");
            }
            //Disables the sendButton initially
            sendButton.Enabled = false; 
        }

        // Press Enter to send
        private void TxtUserInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                SendButton_Click(this, EventArgs.Empty);
            }
        }

        private async void SendButton_Click(object sender, EventArgs e)
        {
            string userMessage = inputBox.Text.Trim();
            if (string.IsNullOrEmpty(userMessage)) return;

            AppendUserMessage(userMessage);
            inputBox.Clear();

            try
            {
                // Retrieve context from Redis vector / MySql search.
                var searchService = new SearchService();
                string retrievedContext = await searchService.SearchAsync(userMessage);
                //Console.WriteLine(retrievedContext);
                
                // Build prompt for Gemini
                string prompt = BuildPrompt(retrievedContext, userMessage);

                // Call Gemini API to generate a response
                string aiReply = await CallGeminiWithRateLimitAsync(prompt);
                
                AppendBotMessage(aiReply);
                await SaveChatLogAsync(userMessage, aiReply);
            }
            catch (Exception ex)
            {
                AppendBotMessage("[Error] " + ex.Message);
            }
        }

        private void AppendUserMessage(string text)
        {
            chatHistory.SelectionColor = System.Drawing.Color.Blue;
            chatHistory.AppendText($"You: {text}\n");
            chatHistory.SelectionColor = chatHistory.ForeColor;
        }

        private void AppendBotMessage(string text)
        {
            chatHistory.SelectionColor = System.Drawing.Color.DarkGreen;
            chatHistory.AppendText($"Bot: {text}\n\n");
            chatHistory.SelectionColor = chatHistory.ForeColor;
            // auto-scroll
            chatHistory.SelectionStart = chatHistory.TextLength;
            chatHistory.ScrollToCaret();
        }

        // -----------------------------
        // Build final prompt for the model
        // -----------------------------
        private string BuildPrompt(string retrievedContext, string userQuestion)
        {
            var sb = new StringBuilder();
            sb.AppendLine("You are an assistant for a supermarket system. Use the database information below to answer the user's question.");
            sb.AppendLine();
            sb.AppendLine("=== Database context ===");
            sb.AppendLine(retrievedContext);
            sb.AppendLine("=== End of context ===");
            sb.AppendLine();
            sb.AppendLine("User question:");
            sb.AppendLine(userQuestion);
            sb.AppendLine();
            sb.AppendLine("Answer concisely and refer to the database facts. If no data is available, say you couldn't find info and ask a clarifying question.");
            return sb.ToString();
        }

        /*
         * It safely manages calling the Gemini API by controlling the call frequency, 
         * detecting rate-limit errors (429), and retrying with increasing delays up to a maximum number of attempts.
         */ 
        private DateTime _lastApiCallTime = DateTime.MinValue;
        private readonly TimeSpan _minInterval = TimeSpan.FromMilliseconds(500); // Call once every 0.5 seconds.
        private readonly int _maxRetries = 5;
        private async Task<string> CallGeminiWithRateLimitAsync(string prompt)
        {
            int attempt = 0;
            while (true)
            {
                attempt++;

                // Control the call rate
                var now = DateTime.UtcNow;
                var elapsed = now - _lastApiCallTime;
                if (elapsed < _minInterval)
                {
                    await Task.Delay(_minInterval - elapsed);
                }
                _lastApiCallTime = DateTime.UtcNow;

                try
                {
                    var result = await CallGeminiAsync(prompt);
                    // If the response is an API error with status code 429, throw an exception to trigger a retry.
                    if (result.StartsWith("[API Error]") && result.Contains("429"))
                        throw new Exception("429 Too Many Requests");

                    return result;
                }
                catch (Exception ex)
                {
                    if (attempt >= _maxRetries)
                    {
                        return $"[Error] Call failed after maximum retry attempts. Last error:{ex.Message}";
                    }

                    // Exponential backoff example: 0.5 seconds, 1 second, 2 seconds, 4 seconds, 8 seconds.
                    int delayMs = (int)(Math.Pow(2, attempt - 1) * 500);
                    await Task.Delay(delayMs);
                }
            }
        }

        /*
         * This function sends your prompt to the Gemini AI API and safely extracts 
         * and returns the generated text response, handling errors and unexpected formats gracefully.
         */
        
        private async Task<string> CallGeminiAsync(string prompt)
        {
            using (var client = new HttpClient())
            {
                var url = $"{geminiEndpoint}?key={geminiApiKey}";
                
                var payload = new
                {
                    contents = new[]
                    {
                new {
                    parts = new[]
                    {
                        new { text = prompt }
                    }
                }
            }
                };

                var json = JsonSerializer.Serialize(payload);
                var httpContent = new StringContent(json, Encoding.UTF8, "application/json");  

                var resp = await client.PostAsync(url, httpContent); 
                if (!resp.IsSuccessStatusCode)
                {
                    var err = await resp.Content.ReadAsStringAsync();
                    return $"[API Error] Status: {resp.StatusCode}. {err}";
                }

                var respStr = await resp.Content.ReadAsStringAsync();

                using (JsonDocument doc = JsonDocument.Parse(respStr))
                {
                    try
                    {
                        var candidates = doc.RootElement.GetProperty("candidates");

                        if (candidates.GetArrayLength() == 0)
                            return "[No candidates returned]";

                        var responseContent = candidates[0].GetProperty("content");  
                        var parts = responseContent.GetProperty("parts");

                        if (parts.GetArrayLength() == 0)
                            return "[No parts returned]";

                        var firstPart = parts[0];

                        if (firstPart.ValueKind == JsonValueKind.String)
                        {
                            return firstPart.GetString() ?? "[Empty text]";
                        }
                        else if (firstPart.ValueKind == JsonValueKind.Object && firstPart.TryGetProperty("text", out var textProp))
                        {
                            return textProp.GetString() ?? "[Empty text]";
                        }
                        else
                        {
                            return "[Unexpected 'parts' element type]";
                        }
                    }
                    catch (Exception ex)
                    {
                        return $"[Parsing error] Response format unexpected. Exception: {ex.Message}\nResponse: {respStr}";
                    }
                }
            }
        }
        
        
        // -----------------------------
        // Save chat log to MySQL
        // -----------------------------
        private async Task SaveChatLogAsync(string userMessage, string botResponse)
        {
            using (var conn = dbConnection.GetConnection())
            {
                await conn.OpenAsync();
                string insertSql = "INSERT INTO chat_logs (UserMessage, BotResponse) VALUES (@u, @b)";
                using (var cmd = new MySqlCommand(insertSql, conn))
                {
                    cmd.Parameters.AddWithValue("@u", userMessage);
                    cmd.Parameters.AddWithValue("@b", botResponse);
                    await cmd.ExecuteNonQueryAsync();
                }
            }
        }
        /*
         *  initializes the Redis vector indexes for products, customers, orders, and inventory on application load
         *  skipping Redis operations and preventing duplicate initialization if Redis is unavailable.
         */
        private static bool indexesInitialized = false;
        private async void ChatForm_Load(object sender, EventArgs e)
        {
            chatHistory.AppendText("You are connected to Gemini AI. Feel free to type your message below..." + Environment.NewLine);
            if (!indexesInitialized)  //Checks if the Redis indexes have been initialized
            {
                if (!Program.UseRedis)  // If Redis is not available, pop up a window
                {
                    MessageBox.Show("Redis is not available, skipping indexing.");
                    indexesInitialized = true; // Prevent duplicate initialization, but do not perform Redis operations.
                }
                else
                {
                    try
                    {
                        var embeddingService = new EmbeddingService();
                        var dbConn = new DatabaseConnection();
                        var indexer = new DataIndexer(dbConn, embeddingService);
                        await indexer.IndexProductsToRedisAsync();
                        await indexer.IndexCustomersToRedisAsync();
                        await indexer.IndexOrdersToRedisAsync();
                        await indexer.IndexInventoryToRedisAsync();

                        MessageBox.Show("Product, Customer, Order, and Inventory data indexes are ready!");
                        indexesInitialized = true; //Sets the indexesInitialized flag to true to prevent reinitialization
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Initialization failed: " + ex.Message);
                    }
                }
            }
            sendButton.Enabled = true;
        }

    }

}
